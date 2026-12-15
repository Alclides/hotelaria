using Hotelaria.Core.Common;
using System.Net;
using Hotelaria.Core.DTOs;
using Xunit;

namespace Hotelaria.Tests.Api;

public class HospedesApiTests : ApiTestBase
{
    [Fact]
    public async Task Post_RetornaHospedeCriadoELocalizacao()
    {
        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
            new CriarHospedeRequest("Hóspede Teste", "123.456.789-09", "teste@example.com", "11900000000"));

        var hospede = await LerAsync<HospedeResponse>(resposta, HttpStatusCode.Created);

        Assert.Equal("12345678909", hospede.Cpf);
        Assert.EndsWith($"/api/hospedes/{hospede.Id}", resposta.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task GetLista_RetornaHospedeCadastrado()
    {
        var hospede = await CadastrarHospedeAsync();

        using var resposta = await Cliente.GetAsync("/api/hospedes");

        var pagina = await LerAsync<ResultadoPaginado<HospedeResponse>>(resposta, HttpStatusCode.OK);
        Assert.Equal(hospede, Assert.Single(pagina.Itens));
        Assert.Equal(1, pagina.PaginaAtual);
        Assert.Equal(20, pagina.TamanhoPagina);
        Assert.False(pagina.TemPaginaAnterior);
        Assert.False(pagina.TemProximaPagina);
    }

    [Fact]
    public async Task GetLista_PaginaPorNomeEPreservaTotal()
    {
        var hospede = await CadastrarHospedeAsync();
        using var cadastro = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
            new CriarHospedeRequest("Ana Silva", "98765432100", "ana@example.com", "11900000001"));
        Assert.Equal(HttpStatusCode.Created, cadastro.StatusCode);

        using var resposta = await Cliente.GetAsync("/api/hospedes?pagina=2&tamanhoPagina=1");
        var pagina = await LerAsync<ResultadoPaginado<HospedeResponse>>(resposta, HttpStatusCode.OK);
        Assert.Equal(hospede, Assert.Single(pagina.Itens));
        Assert.Equal(2, pagina.TotalRegistros);
        Assert.Equal(2, pagina.TotalPaginas);
        Assert.True(pagina.TemPaginaAnterior);
        Assert.False(pagina.TemProximaPagina);
    }

    [Fact]
    public async Task GetLista_FiltraAntesDeContarEPaginar()
    {
        await CadastrarHospedeAsync();
        using var cadastroPrimeira = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
            new CriarHospedeRequest("Ana Silva", "98765432100", "ana@example.com", "11900000001"));
        Assert.Equal(HttpStatusCode.Created, cadastroPrimeira.StatusCode);
        using var cadastroSegunda = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
            new CriarHospedeRequest("Beatriz Silva", "30120010003", "beatriz@example.com", "11900000002"));
        var beatriz = await LerAsync<HospedeResponse>(cadastroSegunda, HttpStatusCode.Created);

        using var resposta = await Cliente.GetAsync("/api/hospedes?busca=%20SILVA%20&pagina=2&tamanhoPagina=1");
        var pagina = await LerAsync<ResultadoPaginado<HospedeResponse>>(resposta, HttpStatusCode.OK);
        Assert.Equal(beatriz, Assert.Single(pagina.Itens));
        Assert.Equal(2, pagina.TotalRegistros);
        Assert.Equal(2, pagina.TotalPaginas);
    }

    [Fact]
    public async Task GetLista_BuscaPorCpfFormatadoOuTrechoDeEmail()
    {
        var hospede = await CadastrarHospedeAsync();

        foreach (var termo in new[] { "123.456.789-09", "teste@ex" })
        {
            using var resposta = await Cliente.GetAsync("/api/hospedes?busca=" + Uri.EscapeDataString(termo));
            var pagina = await LerAsync<ResultadoPaginado<HospedeResponse>>(resposta, HttpStatusCode.OK);
            Assert.Equal(hospede, Assert.Single(pagina.Itens));
        }

        using var semCorrespondencia = await Cliente.GetAsync("/api/hospedes?busca=%25");
        var vazia = await LerAsync<ResultadoPaginado<HospedeResponse>>(semCorrespondencia, HttpStatusCode.OK);
        Assert.Empty(vazia.Itens);
        Assert.Equal(0, vazia.TotalRegistros);
    }

    [Theory]
    [InlineData("pagina=0")]
    [InlineData("pagina=1000001")]
    [InlineData("tamanhoPagina=0")]
    [InlineData("tamanhoPagina=101")]
    public async Task GetLista_RejeitaPaginacaoInvalida(string parametros)
    {
        using var resposta = await Cliente.GetAsync("/api/hospedes?" + parametros);
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task GetPorId_RetornaHospedeCadastrado()
    {
        var hospede = await CadastrarHospedeAsync();

        using var resposta = await Cliente.GetAsync($"/api/hospedes/{hospede.Id}");

        Assert.Equal(hospede, await LerAsync<HospedeResponse>(resposta, HttpStatusCode.OK));
    }

    [Fact]
    public async Task Patch_PreservaCamposOmitidos()
    {
        var hospede = await CadastrarHospedeAsync();

        using var resposta = await EnviarAsync(HttpMethod.Patch, $"/api/hospedes/{hospede.Id}",
            new { email = "novo@example.com" });

        Assert.Equal(hospede with { Email = "novo@example.com" },
            await LerAsync<HospedeResponse>(resposta, HttpStatusCode.OK));
    }

    [Fact]
    public async Task Delete_Retorna204ERemoveHospede()
    {
        var hospede = await CadastrarHospedeAsync();

        using var resposta = await Cliente.DeleteAsync($"/api/hospedes/{hospede.Id}");
        using var consulta = await Cliente.GetAsync($"/api/hospedes/{hospede.Id}");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
    }
}
