using Hotelaria.Core.Common;
using Hotelaria.Core.DTOs;
using Hotelaria.Core.Enums;
using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Model;
using Hotelaria.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hotelaria.Tests.Services;

public class ReservaServiceTests
{
    private readonly Hospede hospede = new("Hóspede Teste", "11122233396", "teste@example.com", "11900000000");
    private readonly Quarto quarto = new(101, TipoQuarto.Solteiro, 1, 150m);
    private readonly DateOnly entrada = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
    private readonly ReservaRepositoryFake reservas = new();
    private readonly ReservaService service;

    public ReservaServiceTests()
    {
        service = new ReservaService(reservas, new HospedeRepositoryStub(hospede),
            new QuartoRepositoryStub(quarto), NullLogger<ReservaService>.Instance);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, 3)]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    public async Task CriarAsync_RecusaPeriodosSobrepostosNoMesmoQuarto(int inicio, int fim)
    {
        PrepararReserva();

        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(NovoPedido(inicio, fim)));

        Assert.Null(reservas.Adicionada);
    }

    [Theory]
    [InlineData(-2, 0)]
    [InlineData(3, 5)]
    public async Task CriarAsync_ConfirmaReservaEmPeriodoConsecutivo(int inicio, int fim)
    {
        PrepararReserva();
        var pedido = NovoPedido(inicio, fim);

        var resposta = await service.CriarAsync(pedido);

        Assert.Equal(StatusDaReserva.Confirmada, resposta.Status);
        Assert.Equal(pedido.DataEntrada, resposta.DataEntrada);
        Assert.Equal(pedido.DataSaida, resposta.DataSaida);
        Assert.Equal(resposta.Id, Assert.IsType<Reserva>(reservas.Adicionada).Id);
    }

    [Fact]
    public async Task CriarAsync_RecusaSobreposicaoComReservaEmAndamento()
    {
        PrepararReserva(StatusDaReserva.EmAndamento);

        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(NovoPedido(1, 2)));

        Assert.Null(reservas.Adicionada);
    }

    [Theory]
    [InlineData(StatusDaReserva.Cancelada)]
    [InlineData(StatusDaReserva.Finalizada)]
    public async Task CriarAsync_AceitaMesmoPeriodoQuandoReservaAnteriorNaoOcupaOQuarto(StatusDaReserva status)
    {
        PrepararReserva(status);

        var resposta = await service.CriarAsync(NovoPedido(0, 3));

        Assert.Equal(StatusDaReserva.Confirmada, resposta.Status);
        Assert.Equal(resposta.Id, Assert.IsType<Reserva>(reservas.Adicionada).Id);
    }

    [Fact]
    public async Task FazerCheckInAsync_ColocaReservaConfirmadaEmAndamento()
    {
        var reserva = PrepararReserva();

        var resposta = await service.FazerCheckInAsync(reserva.Id);

        Assert.Equal(StatusDaReserva.EmAndamento, resposta.Status);
        Assert.Same(reserva, reservas.Atualizada);
    }

    [Theory]
    [InlineData(StatusDaReserva.EmAndamento)]
    [InlineData(StatusDaReserva.Finalizada)]
    [InlineData(StatusDaReserva.Cancelada)]
    public async Task FazerCheckInAsync_RecusaReservaQueNaoEstaConfirmada(StatusDaReserva status)
    {
        var reserva = PrepararReserva(status);

        await Assert.ThrowsAsync<DomainException>(() => service.FazerCheckInAsync(reserva.Id));

        Assert.Equal(status, reserva.Status);
        Assert.Null(reservas.Atualizada);
    }

    [Fact]
    public async Task FazerCheckOutAsync_FinalizaReservaEmAndamento()
    {
        var reserva = PrepararReserva(StatusDaReserva.EmAndamento);

        var resposta = await service.FazerCheckOutAsync(reserva.Id);

        Assert.Equal(StatusDaReserva.Finalizada, resposta.Status);
        Assert.Same(reserva, reservas.Atualizada);
    }

    [Theory]
    [InlineData(StatusDaReserva.Confirmada)]
    [InlineData(StatusDaReserva.Finalizada)]
    [InlineData(StatusDaReserva.Cancelada)]
    public async Task FazerCheckOutAsync_RecusaReservaQueNaoEstaEmAndamento(StatusDaReserva status)
    {
        var reserva = PrepararReserva(status);

        await Assert.ThrowsAsync<DomainException>(() => service.FazerCheckOutAsync(reserva.Id));

        Assert.Equal(status, reserva.Status);
        Assert.Null(reservas.Atualizada);
    }

    [Fact]
    public async Task RemoverAsync_BloqueiaExclusaoDeReservaEmAndamento()
    {
        var reserva = PrepararReserva(StatusDaReserva.EmAndamento);

        await Assert.ThrowsAsync<DomainException>(() => service.RemoverAsync(reserva.Id));

        Assert.Null(reservas.Removida);
    }

    [Fact]
    public async Task RemoverAsync_PermiteExclusaoDeReservaFinalizada()
    {
        var reserva = PrepararReserva(StatusDaReserva.Finalizada);

        await service.RemoverAsync(reserva.Id);

        Assert.Same(reserva, reservas.Removida);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CriarAsync_RecusaHospedeOuQuartoInexistente(bool hospedeInexistente)
    {
        var pedido = NovoPedido(0, 3);
        var idInexistente = Guid.NewGuid();
        pedido = hospedeInexistente
            ? pedido with { HospedeId = idInexistente }
            : pedido with { QuartoId = idInexistente };

        await Assert.ThrowsAsync<NaoEncontradoException>(() => service.CriarAsync(pedido));

        Assert.Null(reservas.Adicionada);
    }

    [Fact]
    public async Task CriarAsync_RecusaQuartoDesativado()
    {
        quarto.Desativar();

        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(NovoPedido(0, 3)));

        Assert.Null(reservas.Adicionada);
    }

    [Fact]
    public async Task CriarAsync_RecusaEntradaNoPassado()
    {
        var ontem = DateOnly.FromDateTime(DateTime.Today).AddDays(-1);
        var pedido = NovoPedido(0, 3) with { DataEntrada = ontem };

        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(pedido));

        Assert.Null(reservas.Adicionada);
    }

    [Fact]
    public async Task CriarAsync_AceitaEntradaHoje()
    {
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var pedido = NovoPedido(0, 3) with { DataEntrada = hoje };

        var resposta = await service.CriarAsync(pedido);

        Assert.Equal(hoje, resposta.DataEntrada);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CriarAsync_RecusaSaidaNoDiaDaEntradaOuAntes(int fim)
    {
        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(NovoPedido(0, fim)));

        Assert.Null(reservas.Adicionada);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task CriarAsync_RecusaOcupacaoForaDaCapacidade(int quantidade)
    {
        var pedido = NovoPedido(0, 3) with { QuantidadeHospedes = quantidade };

        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(pedido));

        Assert.Null(reservas.Adicionada);
    }

    [Fact]
    public async Task CriarAsync_AceitaCapacidadeMaximaECalculaDiarias()
    {
        quarto.Atualizar(TipoQuarto.Casal, 2, 149.90m);
        var pedido = NovoPedido(0, 3) with { QuantidadeHospedes = 2 };

        var resposta = await service.CriarAsync(pedido);

        Assert.Equal(2, resposta.QuantidadeHospedes);
        Assert.Equal(3, resposta.Noites);
        Assert.Equal(449.70m, resposta.ValorTotal);
    }

    [Fact]
    public async Task CriarAsync_AceitaMesmoPeriodoEmOutroQuarto()
    {
        var outroQuarto = new Quarto(102, TipoQuarto.Solteiro, 1, 150m);
        reservas.Existente = new Reserva(hospede, outroQuarto, entrada, entrada.AddDays(3), 1);

        var resposta = await service.CriarAsync(NovoPedido(0, 3));

        Assert.Equal(quarto.Id, resposta.QuartoId);
        Assert.Equal(resposta.Id, Assert.IsType<Reserva>(reservas.Adicionada).Id);
    }

    [Fact]
    public async Task CancelarAsync_CancelaReservaConfirmada()
    {
        var reserva = PrepararReserva();

        var resposta = await service.CancelarAsync(reserva.Id);

        Assert.Equal(StatusDaReserva.Cancelada, resposta.Status);
        Assert.Same(reserva, reservas.Atualizada);
    }

    [Theory]
    [InlineData(StatusDaReserva.EmAndamento)]
    [InlineData(StatusDaReserva.Finalizada)]
    [InlineData(StatusDaReserva.Cancelada)]
    public async Task CancelarAsync_RecusaReservaQueNaoEstaConfirmada(StatusDaReserva status)
    {
        var reserva = PrepararReserva(status);

        await Assert.ThrowsAsync<DomainException>(() => service.CancelarAsync(reserva.Id));

        Assert.Equal(status, reserva.Status);
        Assert.Null(reservas.Atualizada);
    }

    [Theory]
    [InlineData(StatusDaReserva.Confirmada)]
    [InlineData(StatusDaReserva.Cancelada)]
    public async Task RemoverAsync_PermiteExclusaoDeReservaConfirmadaOuCancelada(StatusDaReserva status)
    {
        var reserva = PrepararReserva(status);

        await service.RemoverAsync(reserva.Id);

        Assert.Same(reserva, reservas.Removida);
    }

    [Fact]
    public async Task ObterPorIdAsync_RetornaReservaExistente()
    {
        var reserva = PrepararReserva();

        var resposta = await service.ObterPorIdAsync(reserva.Id);

        Assert.Equal(ReservaResponse.De(reserva), resposta);
    }

    [Fact]
    public async Task ObterPorIdAsync_RecusaIdInexistente()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(() => service.ObterPorIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ListarAsync_RetornaListaVaziaSemReservas()
    {
        Assert.Empty(await service.ListarAsync());
    }

    [Fact]
    public async Task ListarAsync_RetornaReservaCadastrada()
    {
        var reserva = PrepararReserva();

        Assert.Equal(ReservaResponse.De(reserva), Assert.Single(await service.ListarAsync()));
    }

    private CriarReservaRequest NovoPedido(int inicio, int fim) =>
        new(hospede.Id, quarto.Id, entrada.AddDays(inicio), entrada.AddDays(fim), 1);

    private Reserva PrepararReserva(StatusDaReserva status = StatusDaReserva.Confirmada)
    {
        var reserva = new Reserva(hospede, quarto, entrada, entrada.AddDays(3), 1);

        if (status is StatusDaReserva.EmAndamento or StatusDaReserva.Finalizada)
            reserva.FazerCheckIn();
        if (status == StatusDaReserva.Finalizada)
            reserva.FazerCheckOut();
        if (status == StatusDaReserva.Cancelada)
            reserva.Cancelar();

        reservas.Existente = reserva;
        return reserva;
    }

    private sealed class ReservaRepositoryFake : IReservaRepository
    {
        public Reserva? Existente { get; set; }
        public Reserva? Adicionada { get; private set; }
        public Reserva? Atualizada { get; private set; }
        public Reserva? Removida { get; private set; }

        public Task<Reserva?> ObterPorIdAsync(Guid id) =>
            Task.FromResult(Existente?.Id == id ? Existente : null);

        public Task<IReadOnlyList<Reserva>> ListarPorQuartoAsync(Guid quartoId) =>
            Task.FromResult<IReadOnlyList<Reserva>>(Existente is { } reserva && reserva.QuartoId == quartoId ? [reserva] : []);

        public Task AdicionarAsync(Reserva reserva)
        {
            Adicionada = reserva;
            return Task.CompletedTask;
        }

        public Task AtualizarAsync(Reserva reserva)
        {
            Atualizada = reserva;
            return Task.CompletedTask;
        }

        public Task RemoverAsync(Reserva reserva)
        {
            Removida = reserva;
            return Task.CompletedTask;
        }

        public Task<ResultadoPaginado<Reserva>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Reserva>> ListarAsync() =>
            Task.FromResult<IReadOnlyList<Reserva>>(Existente is { } reserva ? [reserva] : []);
        public Task<IReadOnlyList<Reserva>> ListarPorHospedeAsync(Guid hospedeId) => throw new NotSupportedException();
    }

    private sealed class HospedeRepositoryStub(Hospede hospede) : IHospedeRepository
    {
        public Task<Hospede?> ObterPorIdAsync(Guid id) =>
            Task.FromResult<Hospede?>(hospede.Id == id ? hospede : null);

        public Task<ResultadoPaginado<Hospede>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Hospede>> ListarAsync() => throw new NotSupportedException();
        public Task<bool> ExisteCpfAsync(string cpf) => throw new NotSupportedException();
        public Task AdicionarAsync(Hospede hospede) => throw new NotSupportedException();
        public Task AtualizarAsync(Hospede hospede) => throw new NotSupportedException();
        public Task RemoverAsync(Hospede hospede) => throw new NotSupportedException();
    }

    private sealed class QuartoRepositoryStub(Quarto quarto) : IQuartoRepository
    {
        public Task<Quarto?> ObterPorIdAsync(Guid id) =>
            Task.FromResult<Quarto?>(quarto.Id == id ? quarto : null);

        public Task<ResultadoPaginado<Quarto>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Quarto>> ListarAsync() => throw new NotSupportedException();
        public Task<bool> ExisteNumeroAsync(int numero) => throw new NotSupportedException();
        public Task AdicionarAsync(Quarto quarto) => throw new NotSupportedException();
        public Task AtualizarAsync(Quarto quarto) => throw new NotSupportedException();
        public Task RemoverAsync(Quarto quarto) => throw new NotSupportedException();
    }
}
