using System.Net;
using Hotelaria.Core.DTOs;
using Hotelaria.Core.Common;
using Hotelaria.Core.Enums;
using Xunit;

namespace Hotelaria.Tests.Api;

public class QuartosApiTests : ApiTestBase
{
    [Fact]
    public async Task Post_RetornaQuartoCriadoELocalizacao()
    {
        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/quartos",
            new CriarQuartoRequest(101, TipoQuarto.Solteiro, 1, 150m));

        var quarto = await LerAsync<QuartoResponse>(resposta, HttpStatusCode.Created);

        Assert.Equal(new QuartoResponse(quarto.Id, 101, TipoQuarto.Solteiro, 1, 150m, true), quarto);
        Assert.EndsWith($"/api/quartos/{quarto.Id}", resposta.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task GetLista_PaginaPorNumeroEPreservaTotal()
    {
        var quarto = await CadastrarQuartoAsync();
        using var cadastro = await EnviarAsync(HttpMethod.Post, "/api/quartos",
            new CriarQuartoRequest(100, TipoQuarto.Solteiro, 1, 150m));
        Assert.Equal(HttpStatusCode.Created, cadastro.StatusCode);

        using var resposta = await Cliente.GetAsync("/api/quartos?pagina=2&tamanhoPagina=1");

        var pagina = await LerAsync<ResultadoPaginado<QuartoResponse>>(resposta, HttpStatusCode.OK);
        Assert.Equal(quarto, Assert.Single(pagina.Itens));
        Assert.Equal(2, pagina.PaginaAtual);
        Assert.Equal(1, pagina.TamanhoPagina);
        Assert.Equal(2, pagina.TotalRegistros);
        Assert.Equal(2, pagina.TotalPaginas);
        Assert.True(pagina.TemPaginaAnterior);
        Assert.False(pagina.TemProximaPagina);
    }

    [Fact]
    public async Task GetLista_BuscaPorNumeroOuTipoAntesDePaginar()
    {
        var solteiro = await CadastrarQuartoAsync();
        using var cadastro201 = await EnviarAsync(HttpMethod.Post, "/api/quartos",
            new CriarQuartoRequest(201, TipoQuarto.Suite, 2, 200m));
        Assert.Equal(HttpStatusCode.Created, cadastro201.StatusCode);
        using var cadastro202 = await EnviarAsync(HttpMethod.Post, "/api/quartos",
            new CriarQuartoRequest(202, TipoQuarto.Suite, 2, 250m));
        var suite = await LerAsync<QuartoResponse>(cadastro202, HttpStatusCode.Created);

        using var porTipo = await Cliente.GetAsync("/api/quartos?busca=SU%C3%8DTE&pagina=2&tamanhoPagina=1");
        var paginaPorTipo = await LerAsync<ResultadoPaginado<QuartoResponse>>(porTipo, HttpStatusCode.OK);
        Assert.Equal(suite, Assert.Single(paginaPorTipo.Itens));
        Assert.Equal(2, paginaPorTipo.TotalRegistros);

        using var porNumero = await Cliente.GetAsync("/api/quartos?busca=101");
        var paginaPorNumero = await LerAsync<ResultadoPaginado<QuartoResponse>>(porNumero, HttpStatusCode.OK);
        Assert.Equal(solteiro, Assert.Single(paginaPorNumero.Itens));
        Assert.Equal(1, paginaPorNumero.TotalRegistros);
    }

    [Fact]
    public async Task GetPorId_RetornaQuartoCadastrado()
    {
        var quarto = await CadastrarQuartoAsync();

        using var resposta = await Cliente.GetAsync($"/api/quartos/{quarto.Id}");

        Assert.Equal(quarto, await LerAsync<QuartoResponse>(resposta, HttpStatusCode.OK));
    }

    [Fact]
    public async Task Put_AtualizaDadosDoQuarto()
    {
        var quarto = await CadastrarQuartoAsync();

        using var resposta = await EnviarAsync(HttpMethod.Put, $"/api/quartos/{quarto.Id}",
            new AtualizarQuartoRequest(TipoQuarto.Casal, 2, 200m));

        Assert.Equal(quarto with { Tipo = TipoQuarto.Casal, Capacidade = 2, ValorDiaria = 200m },
            await LerAsync<QuartoResponse>(resposta, HttpStatusCode.OK));
    }

    [Fact]
    public async Task PatchAtivar_ReativaQuartoDesativado()
    {
        var quarto = await CadastrarQuartoAsync();
        using var desativacao = await EnviarAsync(HttpMethod.Patch, $"/api/quartos/{quarto.Id}/desativar");
        Assert.False((await LerAsync<QuartoResponse>(desativacao, HttpStatusCode.OK)).Ativo);

        using var resposta = await EnviarAsync(HttpMethod.Patch, $"/api/quartos/{quarto.Id}/ativar");

        Assert.True((await LerAsync<QuartoResponse>(resposta, HttpStatusCode.OK)).Ativo);
    }

    [Fact]
    public async Task PatchDesativar_DesativaQuartoAtivo()
    {
        var quarto = await CadastrarQuartoAsync();

        using var resposta = await EnviarAsync(HttpMethod.Patch, $"/api/quartos/{quarto.Id}/desativar");

        Assert.False((await LerAsync<QuartoResponse>(resposta, HttpStatusCode.OK)).Ativo);
    }

    [Fact]
    public async Task Delete_Retorna204ERemoveQuarto()
    {
        var quarto = await CadastrarQuartoAsync();

        using var resposta = await Cliente.DeleteAsync($"/api/quartos/{quarto.Id}");
        using var consulta = await Cliente.GetAsync($"/api/quartos/{quarto.Id}");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
    }
}
