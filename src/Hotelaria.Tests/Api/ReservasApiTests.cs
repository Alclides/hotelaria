using System.Net;
using Hotelaria.Core.DTOs;
using Hotelaria.Core.Common;
using Hotelaria.Core.Enums;
using Xunit;

namespace Hotelaria.Tests.Api;

public class ReservasApiTests : ApiTestBase
{
    [Fact]
    public async Task Post_RetornaReservaConfirmadaELocalizacao()
    {
        var pedido = await NovoPedidoDeReservaAsync();

        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/reservas", pedido);

        var reserva = await LerAsync<ReservaResponse>(resposta, HttpStatusCode.Created);
        Assert.Equal(pedido.QuartoId, reserva.QuartoId);
        Assert.Equal(pedido.HospedeId, reserva.HospedeId);
        Assert.Equal(StatusDaReserva.Confirmada, reserva.Status);
        Assert.Equal(300m, reserva.ValorTotal);
        Assert.EndsWith($"/api/reservas/{reserva.Id}", resposta.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task GetLista_PaginaPorDataDeEntradaEPreservaTotal()
    {
        var reserva = await CadastrarReservaAsync();
        var pedido = new CriarReservaRequest(reserva.HospedeId, reserva.QuartoId,
            reserva.DataEntrada.AddDays(-2), reserva.DataEntrada, 1);
        using var cadastro = await EnviarAsync(HttpMethod.Post, "/api/reservas", pedido);
        Assert.Equal(HttpStatusCode.Created, cadastro.StatusCode);

        using var resposta = await Cliente.GetAsync("/api/reservas?pagina=2&tamanhoPagina=1");

        var pagina = await LerAsync<ResultadoPaginado<ReservaResponse>>(resposta, HttpStatusCode.OK);
        Assert.Equal(reserva, Assert.Single(pagina.Itens));
        Assert.Equal(2, pagina.PaginaAtual);
        Assert.Equal(1, pagina.TamanhoPagina);
        Assert.Equal(2, pagina.TotalRegistros);
        Assert.Equal(2, pagina.TotalPaginas);
        Assert.True(pagina.TemPaginaAnterior);
        Assert.False(pagina.TemProximaPagina);
    }

    [Fact]
    public async Task GetLista_BuscaPorHospedeQuartoOuSituacao()
    {
        var reserva = await CadastrarReservaAsync();
        using var cadastroHospede = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
            new CriarHospedeRequest("Ana Silva", "98765432100", "ana@example.com", "11900000001"));
        var ana = await LerAsync<HospedeResponse>(cadastroHospede, HttpStatusCode.Created);
        using var cadastroQuarto = await EnviarAsync(HttpMethod.Post, "/api/quartos",
            new CriarQuartoRequest(102, TipoQuarto.Solteiro, 1, 150m));
        var quarto = await LerAsync<QuartoResponse>(cadastroQuarto, HttpStatusCode.Created);
        using var cadastroReserva = await EnviarAsync(HttpMethod.Post, "/api/reservas",
            new CriarReservaRequest(ana.Id, quarto.Id, reserva.DataEntrada, reserva.DataSaida, 1));
        await LerAsync<ReservaResponse>(cadastroReserva, HttpStatusCode.Created);

        using var checkIn = await EnviarAsync(HttpMethod.Patch, $"/api/reservas/{reserva.Id}/check-in");
        var emAndamento = await LerAsync<ReservaResponse>(checkIn, HttpStatusCode.OK);

        foreach (var termo in new[] { "TESTE", "101", "Em andamento" })
        {
            using var resposta = await Cliente.GetAsync("/api/reservas?tamanhoPagina=1&busca=" + Uri.EscapeDataString(termo));
            var pagina = await LerAsync<ResultadoPaginado<ReservaResponse>>(resposta, HttpStatusCode.OK);
            Assert.Equal(emAndamento, Assert.Single(pagina.Itens));
            Assert.Equal(1, pagina.TotalRegistros);
        }
    }

    [Fact]
    public async Task GetPorId_RetornaReservaCadastrada()
    {
        var reserva = await CadastrarReservaAsync();

        using var resposta = await Cliente.GetAsync($"/api/reservas/{reserva.Id}");

        Assert.Equal(reserva, await LerAsync<ReservaResponse>(resposta, HttpStatusCode.OK));
    }

    [Fact]
    public async Task PatchCheckIn_DeixaReservaEmAndamento()
    {
        var reserva = await CadastrarReservaAsync();

        using var resposta = await EnviarAsync(HttpMethod.Patch, $"/api/reservas/{reserva.Id}/check-in");

        Assert.Equal(StatusDaReserva.EmAndamento, (await LerAsync<ReservaResponse>(resposta, HttpStatusCode.OK)).Status);
    }

    [Fact]
    public async Task PatchCheckOut_FinalizaReservaEmAndamento()
    {
        var reserva = await CadastrarReservaAsync();
        using var checkIn = await EnviarAsync(HttpMethod.Patch, $"/api/reservas/{reserva.Id}/check-in");
        Assert.Equal(StatusDaReserva.EmAndamento, (await LerAsync<ReservaResponse>(checkIn, HttpStatusCode.OK)).Status);

        using var resposta = await EnviarAsync(HttpMethod.Patch, $"/api/reservas/{reserva.Id}/check-out");

        Assert.Equal(StatusDaReserva.Finalizada, (await LerAsync<ReservaResponse>(resposta, HttpStatusCode.OK)).Status);
    }

    [Fact]
    public async Task PatchCancelar_CancelaReservaConfirmada()
    {
        var reserva = await CadastrarReservaAsync();

        using var resposta = await EnviarAsync(HttpMethod.Patch, $"/api/reservas/{reserva.Id}/cancelar");

        Assert.Equal(StatusDaReserva.Cancelada, (await LerAsync<ReservaResponse>(resposta, HttpStatusCode.OK)).Status);
    }

    [Fact]
    public async Task Delete_Retorna204ERemoveReservaConfirmada()
    {
        var reserva = await CadastrarReservaAsync();

        using var resposta = await Cliente.DeleteAsync($"/api/reservas/{reserva.Id}");
        using var consulta = await Cliente.GetAsync($"/api/reservas/{reserva.Id}");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
    }
}
