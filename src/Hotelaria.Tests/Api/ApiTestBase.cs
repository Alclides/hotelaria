using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hotelaria.Core.DTOs;
using Hotelaria.Core.Enums;
using Hotelaria.Infrastructure.Persistence;
using Xunit;

namespace Hotelaria.Tests.Api;

public abstract class ApiTestBase : IAsyncLifetime
{
    private const string OuvindoEm = "Now listening on: ";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly BancoDeTeste banco = new();
    private readonly ConcurrentQueue<string> saida = new();
    private Process? processo;
    private HttpClient? cliente;

    protected HttpClient Cliente => cliente ?? throw new InvalidOperationException("A API ainda não foi iniciada.");

    public async Task InitializeAsync()
    {
        await banco.MigrarAsync();

        var inicio = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        inicio.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Hotelaria.Api.dll"));
        inicio.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        inicio.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        inicio.Environment["DOTNET_ENVIRONMENT"] = "Production";
        inicio.Environment["ConnectionStrings__Hotelaria"] = banco.ConnectionString;
        inicio.Environment["Logging__LogLevel__Microsoft.Hosting.Lifetime"] = "Information";

        var endereco = new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously);
        var api = new Process { StartInfo = inicio, EnableRaisingEvents = true };
        api.OutputDataReceived += (_, evento) =>
        {
            if (evento.Data is not { } linha)
                return;

            saida.Enqueue(linha);
            var indice = linha.IndexOf(OuvindoEm, StringComparison.Ordinal);
            if (indice >= 0 && Uri.TryCreate(linha[(indice + OuvindoEm.Length)..].Trim(), UriKind.Absolute, out var uri))
                endereco.TrySetResult(uri);
        };
        api.ErrorDataReceived += (_, evento) =>
        {
            if (evento.Data is { } linha)
                saida.Enqueue(linha);
        };
        api.Exited += (_, _) => endereco.TrySetException(new InvalidOperationException("O processo da API terminou."));

        try
        {
            api.Start();
            processo = api;
            api.BeginOutputReadLine();
            api.BeginErrorReadLine();
            cliente = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            {
                BaseAddress = await endereco.Task.WaitAsync(TimeSpan.FromSeconds(30)),
                Timeout = TimeSpan.FromSeconds(15)
            };
        }
        catch (Exception erro)
        {
            if (processo is null)
                api.Dispose();

            var detalhes = string.Join(Environment.NewLine, saida);
            await DisposeAsync();
            throw new InvalidOperationException($"Não foi possível iniciar a API de teste.{Environment.NewLine}{detalhes}", erro);
        }
    }

    public async Task DisposeAsync()
    {
        cliente?.Dispose();

        if (processo is { } api)
        {
            processo = null;
            try
            {
                if (!api.HasExited)
                    api.Kill(entireProcessTree: true);

                await api.WaitForExitAsync();
            }
            finally
            {
                api.Dispose();
            }
        }

        banco.Dispose();
    }

    protected HotelariaDbContext CriarContexto() => banco.CriarContexto();

    protected async Task<HttpResponseMessage> EnviarAsync(HttpMethod metodo, string rota, object? corpo = null)
    {
        using var pedido = new HttpRequestMessage(metodo, rota);
        if (corpo is not null)
            pedido.Content = JsonContent.Create(corpo, options: Json);

        return await Cliente.SendAsync(pedido);
    }

    protected static async Task<T> LerAsync<T>(HttpResponseMessage resposta, HttpStatusCode status)
    {
        Assert.Equal(status, resposta.StatusCode);
        var resultado = await resposta.Content.ReadFromJsonAsync<T>(Json);
        Assert.NotNull(resultado);
        return resultado;
    }

    protected async Task<HospedeResponse> CadastrarHospedeAsync()
    {
        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
            new CriarHospedeRequest("Hóspede Teste", "12345678901", "teste@example.com", "11900000000"));
        return await LerAsync<HospedeResponse>(resposta, HttpStatusCode.Created);
    }

    protected async Task<QuartoResponse> CadastrarQuartoAsync()
    {
        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/quartos",
            new CriarQuartoRequest(101, TipoQuarto.Solteiro, 1, 150m));
        return await LerAsync<QuartoResponse>(resposta, HttpStatusCode.Created);
    }

    protected async Task<CriarReservaRequest> NovoPedidoDeReservaAsync()
    {
        var hospede = await CadastrarHospedeAsync();
        var quarto = await CadastrarQuartoAsync();
        var entrada = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
        return new CriarReservaRequest(hospede.Id, quarto.Id, entrada, entrada.AddDays(2), 1);
    }

    protected async Task<ReservaResponse> CadastrarReservaAsync()
    {
        var pedido = await NovoPedidoDeReservaAsync();
        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/reservas", pedido);
        return await LerAsync<ReservaResponse>(resposta, HttpStatusCode.Created);
    }
}
