using Hotelaria.Api.DTOs;
using Hotelaria.Core.Common;
using Hotelaria.Core.DTOs;
using Hotelaria.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Hotelaria.Api.Controllers
{
    [ApiController]
    [Route("api/hospedes")]
    public class HospedesController(
        IHospedeService service,
        ILogger<HospedesController> logger) : ControllerBase
    {
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ResultadoPaginado<HospedeResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<ResultadoPaginado<HospedeResponse>>> Listar(
            [FromQuery] PaginacaoRequest paginacao, [FromQuery] string? busca = null)
        {
            try
            {
                return Ok(await service.ListarPaginadoAsync(paginacao, busca));
            }
            catch (NaoEncontradoException erro)
            {
                return NotFound(new ErroResponse(StatusCodes.Status404NotFound, erro.Message));
            }
            catch (DomainException erro)
            {
                return BadRequest(new ErroResponse(StatusCodes.Status400BadRequest, erro.Message));
            }
            catch (Exception erro)
            {
                logger.LogError(erro, "Falha ao consultar a lista de hóspedes cadastrados.");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível consultar a lista de hóspedes."));
            }
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(HospedeResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<HospedeResponse>> ObterPorId(Guid id)
        {
            try
            {
                return Ok(await service.ObterPorIdAsync(id));
            }
            catch (NaoEncontradoException erro)
            {
                return NotFound(new ErroResponse(StatusCodes.Status404NotFound, erro.Message));
            }
            catch (DomainException erro)
            {
                return BadRequest(new ErroResponse(StatusCodes.Status400BadRequest, erro.Message));
            }
            catch (Exception erro)
            {
                logger.LogError(erro, "Falha ao consultar o cadastro do hóspede {HospedeId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível consultar o cadastro do hóspede."));
            }
        }

        [HttpPost]
        [ProducesResponseType(typeof(HospedeResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status415UnsupportedMediaType, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<HospedeResponse>> Criar(CriarHospedeRequest request)
        {
            try
            {
                var hospede = await service.CriarAsync(request);
                return CreatedAtAction(nameof(ObterPorId), new { id = hospede.Id }, hospede);
            }
            catch (NaoEncontradoException erro)
            {
                return NotFound(new ErroResponse(StatusCodes.Status404NotFound, erro.Message));
            }
            catch (DomainException erro)
            {
                return BadRequest(new ErroResponse(StatusCodes.Status400BadRequest, erro.Message));
            }
            catch (Exception erro)
            {
                logger.LogError(erro, "Falha ao criar um novo cadastro de hóspede.");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível cadastrar o hóspede."));
            }
        }

        [HttpPatch("{id:guid}")]
        [ProducesResponseType(typeof(HospedeResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status415UnsupportedMediaType, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<HospedeResponse>> Atualizar(Guid id, AtualizarHospedeRequest request)
        {
            try
            {
                return Ok(await service.AtualizarAsync(id, request));
            }
            catch (NaoEncontradoException erro)
            {
                return NotFound(new ErroResponse(StatusCodes.Status404NotFound, erro.Message));
            }
            catch (DomainException erro)
            {
                return BadRequest(new ErroResponse(StatusCodes.Status400BadRequest, erro.Message));
            }
            catch (Exception erro)
            {
                logger.LogError(erro, "Falha ao atualizar os dados cadastrais do hóspede {HospedeId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível atualizar o cadastro do hóspede."));
            }
        }

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<IActionResult> Remover(Guid id)
        {
            try
            {
                await service.RemoverAsync(id);
                return NoContent();
            }
            catch (NaoEncontradoException erro)
            {
                return NotFound(new ErroResponse(StatusCodes.Status404NotFound, erro.Message));
            }
            catch (DomainException erro)
            {
                return BadRequest(new ErroResponse(StatusCodes.Status400BadRequest, erro.Message));
            }
            catch (Exception erro)
            {
                logger.LogError(erro, "Falha ao excluir o cadastro do hóspede {HospedeId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível excluir o cadastro do hóspede."));
            }
        }
    }
}
