using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Model;
using Hotelaria.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hotelaria.Infrastructure.Repositories
{
    public class HospedeRepository(HotelariaDbContext db) : IHospedeRepository
    {
        public Task<Hospede?> ObterPorIdAsync(Guid id) =>
            db.Hospedes.FirstOrDefaultAsync(h => h.Id == id);

        public async Task<IReadOnlyList<Hospede>> ListarAsync() =>
            await db.Hospedes.AsNoTracking().OrderBy(h => h.Nome).ToListAsync();

        public Task<bool> ExisteCpfAsync(string cpf) =>
            db.Hospedes.AnyAsync(h => h.Cpf == cpf);

        public async Task AdicionarAsync(Hospede hospede)
        {
            db.Hospedes.Add(hospede);
            await db.SaveChangesAsync();
        }

        public async Task AtualizarAsync(Hospede hospede)
        {
            db.Hospedes.Update(hospede);
            await db.SaveChangesAsync();
        }

        public async Task RemoverAsync(Hospede hospede)
        {
            db.Hospedes.Remove(hospede);
            await db.SaveChangesAsync();
        }
    }
}
