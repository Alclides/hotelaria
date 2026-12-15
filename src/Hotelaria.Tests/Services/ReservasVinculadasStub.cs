using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Model;
using Hotelaria.Core.Common;

namespace Hotelaria.Tests.Services;

internal sealed class ReservasVinculadasStub : IReservaRepository
{
    public Reserva? Reserva { get; set; }

    public Task<IReadOnlyList<Reserva>> ListarPorHospedeAsync(Guid id) =>
        Task.FromResult<IReadOnlyList<Reserva>>(Reserva is { } reserva && reserva.HospedeId == id ? [reserva] : []);

    public Task<IReadOnlyList<Reserva>> ListarPorQuartoAsync(Guid id) =>
        Task.FromResult<IReadOnlyList<Reserva>>(Reserva is { } reserva && reserva.QuartoId == id ? [reserva] : []);

    public Task<Reserva?> ObterPorIdAsync(Guid id) => throw new NotSupportedException();
    public Task<ResultadoPaginado<Reserva>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<Reserva>> ListarAsync() => throw new NotSupportedException();
    public Task AdicionarAsync(Reserva reserva) => throw new NotSupportedException();
    public Task AtualizarAsync(Reserva reserva) => throw new NotSupportedException();
    public Task RemoverAsync(Reserva reserva) => throw new NotSupportedException();
}
