using Hotelaria.Api.DTOs;
using Hotelaria.Core.Common;
using Hotelaria.Core.DTOs;
using Hotelaria.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Hotelaria.Api.Controllers
{
    [ApiController]
    [Route("api/quartos")]
    public class QuartosController(
        IQuartoService service,
        ILogger<QuartosController> logger) : ControllerBase
    {
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ResultadoPaginado<QuartoResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<ResultadoPaginado<QuartoResponse>>> Listar(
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
                logger.LogError(erro, "Falha ao consultar a lista de quartos cadastrados.");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível consultar a lista de quartos."));
            }
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(QuartoResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<QuartoResponse>> ObterPorId(Guid id)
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
                logger.LogError(erro, "Falha ao consultar os dados do quarto {QuartoId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível consultar os dados do quarto."));
            }
        }

        [HttpPost]
        [ProducesResponseType(typeof(QuartoResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status415UnsupportedMediaType, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<QuartoResponse>> Criar(CriarQuartoRequest request)
        {
            try
            {
                var quarto = await service.CriarAsync(request);
                return CreatedAtAction(nameof(ObterPorId), new { id = quarto.Id }, quarto);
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
                logger.LogError(erro, "Falha ao cadastrar o quarto de número {NumeroQuarto}.",
                    request?.Numero);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível cadastrar o quarto."));
            }
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(QuartoResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status415UnsupportedMediaType, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<QuartoResponse>> Atualizar(Guid id, AtualizarQuartoRequest request)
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
                logger.LogError(erro, "Falha ao atualizar os dados do quarto {QuartoId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível atualizar os dados do quarto."));
            }
        }

        [HttpPatch("{id:guid}/ativar")]
        [ProducesResponseType(typeof(QuartoResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<QuartoResponse>> Ativar(Guid id)
        {
            try
            {
                return Ok(await service.AtivarAsync(id));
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
                logger.LogError(erro, "Falha ao alterar o quarto {QuartoId} para ativo.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível ativar o quarto."));
            }
        }

        [HttpPatch("{id:guid}/desativar")]
        [ProducesResponseType(typeof(QuartoResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<QuartoResponse>> Desativar(Guid id)
        {
            try
            {
                return Ok(await service.DesativarAsync(id));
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
                logger.LogError(erro, "Falha ao alterar o quarto {QuartoId} para inativo.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível desativar o quarto."));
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
                logger.LogError(erro, "Falha ao excluir o cadastro do quarto {QuartoId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível excluir o quarto."));
            }
        }
    }
}
