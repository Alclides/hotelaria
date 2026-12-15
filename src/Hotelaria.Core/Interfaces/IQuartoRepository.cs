using Hotelaria.Core.Model;
using System;
using System.Collections.Generic;
using System.Text;
using Hotelaria.Core.Common;

namespace Hotelaria.Core.Interfaces
{
    public interface IQuartoRepository
    {
        Task<Quarto?> ObterPorIdAsync(Guid id);
        Task<IReadOnlyList<Quarto>> ListarAsync();
        Task<ResultadoPaginado<Quarto>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null);
        Task<bool> ExisteNumeroAsync(int numero);

        Task AdicionarAsync(Quarto quarto);
        Task AtualizarAsync(Quarto quarto);
        Task RemoverAsync(Quarto quarto);
    }
}
