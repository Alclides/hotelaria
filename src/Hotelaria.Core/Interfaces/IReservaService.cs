using Hotelaria.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Text;
using Hotelaria.Core.Common;

namespace Hotelaria.Core.Interfaces
{
    public interface IReservaService
    {
        Task<ReservaResponse> CriarAsync(CriarReservaRequest request);
        Task<ReservaResponse> ObterPorIdAsync(Guid id);
        Task<IReadOnlyList<ReservaResponse>> ListarAsync();
        Task<ResultadoPaginado<ReservaResponse>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null);
        Task<ReservaResponse> FazerCheckInAsync(Guid id);
        Task<ReservaResponse> FazerCheckOutAsync(Guid id);
        Task<ReservaResponse> CancelarAsync(Guid id);
        Task RemoverAsync(Guid id);
    }
}
