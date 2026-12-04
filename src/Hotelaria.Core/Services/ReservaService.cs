using Hotelaria.Core.DTOs;
using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Common;
using Hotelaria.Core.Enums;
using Hotelaria.Core.Model;
using Microsoft.Extensions.Logging;

namespace Hotelaria.Core.Services
{
    public class ReservaService(
        IReservaRepository reservas,
        IHospedeRepository hospedes,
        IQuartoRepository quartos,
        ILogger<ReservaService> logger) : IReservaService
    {
        public async Task<ReservaResponse> CriarAsync(CriarReservaRequest request, CancellationToken ct = default)
        {
            // 1. Busca hóspede e quarto pelas portas de saída
            var hospede = await hospedes.ObterPorIdAsync(request.HospedeId, ct)
                ?? throw new NaoEncontradoException("Hóspede", request.HospedeId);

            var quarto = await quartos.ObterPorIdAsync(request.QuartoId, ct)
                ?? throw new NaoEncontradoException("Quarto", request.QuartoId);

            // 2. Regra que depende do banco: o quarto não pode estar ocupado no período
            logger.LogInformation("Verificando disponibilidade do quarto {QuartoId} de {DataEntrada:yyyy-MM-dd} a {DataSaida:yyyy-MM-dd}.",
                quarto.Id, request.DataEntrada, request.DataSaida);

            var reservasDoQuarto = await reservas.ListarPorQuartoAsync(quarto.Id, ct);
            if (reservasDoQuarto.Any(r => r.ConflitaCom(request.DataEntrada, request.DataSaida)))
            {
                logger.LogWarning("Reserva recusada por conflito de datas no quarto {QuartoId}.", quarto.Id);
                throw new DomainException("O quarto já está reservado neste período.");
            }

            // 3. O domínio valida o resto (datas, capacidade, quarto ativo) e calcula o valor
            var reserva = new Reserva(hospede, quarto, request.DataEntrada, request.DataSaida, request.QuantidadeHospedes);

            await reservas.AdicionarAsync(reserva, ct);
            logger.LogInformation("Reserva {ReservaId} confirmada para o quarto {QuartoId}.", reserva.Id, quarto.Id);
            return ReservaResponse.De(reserva);
        }

        public async Task<ReservaResponse> ObterPorIdAsync(Guid id, CancellationToken ct = default)
        {
            var reserva = await ObterOuFalharAsync(id, ct);
            return ReservaResponse.De(reserva);
        }

        public async Task<IReadOnlyList<ReservaResponse>> ListarAsync(CancellationToken ct = default)
        {
            var lista = await reservas.ListarAsync(ct);
            return lista.Select(ReservaResponse.De).ToList();
        }

        public async Task<ReservaResponse> FazerCheckInAsync(Guid id, CancellationToken ct = default)
        {
            logger.LogInformation("Iniciando check-in da reserva {ReservaId}.", id);

            var reserva = await ObterOuFalharAsync(id, ct);
            reserva.FazerCheckIn();

            await reservas.AtualizarAsync(reserva, ct);
            logger.LogInformation("Check-in da reserva {ReservaId} realizado.", id);
            return ReservaResponse.De(reserva);
        }

        public async Task<ReservaResponse> FazerCheckOutAsync(Guid id, CancellationToken ct = default)
        {
            logger.LogInformation("Iniciando check-out da reserva {ReservaId}.", id);

            var reserva = await ObterOuFalharAsync(id, ct);
            reserva.FazerCheckOut();

            await reservas.AtualizarAsync(reserva, ct);
            logger.LogInformation("Check-out da reserva {ReservaId} realizado.", id);
            return ReservaResponse.De(reserva);
        }

        public async Task<ReservaResponse> CancelarAsync(Guid id, CancellationToken ct = default)
        {
            logger.LogInformation("Iniciando cancelamento da reserva {ReservaId}.", id);

            var reserva = await ObterOuFalharAsync(id, ct);
            reserva.Cancelar();

            await reservas.AtualizarAsync(reserva, ct);
            logger.LogInformation("Reserva {ReservaId} cancelada.", id);
            return ReservaResponse.De(reserva);
        }

        public async Task RemoverAsync(Guid id, CancellationToken ct = default)
        {
            var reserva = await ObterOuFalharAsync(id, ct);

            if (reserva.Status == StatusDaReserva.EmAndamento)
            {
                logger.LogWarning("Exclusão da reserva {ReservaId} bloqueada porque a estadia está em andamento.", id);
                throw new DomainException("Não é possível excluir uma reserva com hóspede no quarto. Faça o check-out.");
            }

            await reservas.RemoverAsync(reserva, ct);
            logger.LogInformation("Reserva {ReservaId} removida.", id);
        }

        private async Task<Reserva> ObterOuFalharAsync(Guid id, CancellationToken ct) =>
            await reservas.ObterPorIdAsync(id, ct)
            ?? throw new NaoEncontradoException("Reserva", id);
    }
}
