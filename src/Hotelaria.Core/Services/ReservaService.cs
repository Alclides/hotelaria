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
        public async Task<ReservaResponse> CriarAsync(CriarReservaRequest request)
        {
            try
            {
                var hospede = await hospedes.ObterPorIdAsync(request.HospedeId)
                    ?? throw new NaoEncontradoException($"Não encontramos nenhum registro de hóspede com o ID '{request.HospedeId}'.");

                var quarto = await quartos.ObterPorIdAsync(request.QuartoId)
                    ?? throw new NaoEncontradoException($"Não encontramos nenhum registro de quarto com o ID '{request.QuartoId}'.");

                logger.LogInformation("Verificando disponibilidade do quarto {QuartoId} de {DataEntrada:yyyy-MM-dd} a {DataSaida:yyyy-MM-dd}.",
                    quarto.Id, request.DataEntrada, request.DataSaida);

                var reservasDoQuarto = await reservas.ListarPorQuartoAsync(quarto.Id);
                if (reservasDoQuarto.Any(r => r.ConflitaCom(request.DataEntrada, request.DataSaida)))
                {
                    logger.LogWarning("Reserva recusada por conflito de datas no quarto {QuartoId}.", quarto.Id);
                    throw new DomainException("O quarto já está reservado neste período.");
                }

                var reserva = new Reserva(hospede, quarto, request.DataEntrada, request.DataSaida, request.QuantidadeHospedes);

                await reservas.AdicionarAsync(reserva);
                logger.LogInformation("Reserva {ReservaId} confirmada para o quarto {QuartoId}.", reserva.Id, quarto.Id);
                return ReservaResponse.De(reserva);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao criar a reserva para o quarto {QuartoId}. Motivo: {Motivo}",
                    request?.QuartoId, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao criar a reserva para o quarto {QuartoId}. Motivo: {Motivo}",
                    request?.QuartoId, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao criar a reserva para o quarto {QuartoId}.", request?.QuartoId);
                throw;
            }
        }

        public async Task<ReservaResponse> ObterPorIdAsync(Guid id)
        {
            try
            {
                var reserva = await ObterOuFalharAsync(id);
                return ReservaResponse.De(reserva);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao consultar a reserva {ReservaId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao consultar a reserva {ReservaId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao consultar a reserva {ReservaId}.", id);
                throw;
            }
        }

        public async Task<ResultadoPaginado<ReservaResponse>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null)
        {
            var pagina = await reservas.ListarPaginadoAsync(paginacao, busca);
            return new(pagina.Itens.Select(ReservaResponse.De).ToList(),
                pagina.PaginaAtual, pagina.TamanhoPagina, pagina.TotalRegistros);
        }

        public async Task<IReadOnlyList<ReservaResponse>> ListarAsync()
        {
            try
            {
                var lista = await reservas.ListarAsync();
                return lista.Select(ReservaResponse.De).ToList();
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao listar as reservas. Motivo: {Motivo}",
                    erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao listar as reservas. Motivo: {Motivo}",
                    erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao listar as reservas.");
                throw;
            }
        }

        public async Task<ReservaResponse> FazerCheckInAsync(Guid id)
        {
            try
            {
                logger.LogInformation("Iniciando check-in da reserva {ReservaId}.", id);

                var reserva = await ObterOuFalharAsync(id);
                reserva.FazerCheckIn();

                await reservas.AtualizarAsync(reserva);
                logger.LogInformation("Check-in da reserva {ReservaId} realizado.", id);
                return ReservaResponse.De(reserva);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao registrar o check-in da reserva {ReservaId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao registrar o check-in da reserva {ReservaId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao registrar o check-in da reserva {ReservaId}.", id);
                throw;
            }
        }

        public async Task<ReservaResponse> FazerCheckOutAsync(Guid id)
        {
            try
            {
                logger.LogInformation("Iniciando check-out da reserva {ReservaId}.", id);

                var reserva = await ObterOuFalharAsync(id);
                reserva.FazerCheckOut();

                await reservas.AtualizarAsync(reserva);
                logger.LogInformation("Check-out da reserva {ReservaId} realizado.", id);
                return ReservaResponse.De(reserva);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao registrar o check-out da reserva {ReservaId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao registrar o check-out da reserva {ReservaId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao registrar o check-out da reserva {ReservaId}.", id);
                throw;
            }
        }

        public async Task<ReservaResponse> CancelarAsync(Guid id)
        {
            try
            {
                logger.LogInformation("Iniciando cancelamento da reserva {ReservaId}.", id);

                var reserva = await ObterOuFalharAsync(id);
                reserva.Cancelar();

                await reservas.AtualizarAsync(reserva);
                logger.LogInformation("Reserva {ReservaId} cancelada.", id);
                return ReservaResponse.De(reserva);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao cancelar a reserva {ReservaId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao cancelar a reserva {ReservaId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao cancelar a reserva {ReservaId}.", id);
                throw;
            }
        }

        public async Task RemoverAsync(Guid id)
        {
            try
            {
                var reserva = await ObterOuFalharAsync(id);

                if (reserva.Status == StatusDaReserva.EmAndamento)
                {
                    logger.LogWarning("Exclusão da reserva {ReservaId} bloqueada porque a estadia está em andamento.", id);
                    throw new DomainException("Não é possível excluir uma reserva com hóspede no quarto. Faça o check-out.");
                }

                await reservas.RemoverAsync(reserva);
                logger.LogInformation("Reserva {ReservaId} removida.", id);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao excluir a reserva {ReservaId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao excluir a reserva {ReservaId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao excluir a reserva {ReservaId}.", id);
                throw;
            }
        }

        private async Task<Reserva> ObterOuFalharAsync(Guid id) =>
            await reservas.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Não encontramos nenhum registro de reserva com o ID '{id}'.");
    }
}
