using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Model;
using Hotelaria.Core.Common;
using Hotelaria.Core.Enums;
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

        public async Task<ResultadoPaginado<Quarto>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null)
        {
            var consulta = db.Quartos.AsNoTracking();
            var termo = busca?.Trim();
            if (!string.IsNullOrEmpty(termo))
            {
                var temNumero = int.TryParse(termo, out var numero);
                var termoTipo = termo.Replace("í", "i", StringComparison.OrdinalIgnoreCase);
                var tipos = Enum.GetValues<TipoQuarto>()
                    .Where(tipo => tipo.ToString().Contains(termoTipo, StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                consulta = consulta.Where(q => (temNumero && q.Numero == numero) || tipos.Contains(q.Tipo));
            }

            var total = await consulta.CountAsync();
            var itens = await consulta
                .OrderBy(q => q.Numero)
                .Skip((paginacao.Pagina - 1) * paginacao.TamanhoPagina)
                .Take(paginacao.TamanhoPagina)
                .ToListAsync();

            return new(itens, paginacao.Pagina, paginacao.TamanhoPagina, total);
        }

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
