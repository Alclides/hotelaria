using Hotelaria.Core.Enums;
using Hotelaria.Core.Model;
using Hotelaria.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hotelaria.Tests.Persistencia;

public class SqliteTests : IAsyncLifetime
{
    private readonly BancoDeTeste banco = new();
    private readonly DateOnly entrada = DateOnly.FromDateTime(DateTime.Today).AddDays(7);

    public Task InitializeAsync() => banco.MigrarAsync();

    public Task DisposeAsync()
    {
        banco.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task MigracaoInicial_CriaTabelasEmBancoVazio()
    {
        await using var contexto = banco.CriarContexto();

        Assert.Contains(await contexto.Database.GetAppliedMigrationsAsync(),
            migracao => migracao.EndsWith("_CriacaoInicial", StringComparison.Ordinal));
        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
        Assert.Empty(await contexto.Hospedes.ToListAsync());
        Assert.Empty(await contexto.Quartos.ToListAsync());
        Assert.Empty(await contexto.Reservas.ToListAsync());
    }

    [Fact]
    public async Task SalvarHospede_RecusaCpfDuplicadoNoBanco()
    {
        await using var contexto = banco.CriarContexto();
        var hospedes = new HospedeRepository(contexto);
        await hospedes.AdicionarAsync(NovoHospede());

        var erro = await Assert.ThrowsAsync<DbUpdateException>(() => hospedes.AdicionarAsync(NovoHospede("Outra Pessoa")));

        Assert.Equal(2067, Assert.IsType<SqliteException>(erro.InnerException).SqliteExtendedErrorCode);
    }

    [Fact]
    public async Task SalvarQuarto_RecusaNumeroDuplicadoNoBanco()
    {
        await using var contexto = banco.CriarContexto();
        var quartos = new QuartoRepository(contexto);
        await quartos.AdicionarAsync(NovoQuarto());

        var erro = await Assert.ThrowsAsync<DbUpdateException>(() => quartos.AdicionarAsync(NovoQuarto()));

        Assert.Equal(2067, Assert.IsType<SqliteException>(erro.InnerException).SqliteExtendedErrorCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExcluirEntidadeVinculada_PreservaReservaERejeitaExclusao(bool excluirHospede)
    {
        var hospede = NovoHospede();
        var quarto = NovoQuarto();
        var reserva = NovaReserva(hospede, quarto);
        await using (var contexto = banco.CriarContexto())
        {
            contexto.AddRange(hospede, quarto, reserva);
            await contexto.SaveChangesAsync();
        }

        await using (var contexto = banco.CriarContexto())
        {
            var erro = await Assert.ThrowsAsync<DbUpdateException>(() => excluirHospede
                ? new HospedeRepository(contexto).RemoverAsync(hospede)
                : new QuartoRepository(contexto).RemoverAsync(quarto));
            Assert.Equal(19, Assert.IsType<SqliteException>(erro.InnerException).SqliteErrorCode);
        }

        await using var consulta = banco.CriarContexto();
        Assert.Equal(hospede.Id, (await consulta.Hospedes.SingleAsync()).Id);
        Assert.Equal(quarto.Id, (await consulta.Quartos.SingleAsync()).Id);
        Assert.Equal(reserva.Id, (await consulta.Reservas.SingleAsync()).Id);
    }

    [Fact]
    public async Task ListarPorQuarto_FiltraPeloQuartoSolicitado()
    {
        await using var contexto = banco.CriarContexto();
        var hospede = NovoHospede();
        var primeiroQuarto = NovoQuarto(101);
        var segundoQuarto = NovoQuarto(102);
        var reserva = NovaReserva(hospede, segundoQuarto);
        contexto.AddRange(hospede, primeiroQuarto, segundoQuarto, NovaReserva(hospede, primeiroQuarto), reserva);
        await contexto.SaveChangesAsync();

        var resultado = await new ReservaRepository(contexto).ListarPorQuartoAsync(segundoQuarto.Id);

        Assert.Equal(reserva.Id, Assert.Single(resultado).Id);
    }

    [Fact]
    public async Task ListarPorHospede_FiltraPeloHospedeSolicitado()
    {
        await using var contexto = banco.CriarContexto();
        var primeiroHospede = NovoHospede();
        var segundoHospede = NovoHospede("Outro Hóspede", "98765432100");
        var quarto = NovoQuarto();
        var reserva = NovaReserva(segundoHospede, quarto, 3);
        contexto.AddRange(primeiroHospede, segundoHospede, quarto, NovaReserva(primeiroHospede, quarto), reserva);
        await contexto.SaveChangesAsync();

        var resultado = await new ReservaRepository(contexto).ListarPorHospedeAsync(segundoHospede.Id);

        Assert.Equal(reserva.Id, Assert.Single(resultado).Id);
    }

    [Fact]
    public async Task ListarHospedes_OrdenaPorNome()
    {
        await using var contexto = banco.CriarContexto();
        contexto.AddRange(NovoHospede("Zelia"), NovoHospede("Ana", "98765432100"));
        await contexto.SaveChangesAsync();

        var resultado = await new HospedeRepository(contexto).ListarAsync();

        Assert.Equal(["Ana", "Zelia"], resultado.Select(hospede => hospede.Nome));
    }

    [Fact]
    public async Task ListarQuartos_OrdenaPorNumero()
    {
        await using var contexto = banco.CriarContexto();
        contexto.AddRange(NovoQuarto(201), NovoQuarto(101));
        await contexto.SaveChangesAsync();

        var resultado = await new QuartoRepository(contexto).ListarAsync();

        Assert.Equal([101, 201], resultado.Select(quarto => quarto.Numero));
    }

    [Fact]
    public async Task ListarReservas_OrdenaPorDataDeEntrada()
    {
        await using var contexto = banco.CriarContexto();
        var hospede = NovoHospede();
        var quarto = NovoQuarto();
        contexto.AddRange(hospede, quarto, NovaReserva(hospede, quarto, 3), NovaReserva(hospede, quarto));
        await contexto.SaveChangesAsync();

        var resultado = await new ReservaRepository(contexto).ListarAsync();

        Assert.Equal([entrada, entrada.AddDays(3)], resultado.Select(reserva => reserva.DataEntrada));
    }

    private static Hospede NovoHospede(string nome = "Hóspede Teste", string cpf = "12345678901") =>
        new(nome, cpf, "teste@example.com", "11900000000");

    private static Quarto NovoQuarto(int numero = 101) =>
        new(numero, TipoQuarto.Solteiro, 1, 150m);

    private Reserva NovaReserva(Hospede hospede, Quarto quarto, int diasAteEntrada = 0) =>
        new(hospede, quarto, entrada.AddDays(diasAteEntrada), entrada.AddDays(diasAteEntrada + 2), 1);
}
