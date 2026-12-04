using System.Net;
using Hotelaria.Core.DTOs;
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
    public async Task GetLista_RetornaReservaCadastrada()
    {
        var reserva = await CadastrarReservaAsync();

        using var resposta = await Cliente.GetAsync("/api/reservas");

        Assert.Equal(reserva, Assert.Single(await LerAsync<ReservaResponse[]>(resposta, HttpStatusCode.OK)));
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
