using Hotelaria.Core.DTOs;
using Hotelaria.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Hotelaria.Api.Controllers
{
    [ApiController]
    [Route("api/reservas")]
    public class ReservasController(IReservaService service) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<ReservaResponse>>> Listar(CancellationToken ct) =>
            Ok(await service.ListarAsync(ct));

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ReservaResponse>> ObterPorId(Guid id, CancellationToken ct) =>
            Ok(await service.ObterPorIdAsync(id, ct));

        [HttpPost]
        public async Task<ActionResult<ReservaResponse>> Criar(CriarReservaRequest request, CancellationToken ct)
        {
            var reserva = await service.CriarAsync(request, ct);
            return CreatedAtAction(nameof(ObterPorId), new { id = reserva.Id }, reserva);
        }

        [HttpPatch("{id:guid}/check-in")]
        public async Task<ActionResult<ReservaResponse>> FazerCheckIn(Guid id, CancellationToken ct) =>
            Ok(await service.FazerCheckInAsync(id, ct));

        [HttpPatch("{id:guid}/check-out")]
        public async Task<ActionResult<ReservaResponse>> FazerCheckOut(Guid id, CancellationToken ct) =>
            Ok(await service.FazerCheckOutAsync(id, ct));

        [HttpPatch("{id:guid}/cancelar")]
        public async Task<ActionResult<ReservaResponse>> Cancelar(Guid id, CancellationToken ct) =>
            Ok(await service.CancelarAsync(id, ct));

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Remover(Guid id, CancellationToken ct)
        {
            await service.RemoverAsync(id, ct);
            return NoContent();
        }
    }
}
