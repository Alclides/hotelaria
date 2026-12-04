using System.Net;
using System.Text;
using System.Text.Json;
using Hotelaria.Core.DTOs;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hotelaria.Tests.Api;

public class ErrosApiTests : ApiTestBase
{
    [Fact]
    public async Task Post_RecusaJsonMalformado()
    {
        using var corpo = new StringContent("{", Encoding.UTF8, "application/json");

        using var resposta = await Cliente.PostAsync("/api/hospedes", corpo);

        await VerificarProblemaAsync(resposta, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_RecusaCampoObrigatorioAusente()
    {
        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
            new { cpf = "12345678901", email = "teste@example.com", telefone = "11900000000" });

        await VerificarErroDeCampoAsync(resposta, "Nome");
    }

    [Fact]
    public async Task Post_RecusaDataQueNaoExiste()
    {
        var pedido = new
        {
            hospedeId = Guid.NewGuid(),
            quartoId = Guid.NewGuid(),
            dataEntrada = "2099-02-30",
            dataSaida = "2099-03-02",
            quantidadeHospedes = 1
        };

        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/reservas", pedido);

        await VerificarErroDeCampoAsync(resposta, "$.dataEntrada");
    }

    [Fact]
    public async Task Post_RecusaTipoDeQuartoDesconhecidoNoJson()
    {
        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/quartos",
            new { numero = 101, tipo = "Inexistente", capacidade = 1, valorDiaria = 150m });

        await VerificarErroDeCampoAsync(resposta, "$.tipo");
    }

    [Fact]
    public async Task Get_Retorna404QuandoRotaNaoAceitaOFormatoDoId()
    {
        using var resposta = await Cliente.GetAsync("/api/quartos/id-invalido");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Get_RetornaProblema404ParaIdValidoInexistente()
    {
        using var resposta = await Cliente.GetAsync($"/api/quartos/{Guid.NewGuid()}");

        var problema = await VerificarProblemaAsync(resposta, HttpStatusCode.NotFound);

        Assert.Equal("Recurso não encontrado", problema.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Post_RetornaProblema400QuandoReservaSobrepoePeriodoOcupado()
    {
        var reserva = await CadastrarReservaAsync();
        var pedido = new CriarReservaRequest(reserva.HospedeId, reserva.QuartoId, reserva.DataEntrada, reserva.DataSaida, 1);

        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/reservas", pedido);

        var problema = await VerificarProblemaAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal("Regra de negócio violada", problema.GetProperty("title").GetString());
        Assert.Equal("O quarto já está reservado neste período.", problema.GetProperty("detail").GetString());

        using var consulta = await Cliente.GetAsync("/api/reservas");
        Assert.Equal(reserva, Assert.Single(await LerAsync<ReservaResponse[]>(consulta, HttpStatusCode.OK)));
    }

    [Fact]
    public async Task Get_Retorna500QuandoBancoDeTesteFalha()
    {
        await using (var contexto = CriarContexto())
            await contexto.Database.ExecuteSqlRawAsync("DROP TABLE \"Reservas\"");

        using var resposta = await Cliente.GetAsync("/api/reservas");

        var problema = await VerificarProblemaAsync(resposta, HttpStatusCode.InternalServerError);
        Assert.False(problema.TryGetProperty("detail", out _));
    }

    private static async Task<JsonElement> VerificarProblemaAsync(HttpResponseMessage resposta, HttpStatusCode status)
    {
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        var problema = await LerAsync<JsonElement>(resposta, status);
        Assert.Equal((int)status, problema.GetProperty("status").GetInt32());
        return problema;
    }

    private static async Task VerificarErroDeCampoAsync(HttpResponseMessage resposta, string campo)
    {
        var problema = await VerificarProblemaAsync(resposta, HttpStatusCode.BadRequest);
        Assert.True(problema.GetProperty("errors").TryGetProperty(campo, out _));
    }
}
