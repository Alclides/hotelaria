using Hotelaria.Core.Common;
using Hotelaria.Core.DTOs;
using Hotelaria.Core.Enums;
using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Model;
using Hotelaria.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hotelaria.Tests.Services;

public class QuartoServiceTests
{
    private static readonly CriarQuartoRequest Cadastro = new(101, TipoQuarto.Solteiro, 1, 100m);
    private readonly QuartoRepositoryFake quartos = new();
    private readonly ReservasVinculadasStub reservas = new();
    private readonly QuartoService service;

    public QuartoServiceTests()
    {
        service = new QuartoService(quartos, reservas, NullLogger<QuartoService>.Instance);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public async Task CriarAsync_AceitaLimitesDeCapacidade(int capacidade)
    {
        var resposta = await service.CriarAsync(Cadastro with { Capacidade = capacidade });

        Assert.Equal(capacidade, resposta.Capacidade);
        Assert.True(resposta.Ativo);
        Assert.Equal(resposta.Id, Assert.IsType<Quarto>(quartos.Adicionado).Id);
    }

    [Fact]
    public async Task CriarAsync_RecusaNumeroZero()
    {
        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(Cadastro with { Numero = 0 }));

        Assert.Null(quartos.Adicionado);
    }

    [Fact]
    public async Task CriarAsync_RecusaTipoDesconhecido()
    {
        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(Cadastro with { Tipo = (TipoQuarto)999 }));

        Assert.Null(quartos.Adicionado);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task CriarAsync_RecusaCapacidadeForaDosLimites(int capacidade)
    {
        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(Cadastro with { Capacidade = capacidade }));

        Assert.Null(quartos.Adicionado);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CriarAsync_RecusaDiariaNaoPositiva(int diaria)
    {
        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(Cadastro with { ValorDiaria = diaria }));

        Assert.Null(quartos.Adicionado);
    }

    [Fact]
    public async Task CriarAsync_RecusaNumeroDuplicado()
    {
        PrepararQuarto();

        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(Cadastro));

        Assert.Null(quartos.Adicionado);
    }

    [Fact]
    public async Task AtualizarAsync_AlteraTipoCapacidadeEDiaria()
    {
        var quarto = PrepararQuarto();

        var resposta = await service.AtualizarAsync(quarto.Id, new(TipoQuarto.Casal, 2, 120m));

        Assert.Equal(new QuartoResponse(quarto.Id, Cadastro.Numero, TipoQuarto.Casal, 2, 120m, true), resposta);
        Assert.Same(quarto, quartos.Atualizado);
    }

    [Fact]
    public async Task AtualizarAsync_RecusaDadosInvalidosSemAlterarQuarto()
    {
        var quarto = PrepararQuarto();
        var original = QuartoResponse.De(quarto);

        await Assert.ThrowsAsync<DomainException>(() => service.AtualizarAsync(quarto.Id, new(TipoQuarto.Casal, 2, 0)));

        Assert.Equal(original, QuartoResponse.De(quarto));
        Assert.Null(quartos.Atualizado);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AtivarAsync_DeixaQuartoAtivoIndependentementeDoEstadoAnterior(bool ativo)
    {
        var quarto = PrepararQuarto();
        if (!ativo)
            quarto.Desativar();

        var resposta = await service.AtivarAsync(quarto.Id);

        Assert.True(resposta.Ativo);
        Assert.Same(quarto, quartos.Atualizado);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DesativarAsync_DeixaQuartoInativoIndependentementeDoEstadoAnterior(bool ativo)
    {
        var quarto = PrepararQuarto();
        if (!ativo)
            quarto.Desativar();

        var resposta = await service.DesativarAsync(quarto.Id);

        Assert.False(resposta.Ativo);
        Assert.Same(quarto, quartos.Atualizado);
    }

    [Fact]
    public async Task RemoverAsync_RecusaQuartoComReservaVinculada()
    {
        var quarto = PrepararQuarto();
        var hospede = new Hospede("Hóspede Teste", "12345678909", "teste@example.com", "11900000000");
        var entrada = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
        reservas.Reserva = new Reserva(hospede, quarto, entrada, entrada.AddDays(1), 1);

        await Assert.ThrowsAsync<DomainException>(() => service.RemoverAsync(quarto.Id));

        Assert.Null(quartos.Removido);
    }

    [Fact]
    public async Task RemoverAsync_PermiteQuartoSemReservas()
    {
        var quarto = PrepararQuarto();

        await service.RemoverAsync(quarto.Id);

        Assert.Same(quarto, quartos.Removido);
    }

    [Fact]
    public async Task ObterPorIdAsync_RetornaQuartoCadastrado()
    {
        var quarto = PrepararQuarto();

        Assert.Equal(QuartoResponse.De(quarto), await service.ObterPorIdAsync(quarto.Id));
    }

    [Fact]
    public async Task ObterPorIdAsync_RecusaIdInexistente()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(() => service.ObterPorIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ListarAsync_RetornaListaVaziaSemQuartos()
    {
        Assert.Empty(await service.ListarAsync());
    }

    [Fact]
    public async Task ListarAsync_RetornaQuartoCadastrado()
    {
        var quarto = PrepararQuarto();

        Assert.Equal(QuartoResponse.De(quarto), Assert.Single(await service.ListarAsync()));
    }

    private Quarto PrepararQuarto()
    {
        var quarto = new Quarto(Cadastro.Numero, Cadastro.Tipo, Cadastro.Capacidade, Cadastro.ValorDiaria);
        quartos.Existente = quarto;
        return quarto;
    }

    private sealed class QuartoRepositoryFake : IQuartoRepository
    {
        public Quarto? Existente { get; set; }
        public Quarto? Adicionado { get; private set; }
        public Quarto? Atualizado { get; private set; }
        public Quarto? Removido { get; private set; }

        public Task<Quarto?> ObterPorIdAsync(Guid id) =>
            Task.FromResult(Existente?.Id == id ? Existente : null);

        public Task<ResultadoPaginado<Quarto>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Quarto>> ListarAsync() =>
            Task.FromResult<IReadOnlyList<Quarto>>(Existente is { } quarto ? [quarto] : []);

        public Task<bool> ExisteNumeroAsync(int numero) => Task.FromResult(Existente?.Numero == numero);

        public Task AdicionarAsync(Quarto quarto)
        {
            Adicionado = quarto;
            return Task.CompletedTask;
        }

        public Task AtualizarAsync(Quarto quarto)
        {
            Atualizado = quarto;
            return Task.CompletedTask;
        }

        public Task RemoverAsync(Quarto quarto)
        {
            Removido = quarto;
            return Task.CompletedTask;
        }
    }
}
