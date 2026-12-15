using Hotelaria.Core.Common;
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

        public async Task<ResultadoPaginado<Hospede>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null)
        {
            var consulta = db.Hospedes.AsNoTracking();
            var termo = busca?.Trim();
            if (!string.IsNullOrEmpty(termo))
            {
                var padrao = BuscaSqlite.PadraoContem(termo);
                var cpf = termo.All(c => char.IsAsciiDigit(c) || c is '.' or '-')
                    ? string.Concat(termo.Where(char.IsAsciiDigit))
                    : string.Empty;

                consulta = consulta.Where(h => EF.Functions.Like(h.Nome, padrao, BuscaSqlite.Escape) ||
                    EF.Functions.Like(h.Email, padrao, BuscaSqlite.Escape) ||
                    (cpf.Length > 0 && h.Cpf.Contains(cpf)));
            }

            var total = await consulta.CountAsync();
            var itens = await consulta
                .OrderBy(h => h.Nome)
                .ThenBy(h => h.Id)
                .Skip((paginacao.Pagina - 1) * paginacao.TamanhoPagina)
                .Take(paginacao.TamanhoPagina)
                .ToListAsync();

            return new(itens, paginacao.Pagina, paginacao.TamanhoPagina, total);
        }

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
