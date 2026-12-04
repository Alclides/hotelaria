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
        Task<bool> ExisteCpfAsync(string cpf);


        Task AdicionarAsync(Hospede hospede);
        Task AtualizarAsync(Hospede hospede);
        Task RemoverAsync(Hospede hospede);
    }
}
