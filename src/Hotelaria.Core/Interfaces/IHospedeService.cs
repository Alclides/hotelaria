using Hotelaria.Core.DTOs;

namespace Hotelaria.Core.Interfaces
{
    public interface IHospedeService
    {
        Task<HospedeResponse> CriarAsync(CriarHospedeRequest request);
        Task<HospedeResponse> ObterPorIdAsync(Guid id);
        Task<IReadOnlyList<HospedeResponse>> ListarAsync();
        Task<HospedeResponse> AtualizarAsync(Guid id, AtualizarHospedeRequest request);
        Task RemoverAsync(Guid id);
    }
}
