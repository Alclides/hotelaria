using Hotelaria.Api.DTOs;
using Hotelaria.Core.Common;
using Hotelaria.Core.DTOs;
using Hotelaria.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Hotelaria.Api.Controllers
{
    [ApiController]
    [Route("api/reservas")]
    public class ReservasController(
        IReservaService service,
        ILogger<ReservasController> logger) : ControllerBase
    {
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ResultadoPaginado<ReservaResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<ResultadoPaginado<ReservaResponse>>> Listar(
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
                logger.LogError(erro, "Falha ao consultar a lista de reservas registradas.");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível consultar a lista de reservas."));
            }
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ReservaResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<ReservaResponse>> ObterPorId(Guid id)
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
                logger.LogError(erro, "Falha ao consultar os dados da reserva {ReservaId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível consultar os dados da reserva."));
            }
        }

        [HttpPost]
        [ProducesResponseType(typeof(ReservaResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status415UnsupportedMediaType, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<ReservaResponse>> Criar(CriarReservaRequest request)
        {
            try
            {
                var reserva = await service.CriarAsync(request);
                return CreatedAtAction(nameof(ObterPorId), new { id = reserva.Id }, reserva);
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
                logger.LogError(erro, "Falha ao criar a reserva do quarto {QuartoId} com entrada em {DataEntrada:yyyy-MM-dd} e saída em {DataSaida:yyyy-MM-dd}.",
                    request?.QuartoId, request?.DataEntrada, request?.DataSaida);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível criar a reserva."));
            }
        }

        [HttpPatch("{id:guid}/check-in")]
        [ProducesResponseType(typeof(ReservaResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<ReservaResponse>> FazerCheckIn(Guid id)
        {
            try
            {
                return Ok(await service.FazerCheckInAsync(id));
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
                logger.LogError(erro, "Falha ao registrar o check-in da reserva {ReservaId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível registrar o check-in da reserva."));
            }
        }

        [HttpPatch("{id:guid}/check-out")]
        [ProducesResponseType(typeof(ReservaResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<ReservaResponse>> FazerCheckOut(Guid id)
        {
            try
            {
                return Ok(await service.FazerCheckOutAsync(id));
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
                logger.LogError(erro, "Falha ao registrar o check-out da reserva {ReservaId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível registrar o check-out da reserva."));
            }
        }

        [HttpPatch("{id:guid}/cancelar")]
        [ProducesResponseType(typeof(ReservaResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound, "application/json")]
        [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status500InternalServerError, "application/json")]
        public async Task<ActionResult<ReservaResponse>> Cancelar(Guid id)
        {
            try
            {
                return Ok(await service.CancelarAsync(id));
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
                logger.LogError(erro, "Falha ao alterar a reserva {ReservaId} para cancelada.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível cancelar a reserva."));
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
                logger.LogError(erro, "Falha ao excluir o registro da reserva {ReservaId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ErroResponse(StatusCodes.Status500InternalServerError, "Não foi possível excluir a reserva."));
            }
        }
    }
}
