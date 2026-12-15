using Hotelaria.Core.Common;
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
    public async Task Grid_PaginaPorNomeERecuaQuandoUltimaPaginaFicaVazia()
    {
        string[] cpfs = ["30120010003", "30120010186", "30120010267", "30120010348", "30120010429", "30120010500"];
        var ultimo = Guid.Empty;
        for (var i = 0; i < cpfs.Length; i++)
        {
            using var cadastro = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
                new CriarHospedeRequest($"Pessoa {i}", cpfs[i], $"teste{i}@example.com", "11900000000"));
            ultimo = (await LerAsync<HospedeResponse>(cadastro, HttpStatusCode.Created)).Id;
        }

        const string rota = "/hospedes?handler=ListarHospedes&tamanhoPagina=5&pagina=";
        var primeira = await Cliente.GetStringAsync(rota + 1);
        Assert.Equal(5, Regex.Matches(primeira, "<tr data-id").Count);
        Assert.Contains("1 a 5 de 6", primeira);
        Assert.DoesNotContain("Pessoa 5", primeira);

        var segunda = await Cliente.GetStringAsync(rota + 2);
        Assert.Single(Regex.Matches(segunda, "<tr data-id"));
        Assert.Contains("Pessoa 5", segunda);
        Assert.Contains("6 a 6 de 6", segunda);

        using var exclusao = await Cliente.DeleteAsync($"/api/hospedes/{ultimo}");
        Assert.Equal(HttpStatusCode.NoContent, exclusao.StatusCode);
        Assert.Contains("1 a 5 de 5", await Cliente.GetStringAsync(rota + 2));
    }

    [Fact]
    public async Task Grid_PreservaBuscaAoRecuarParaPaginaValida()
    {
        await CadastrarHospedeAsync();
        using var cadastro = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
            new CriarHospedeRequest("Ana Silva", "98765432100", "ana@example.com", "11900000001"));
        var ana = await LerAsync<HospedeResponse>(cadastro, HttpStatusCode.Created);

        var html = await Cliente.GetStringAsync("/hospedes?handler=ListarHospedes&busca=Silva&pagina=2&tamanhoPagina=5");

        Assert.Single(Regex.Matches(html, "<tr data-id"));
        Assert.Contains($"<tr data-id=\"{ana.Id}\">", html);
        Assert.Contains("1 a 1 de 1", html);
    }

    [Fact]
    public async Task RotasDeHospedes_RenderizamCadastroELista()
    {
        var hospede = await CadastrarHospedeAsync();

        foreach (var rota in new[] { "/", "/index.html", "/hospedes" })
        {
            var html = await Cliente.GetStringAsync(rota);
            Assert.Contains("<section id=\"hospedes\"", html);
            Assert.DoesNotContain("<section id=\"quartos\"", html);
            Assert.DoesNotContain("<section id=\"reservas\"", html);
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

    [Theory]
    [InlineData("hospedes")]
    [InlineData("quartos")]
    [InlineData("reservas")]
    public async Task Pagina_RenderizaApenasSuaSecaoEDestacaLinkAtual(string secao)
    {
        var html = await Cliente.GetStringAsync($"/{secao}?busca=Teste");
        Assert.Equal(secao, Assert.Single(Regex.Matches(html, "<section id=\"([^\"]+)\"")).Groups[1].Value);
        Assert.Equal(secao, Assert.Single(Regex.Matches(html, "href=\"/([^\"]+)\" aria-current=\"page\"")).Groups[1].Value);

        foreach (var destino in new[] { "hospedes", "quartos", "reservas" })
            Assert.Contains($"href=\"/{destino}\"", html);

        Assert.Contains("<dialog", html);
        Assert.Contains("name=\"busca\" value=\"Teste\"", html);
        Assert.Contains("Limpar busca", html);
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
        var hospede = Assert.Single((await LerAsync<ResultadoPaginado<HospedeResponse>>(listaApi, HttpStatusCode.OK)).Itens);

        using var edicao = await Cliente.PostAsJsonAsync($"/?handler=AtualizarHospede&id={hospede.Id}",
            new { email = "novo@example.com" });
        Assert.Equal(HttpStatusCode.NoContent, edicao.StatusCode);

        using var detalhes = await Cliente.GetAsync($"/?handler=ObterHospede&id={hospede.Id}");
        Assert.Equal(hospede with { Email = "novo@example.com" },
            await LerAsync<HospedeResponse>(detalhes, HttpStatusCode.OK));

        var linhas = await Cliente.GetStringAsync("/?handler=ListarHospedes");
        Assert.Contains("<td>123.456.789-09</td>", linhas);
        Assert.Contains("&lt;Teste&gt;", linhas);
        Assert.Contains("<td>novo@example.com</td>", linhas);

        using var exclusao = await Cliente.PostAsync($"/?handler=ExcluirHospede&id={hospede.Id}", null);
        Assert.Equal(HttpStatusCode.NoContent, exclusao.StatusCode);
        Assert.DoesNotContain("<tr data-id", await Cliente.GetStringAsync("/?handler=ListarHospedes"));
    }
}
