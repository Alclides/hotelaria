using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Model;

namespace Hotelaria.Tests.Services;

internal sealed class ReservasVinculadasStub : IReservaRepository
{
    public Reserva? Reserva { get; set; }

    public Task<IReadOnlyList<Reserva>> ListarPorHospedeAsync(Guid id, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Reserva>>(Reserva is { } reserva && reserva.HospedeId == id ? [reserva] : []);

    public Task<IReadOnlyList<Reserva>> ListarPorQuartoAsync(Guid id, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Reserva>>(Reserva is { } reserva && reserva.QuartoId == id ? [reserva] : []);

    public Task<Reserva?> ObterPorIdAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    public Task<IReadOnlyList<Reserva>> ListarAsync(CancellationToken ct) => throw new NotSupportedException();
    public Task AdicionarAsync(Reserva reserva, CancellationToken ct) => throw new NotSupportedException();
    public Task AtualizarAsync(Reserva reserva, CancellationToken ct) => throw new NotSupportedException();
    public Task RemoverAsync(Reserva reserva, CancellationToken ct) => throw new NotSupportedException();
}
