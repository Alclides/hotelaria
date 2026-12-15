using Hotelaria.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Text;
using Hotelaria.Core.Common;

namespace Hotelaria.Core.Interfaces
{
    public interface IQuartoService
    {
        Task<QuartoResponse> CriarAsync(CriarQuartoRequest request);
        Task<QuartoResponse> ObterPorIdAsync(Guid id);
        Task<IReadOnlyList<QuartoResponse>> ListarAsync();
        Task<ResultadoPaginado<QuartoResponse>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null);
        Task<QuartoResponse> AtualizarAsync(Guid id, AtualizarQuartoRequest request);
        Task<QuartoResponse> AtivarAsync(Guid id);
        Task<QuartoResponse> DesativarAsync(Guid id);
        Task RemoverAsync(Guid id);
    }
}
