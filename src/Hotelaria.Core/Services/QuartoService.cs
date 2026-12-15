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
        public async Task<QuartoResponse> CriarAsync(CriarQuartoRequest request)
        {
            try
            {
                var quarto = new Quarto(request.Numero, request.Tipo, request.Capacidade, request.ValorDiaria);

                if (await quartos.ExisteNumeroAsync(quarto.Numero))
                {
                    logger.LogWarning("Cadastro de quarto recusado porque o número {NumeroQuarto} já existe.", quarto.Numero);
                    throw new DomainException($"Já existe um quarto com o número {quarto.Numero}.");
                }

                await quartos.AdicionarAsync(quarto);
                logger.LogInformation("Quarto {QuartoId} cadastrado.", quarto.Id);
                return QuartoResponse.De(quarto);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao cadastrar o quarto de número {NumeroQuarto}. Motivo: {Motivo}",
                    request?.Numero, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao cadastrar o quarto de número {NumeroQuarto}. Motivo: {Motivo}",
                    request?.Numero, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao cadastrar o quarto de número {NumeroQuarto}.", request?.Numero);
                throw;
            }
        }

        public async Task<QuartoResponse> ObterPorIdAsync(Guid id)
        {
            try
            {
                var quarto = await ObterOuFalharAsync(id);
                return QuartoResponse.De(quarto);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao consultar o quarto {QuartoId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao consultar o quarto {QuartoId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao consultar o quarto {QuartoId}.", id);
                throw;
            }
        }

        public async Task<ResultadoPaginado<QuartoResponse>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null)
        {
            var pagina = await quartos.ListarPaginadoAsync(paginacao, busca);
            return new(pagina.Itens.Select(QuartoResponse.De).ToList(),
                pagina.PaginaAtual, pagina.TamanhoPagina, pagina.TotalRegistros);
        }

        public async Task<IReadOnlyList<QuartoResponse>> ListarAsync()
        {
            try
            {
                var lista = await quartos.ListarAsync();
                return lista.Select(QuartoResponse.De).ToList();
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao listar os quartos. Motivo: {Motivo}",
                    erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao listar os quartos. Motivo: {Motivo}",
                    erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao listar os quartos.");
                throw;
            }
        }

        public async Task<QuartoResponse> AtualizarAsync(Guid id, AtualizarQuartoRequest request)
        {
            try
            {
                var quarto = await ObterOuFalharAsync(id);
                quarto.Atualizar(request.Tipo, request.Capacidade, request.ValorDiaria);

                await quartos.AtualizarAsync(quarto);
                return QuartoResponse.De(quarto);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao atualizar o quarto {QuartoId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao atualizar o quarto {QuartoId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao atualizar o quarto {QuartoId}.", id);
                throw;
            }
        }

        public async Task<QuartoResponse> AtivarAsync(Guid id)
        {
            try
            {
                var quarto = await ObterOuFalharAsync(id);
                var estavaAtivo = quarto.Ativo;
                quarto.Ativar();

                await quartos.AtualizarAsync(quarto);
                if (!estavaAtivo)
                    logger.LogInformation("Quarto {QuartoId} ativado.", id);

                return QuartoResponse.De(quarto);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao ativar o quarto {QuartoId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao ativar o quarto {QuartoId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao ativar o quarto {QuartoId}.", id);
                throw;
            }
        }

        public async Task<QuartoResponse> DesativarAsync(Guid id)
        {
            try
            {
                var quarto = await ObterOuFalharAsync(id);
                var estavaAtivo = quarto.Ativo;
                quarto.Desativar();

                await quartos.AtualizarAsync(quarto);
                if (estavaAtivo)
                    logger.LogInformation("Quarto {QuartoId} desativado.", id);

                return QuartoResponse.De(quarto);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao desativar o quarto {QuartoId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao desativar o quarto {QuartoId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao desativar o quarto {QuartoId}.", id);
                throw;
            }
        }

        public async Task RemoverAsync(Guid id)
        {
            try
            {
                var quarto = await ObterOuFalharAsync(id);

                var reservasDoQuarto = await reservas.ListarPorQuartoAsync(id);
                if (reservasDoQuarto.Count > 0)
                {
                    logger.LogWarning("Exclusão do quarto {QuartoId} bloqueada por reservas vinculadas.", id);
                    throw new DomainException("Não é possível excluir um quarto que possui reservas. Desative-o.");
                }

                await quartos.RemoverAsync(quarto);
                logger.LogInformation("Quarto {QuartoId} removido.", id);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao excluir o quarto {QuartoId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao excluir o quarto {QuartoId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao excluir o quarto {QuartoId}.", id);
                throw;
            }
        }

        private async Task<Quarto> ObterOuFalharAsync(Guid id) =>
            await quartos.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Não encontramos nenhum registro de quarto com o ID '{id}'.");
    }
}
