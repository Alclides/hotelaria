using Hotelaria.Core.Common;
using Hotelaria.Core.DTOs;

namespace Hotelaria.Core.Interfaces
{
    public interface IHospedeService
    {
        Task<HospedeResponse> CriarAsync(CriarHospedeRequest request);
        Task<HospedeResponse> ObterPorIdAsync(Guid id);
        Task<IReadOnlyList<HospedeResponse>> ListarAsync();
        Task<ResultadoPaginado<HospedeResponse>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null);
        Task<HospedeResponse> AtualizarAsync(Guid id, AtualizarHospedeRequest request);
        Task RemoverAsync(Guid id);
    }
}
