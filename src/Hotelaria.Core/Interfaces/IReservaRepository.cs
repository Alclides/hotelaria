using Hotelaria.Core.Model;
using System;
using System.Collections.Generic;
using System.Text;
using Hotelaria.Core.Common;

namespace Hotelaria.Core.Interfaces
{
    public interface IReservaRepository
    {
        Task<Reserva?> ObterPorIdAsync(Guid id);
        Task<IReadOnlyList<Reserva>> ListarAsync();
        Task<ResultadoPaginado<Reserva>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null);
        Task<IReadOnlyList<Reserva>> ListarPorQuartoAsync(Guid quartoId);
        Task<IReadOnlyList<Reserva>> ListarPorHospedeAsync(Guid hospedeId);

        Task AdicionarAsync(Reserva reserva);
        Task AtualizarAsync(Reserva reserva);
        Task RemoverAsync(Reserva reserva);
    }
}
