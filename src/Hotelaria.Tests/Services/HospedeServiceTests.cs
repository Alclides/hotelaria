using Hotelaria.Core.Common;
using Hotelaria.Core.DTOs;
using Hotelaria.Core.Enums;
using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Model;
using Hotelaria.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hotelaria.Tests.Services;

public class HospedeServiceTests
{
    private static readonly CriarHospedeRequest Cadastro = new(
        "Hóspede Teste", "12345678909", "teste@example.com", "11900000000");

    private readonly HospedeRepositoryFake hospedes = new();
    private readonly ReservasVinculadasStub reservas = new();
    private readonly HospedeService service;

    public HospedeServiceTests()
    {
        service = new HospedeService(hospedes, reservas, NullLogger<HospedeService>.Instance);
    }

    [Fact]
    public async Task CriarAsync_NormalizaNomeCpfEmailETelefone()
    {
        var pedido = new CriarHospedeRequest("  Hóspede Teste  ", "123.456.789-09",
            "  TESTE@EXAMPLE.COM  ", "  11900000000  ");

        var resposta = await service.CriarAsync(pedido);

        Assert.Equal(Cadastro.Nome, resposta.Nome);
        Assert.Equal(Cadastro.Cpf, resposta.Cpf);
        Assert.Equal(Cadastro.Email, resposta.Email);
        Assert.Equal(Cadastro.Telefone, resposta.Telefone);
        Assert.Equal(resposta.Id, Assert.IsType<Hospede>(hospedes.Adicionado).Id);
    }

    [Theory]
    [InlineData("1234567890")]
    [InlineData("123456789012")]
    public async Task CriarAsync_RecusaCpfForaDoTamanho(string cpf)
    {
        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(Cadastro with { Cpf = cpf }));

        Assert.Null(hospedes.Adicionado);
    }

    [Theory]
    [InlineData("Al")]
    [InlineData("   ")]
    public async Task CriarAsync_RecusaNomeCurtoOuEmBranco(string nome)
    {
        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(Cadastro with { Nome = nome }));

        Assert.Null(hospedes.Adicionado);
    }

    [Fact]
    public async Task CriarAsync_RecusaEmailInvalido()
    {
        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(Cadastro with { Email = "invalido" }));

        Assert.Null(hospedes.Adicionado);
    }

    [Fact]
    public async Task CriarAsync_RecusaTelefoneEmBranco()
    {
        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(Cadastro with { Telefone = "  " }));

        Assert.Null(hospedes.Adicionado);
    }

    [Fact]
    public async Task CriarAsync_RecusaCpfDuplicadoMesmoComMascara()
    {
        PrepararHospede();

        await Assert.ThrowsAsync<DomainException>(() => service.CriarAsync(Cadastro with { Cpf = "123.456.789-09" }));

        Assert.Null(hospedes.Adicionado);
    }

    [Fact]
    public async Task AtualizarAsync_AlteraSomenteOCampoEnviado()
    {
        var hospede = PrepararHospede();

        var resposta = await service.AtualizarAsync(hospede.Id, new(null, "novo@example.com", null));

        Assert.Equal(new HospedeResponse(hospede.Id, Cadastro.Nome, Cadastro.Cpf, "novo@example.com", Cadastro.Telefone), resposta);
        Assert.Same(hospede, hospedes.Atualizado);
    }

    [Fact]
    public async Task AtualizarAsync_RecusaDadoInvalido()
    {
        var hospede = PrepararHospede();

        await Assert.ThrowsAsync<DomainException>(() => service.AtualizarAsync(hospede.Id, new(null, "invalido", null)));

        Assert.Equal(Cadastro.Email, hospede.Email);
        Assert.Null(hospedes.Atualizado);
    }

    [Fact]
    public async Task RemoverAsync_RecusaHospedeComReservaVinculada()
    {
        var hospede = PrepararHospede();
        var quarto = new Quarto(101, TipoQuarto.Solteiro, 1, 100m);
        var entrada = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
        reservas.Reserva = new Reserva(hospede, quarto, entrada, entrada.AddDays(1), 1);

        await Assert.ThrowsAsync<DomainException>(() => service.RemoverAsync(hospede.Id));

        Assert.Null(hospedes.Removido);
    }

    [Fact]
    public async Task RemoverAsync_PermiteHospedeSemReservas()
    {
        var hospede = PrepararHospede();

        await service.RemoverAsync(hospede.Id);

        Assert.Same(hospede, hospedes.Removido);
    }

    [Fact]
    public async Task ObterPorIdAsync_RetornaHospedeCadastrado()
    {
        var hospede = PrepararHospede();

        Assert.Equal(HospedeResponse.De(hospede), await service.ObterPorIdAsync(hospede.Id));
    }

    [Fact]
    public async Task ObterPorIdAsync_RecusaIdInexistente()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(() => service.ObterPorIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ListarAsync_RetornaListaVaziaSemHospedes()
    {
        Assert.Empty(await service.ListarAsync());
    }

    [Fact]
    public async Task ListarAsync_RetornaHospedeCadastrado()
    {
        var hospede = PrepararHospede();

        Assert.Equal(HospedeResponse.De(hospede), Assert.Single(await service.ListarAsync()));
    }

    private Hospede PrepararHospede()
    {
        var hospede = new Hospede(Cadastro.Nome, Cadastro.Cpf, Cadastro.Email, Cadastro.Telefone);
        hospedes.Existente = hospede;
        return hospede;
    }

    private sealed class HospedeRepositoryFake : IHospedeRepository
    {
        public Hospede? Existente { get; set; }
        public Hospede? Adicionado { get; private set; }
        public Hospede? Atualizado { get; private set; }
        public Hospede? Removido { get; private set; }

        public Task<Hospede?> ObterPorIdAsync(Guid id) =>
            Task.FromResult(Existente?.Id == id ? Existente : null);

        public Task<ResultadoPaginado<Hospede>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Hospede>> ListarAsync() =>
            Task.FromResult<IReadOnlyList<Hospede>>(Existente is { } hospede ? [hospede] : []);

        public Task<bool> ExisteCpfAsync(string cpf) => Task.FromResult(Existente?.Cpf == cpf);

        public Task AdicionarAsync(Hospede hospede)
        {
            Adicionado = hospede;
            return Task.CompletedTask;
        }

        public Task AtualizarAsync(Hospede hospede)
        {
            Atualizado = hospede;
            return Task.CompletedTask;
        }

        public Task RemoverAsync(Hospede hospede)
        {
            Removido = hospede;
            return Task.CompletedTask;
        }
    }
}
