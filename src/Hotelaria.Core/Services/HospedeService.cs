using Hotelaria.Core.DTOs;
using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Common;
using Hotelaria.Core.Model;
using Microsoft.Extensions.Logging;

namespace Hotelaria.Core.Services
{
    public class HospedeService(
        IHospedeRepository hospedes,
        IReservaRepository reservas,
        ILogger<HospedeService> logger) : IHospedeService
    {
        public async Task<HospedeResponse> CriarAsync(CriarHospedeRequest request)
        {
            try
            {
                var hospede = new Hospede(request.Nome, request.Cpf, request.Email, request.Telefone);

                if (await hospedes.ExisteCpfAsync(hospede.Cpf))
                {
                    logger.LogWarning("Cadastro de hóspede recusado por CPF duplicado.");
                    throw new DomainException("Já existe um hóspede cadastrado com este CPF.");
                }

                await hospedes.AdicionarAsync(hospede);
                logger.LogInformation("Hóspede {HospedeId} cadastrado.", hospede.Id);
                return HospedeResponse.De(hospede);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao cadastrar o hóspede. Motivo: {Motivo}",
                    erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao cadastrar o hóspede. Motivo: {Motivo}",
                    erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao criar o cadastro do hóspede.");
                throw;
            }
        }

        public async Task<HospedeResponse> ObterPorIdAsync(Guid id)
        {
            try
            {
                var hospede = await ObterOuFalharAsync(id);
                return HospedeResponse.De(hospede);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao consultar o hóspede {HospedeId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao consultar o hóspede {HospedeId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao consultar o hóspede {HospedeId}.", id);
                throw;
            }
        }

        public async Task<ResultadoPaginado<HospedeResponse>> ListarPaginadoAsync(PaginacaoRequest paginacao, string? busca = null)
        {
            var pagina = await hospedes.ListarPaginadoAsync(paginacao, busca);
            return new(pagina.Itens.Select(HospedeResponse.De).ToList(),
                pagina.PaginaAtual, pagina.TamanhoPagina, pagina.TotalRegistros);
        }

        public async Task<IReadOnlyList<HospedeResponse>> ListarAsync()
        {
            try
            {
                var lista = await hospedes.ListarAsync();
                return lista.Select(HospedeResponse.De).ToList();
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao listar os hóspedes. Motivo: {Motivo}",
                    erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao listar os hóspedes. Motivo: {Motivo}",
                    erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao listar os hóspedes.");
                throw;
            }
        }

        public async Task<HospedeResponse> AtualizarAsync(Guid id, AtualizarHospedeRequest request)
        {
            try
            {
                var hospede = await ObterOuFalharAsync(id);

                hospede.Atualizar(
                    request.Nome ?? hospede.Nome,
                    request.Email ?? hospede.Email,
                    request.Telefone ?? hospede.Telefone);

                await hospedes.AtualizarAsync(hospede);
                return HospedeResponse.De(hospede);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao atualizar o hóspede {HospedeId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao atualizar o hóspede {HospedeId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao atualizar o hóspede {HospedeId}.", id);
                throw;
            }
        }

        public async Task RemoverAsync(Guid id)
        {
            try
            {
                var hospede = await ObterOuFalharAsync(id);

                var reservasDoHospede = await reservas.ListarPorHospedeAsync(id);
                if (reservasDoHospede.Count > 0)
                {
                    logger.LogWarning("Exclusão do hóspede {HospedeId} bloqueada por reservas vinculadas.", id);
                    throw new DomainException("Não é possível excluir um hóspede que possui reservas.");
                }

                await hospedes.RemoverAsync(hospede);
                logger.LogInformation("Hóspede {HospedeId} removido.", id);
            }
            catch (DomainException erro)
            {
                logger.LogInformation("Regra de negócio impediu a operação ao excluir o hóspede {HospedeId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (NaoEncontradoException erro)
            {
                logger.LogInformation("Registro não encontrado ao excluir o hóspede {HospedeId}. Motivo: {Motivo}",
                    id, erro.Message);
                throw;
            }
            catch (Exception erro)
            {
                logger.LogDebug(erro, "Falha no serviço ao excluir o hóspede {HospedeId}.", id);
                throw;
            }
        }

        private async Task<Hospede> ObterOuFalharAsync(Guid id) =>
            await hospedes.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Não encontramos nenhum registro de hóspede com o ID '{id}'.");
    }
}
