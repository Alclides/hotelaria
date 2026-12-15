using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Model;
using Hotelaria.Core.Common;
using Hotelaria.Core.Enums;
using Hotelaria.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hotelaria.Infrastructure.Repositories
{
    public class ReservaRepository(HotelariaDbContext db) : IReservaRepository
    {
        public Task<Reserva?> ObterPorIdAsync(Guid id) =>
            db.Reservas.FirstOrDefaultAsync(r => r.Id == id);

        public async Task<IReadOnlyList<Reserva>> ListarAsync() =>
            await db.Reservas.AsNoTracking().OrderBy(r => r.DataEntrada).ToListAsync();

        public async Task<ResultadoPaginado<Reserva>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null)
        {
            var consulta = db.Reservas.AsNoTracking();
            var termo = busca?.Trim();
            if (!string.IsNullOrEmpty(termo))
            {
                var temNumero = int.TryParse(termo, out var numero);
                var padraoNome = BuscaSqlite.PadraoContem(termo);
                var termoSituacao = termo.Replace(" ", string.Empty);
                var situacoes = Enum.GetValues<StatusDaReserva>()
                    .Where(situacao => situacao.ToString().Contains(termoSituacao, StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                consulta = consulta.Where(r => situacoes.Contains(r.Status) ||
                    db.Hospedes.Any(h => h.Id == r.HospedeId &&
                        EF.Functions.Like(h.Nome, padraoNome, BuscaSqlite.Escape)) ||
                    (temNumero && db.Quartos.Any(q => q.Id == r.QuartoId && q.Numero == numero)));
            }

            var total = await consulta.CountAsync();
            var itens = await consulta
                .OrderBy(r => r.DataEntrada)
                .ThenBy(r => r.Id)
                .Skip((paginacao.Pagina - 1) * paginacao.TamanhoPagina)
                .Take(paginacao.TamanhoPagina)
                .ToListAsync();

            return new(itens, paginacao.Pagina, paginacao.TamanhoPagina, total);
        }

        public async Task<IReadOnlyList<Reserva>> ListarPorQuartoAsync(Guid quartoId) =>
            await db.Reservas.AsNoTracking().Where(r => r.QuartoId == quartoId).ToListAsync();

        public async Task<IReadOnlyList<Reserva>> ListarPorHospedeAsync(Guid hospedeId) =>
            await db.Reservas.AsNoTracking().Where(r => r.HospedeId == hospedeId).ToListAsync();

        public async Task AdicionarAsync(Reserva reserva)
        {
            db.Reservas.Add(reserva);
            await db.SaveChangesAsync();
        }

        public async Task AtualizarAsync(Reserva reserva)
        {
            db.Reservas.Update(reserva);
            await db.SaveChangesAsync();
        }

        public async Task RemoverAsync(Reserva reserva)
        {
            db.Reservas.Remove(reserva);
            await db.SaveChangesAsync();
        }
    }
}
