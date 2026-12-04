using Hotelaria.Core.DTOs;
using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Common;
using Hotelaria.Core.Model;
using Microsoft.Extensions.Logging;

namespace Hotelaria.Core.Services
{
    public class QuartoService(
        IQuartoRepository quartos,
        IReservaRepository reservas,
        ILogger<QuartoService> logger) : IQuartoService
    {
        public async Task<QuartoResponse> CriarAsync(CriarQuartoRequest request, CancellationToken ct = default)
        {
            var quarto = new Quarto(request.Numero, request.Tipo, request.Capacidade, request.ValorDiaria);

            if (await quartos.ExisteNumeroAsync(quarto.Numero, ct))
            {
                logger.LogWarning("Cadastro de quarto recusado porque o número {NumeroQuarto} já existe.", quarto.Numero);
                throw new DomainException($"Já existe um quarto com o número {quarto.Numero}.");
            }

            await quartos.AdicionarAsync(quarto, ct);
            logger.LogInformation("Quarto {QuartoId} cadastrado.", quarto.Id);
            return QuartoResponse.De(quarto);
        }

        public async Task<QuartoResponse> ObterPorIdAsync(Guid id, CancellationToken ct = default)
        {
            var quarto = await ObterOuFalharAsync(id, ct);
            return QuartoResponse.De(quarto);
        }

        public async Task<IReadOnlyList<QuartoResponse>> ListarAsync(CancellationToken ct = default)
        {
            var lista = await quartos.ListarAsync(ct);
            return lista.Select(QuartoResponse.De).ToList();
        }

        public async Task<QuartoResponse> AtualizarAsync(Guid id, AtualizarQuartoRequest request, CancellationToken ct = default)
        {
            var quarto = await ObterOuFalharAsync(id, ct);
            quarto.Atualizar(request.Tipo, request.Capacidade, request.ValorDiaria);

            await quartos.AtualizarAsync(quarto, ct);
            return QuartoResponse.De(quarto);
        }

        public async Task<QuartoResponse> AtivarAsync(Guid id, CancellationToken ct = default)
        {
            var quarto = await ObterOuFalharAsync(id, ct);
            var estavaAtivo = quarto.Ativo;
            quarto.Ativar();

            await quartos.AtualizarAsync(quarto, ct);
            if (!estavaAtivo)
                logger.LogInformation("Quarto {QuartoId} ativado.", id);

            return QuartoResponse.De(quarto);
        }

        public async Task<QuartoResponse> DesativarAsync(Guid id, CancellationToken ct = default)
        {
            var quarto = await ObterOuFalharAsync(id, ct);
            var estavaAtivo = quarto.Ativo;
            quarto.Desativar();

            await quartos.AtualizarAsync(quarto, ct);
            if (estavaAtivo)
                logger.LogInformation("Quarto {QuartoId} desativado.", id);

            return QuartoResponse.De(quarto);
        }

        public async Task RemoverAsync(Guid id, CancellationToken ct = default)
        {
            var quarto = await ObterOuFalharAsync(id, ct);

            var reservasDoQuarto = await reservas.ListarPorQuartoAsync(id, ct);
            if (reservasDoQuarto.Count > 0)
            {
                logger.LogWarning("Exclusão do quarto {QuartoId} bloqueada por reservas vinculadas.", id);
                throw new DomainException("Não é possível excluir um quarto que possui reservas. Desative-o.");
            }

            await quartos.RemoverAsync(quarto, ct);
            logger.LogInformation("Quarto {QuartoId} removido.", id);
        }

        private async Task<Quarto> ObterOuFalharAsync(Guid id, CancellationToken ct) =>
            await quartos.ObterPorIdAsync(id, ct)
            ?? throw new NaoEncontradoException("Quarto", id);
    }
}
