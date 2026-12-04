using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Model;
using Hotelaria.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hotelaria.Infrastructure.Repositories
{
    public class QuartoRepository(HotelariaDbContext db) : IQuartoRepository
    {
        public Task<Quarto?> ObterPorIdAsync(Guid id) =>
            db.Quartos.FirstOrDefaultAsync(q => q.Id == id);

        public async Task<IReadOnlyList<Quarto>> ListarAsync() =>
            await db.Quartos.AsNoTracking().OrderBy(q => q.Numero).ToListAsync();

        public Task<bool> ExisteNumeroAsync(int numero) =>
            db.Quartos.AnyAsync(q => q.Numero == numero);

        public async Task AdicionarAsync(Quarto quarto)
        {
            db.Quartos.Add(quarto);
            await db.SaveChangesAsync();
        }

        public async Task AtualizarAsync(Quarto quarto)
        {
            db.Quartos.Update(quarto);
            await db.SaveChangesAsync();
        }

        public async Task RemoverAsync(Quarto quarto)
        {
            db.Quartos.Remove(quarto);
            await db.SaveChangesAsync();
        }
    }
}
