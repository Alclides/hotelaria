using Hotelaria.Core.Common;
using Hotelaria.Core.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hotelaria.Core.Interfaces
{
    public interface IHospedeRepository
    {
        Task<Hospede?> ObterPorIdAsync(Guid id);
        Task<IReadOnlyList<Hospede>> ListarAsync();
        Task<ResultadoPaginado<Hospede>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null);
        Task<bool> ExisteCpfAsync(string cpf);


        Task AdicionarAsync(Hospede hospede);
        Task AtualizarAsync(Hospede hospede);
        Task RemoverAsync(Hospede hospede);
    }
}
