using Hotelaria.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hotelaria.Core.Interfaces
{
    public interface IQuartoService
    {
        Task<QuartoResponse> CriarAsync(CriarQuartoRequest request);
        Task<QuartoResponse> ObterPorIdAsync(Guid id);
        Task<IReadOnlyList<QuartoResponse>> ListarAsync();
        Task<QuartoResponse> AtualizarAsync(Guid id, AtualizarQuartoRequest request);
        Task<QuartoResponse> AtivarAsync(Guid id);
        Task<QuartoResponse> DesativarAsync(Guid id);
        Task RemoverAsync(Guid id);
    }
}
