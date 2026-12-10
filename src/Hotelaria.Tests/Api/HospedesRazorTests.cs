using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Hotelaria.Api.DTOs;
using Hotelaria.Core.DTOs;
using Xunit;

namespace Hotelaria.Tests.Api;

public class HospedesRazorTests : ApiTestBase
{
    [Fact]
    public async Task PaginaInicial_RenderizaHospedesEMantemAsTresSecoes()
    {
        var hospede = await CadastrarHospedeAsync();

        foreach (var rota in new[] { "/", "/index.html" })
        {
            var html = await Cliente.GetStringAsync(rota);
            Assert.Contains("<section id=\"hospedes\"", html);
            Assert.Contains("<section id=\"quartos\"", html);
            Assert.Contains("<section id=\"reservas\"", html);
            Assert.Contains($"<tr data-id=\"{hospede.Id}\">", html);
            Assert.Contains($"<td>{hospede.Email}</td>", html);
            Assert.Contains("data-acao=\"editar\"", html);
            Assert.Contains("href=\"/styles.css?v=", html);
            Assert.Contains("src=\"/app.js?v=", html);
        }

        using var css = await Cliente.GetAsync("/styles.css");
        using var script = await Cliente.GetAsync("/app.js");
        Assert.Equal(HttpStatusCode.OK, css.StatusCode);
        Assert.Equal(HttpStatusCode.OK, script.StatusCode);
    }

    [Fact]
    public async Task Handlers_GravamHospedeEAtualizamFragmentoDaLista()
    {
        var html = await Cliente.GetStringAsync("/");
        Assert.Contains("Nenhum hóspede cadastrado.", WebUtility.HtmlDecode(html));
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success);
        var pedido = new CriarHospedeRequest("Hóspede <Teste>", "12345678909", "teste@example.com", "11900000000");

        using var semToken = await Cliente.PostAsJsonAsync("/?handler=CriarHospede", pedido);
        Assert.Equal(HttpStatusCode.BadRequest, semToken.StatusCode);

        Cliente.DefaultRequestHeaders.Add("RequestVerificationToken", token.Groups[1].Value);
        using var criacao = await Cliente.PostAsJsonAsync("/?handler=CriarHospede", pedido);
        Assert.Equal(HttpStatusCode.NoContent, criacao.StatusCode);

        using var duplicado = await Cliente.PostAsJsonAsync("/?handler=CriarHospede", pedido);
        var erro = await LerAsync<ErroResponse>(duplicado, HttpStatusCode.BadRequest);
        Assert.Contains("CPF", erro.Mensagem);

        using var listaApi = await Cliente.GetAsync("/api/hospedes");
        var hospede = Assert.Single(await LerAsync<HospedeResponse[]>(listaApi, HttpStatusCode.OK));

        using var edicao = await Cliente.PostAsJsonAsync($"/?handler=AtualizarHospede&id={hospede.Id}",
            new { email = "novo@example.com" });
        Assert.Equal(HttpStatusCode.NoContent, edicao.StatusCode);

        using var detalhes = await Cliente.GetAsync($"/?handler=ObterHospede&id={hospede.Id}");
        Assert.Equal(hospede with { Email = "novo@example.com" },
            await LerAsync<HospedeResponse>(detalhes, HttpStatusCode.OK));

        var linhas = await Cliente.GetStringAsync("/?handler=ListarHospedes");
        Assert.StartsWith("<tr", linhas.TrimStart());
        Assert.Contains("&lt;Teste&gt;", linhas);
        Assert.Contains("<td>novo@example.com</td>", linhas);

        using var exclusao = await Cliente.PostAsync($"/?handler=ExcluirHospede&id={hospede.Id}", null);
        Assert.Equal(HttpStatusCode.NoContent, exclusao.StatusCode);
        Assert.Empty((await Cliente.GetStringAsync("/?handler=ListarHospedes")).Trim());
    }
}
