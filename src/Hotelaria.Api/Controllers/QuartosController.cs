using Hotelaria.Core.DTOs;
using Hotelaria.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Hotelaria.Api.Controllers
{
    [ApiController]
    [Route("api/quartos")]
    public class QuartosController(IQuartoService service) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<QuartoResponse>>> Listar(CancellationToken ct) =>
            Ok(await service.ListarAsync(ct));

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<QuartoResponse>> ObterPorId(Guid id, CancellationToken ct) =>
            Ok(await service.ObterPorIdAsync(id, ct));

        [HttpPost]
        public async Task<ActionResult<QuartoResponse>> Criar(CriarQuartoRequest request, CancellationToken ct)
        {
            var quarto = await service.CriarAsync(request, ct);
            return CreatedAtAction(nameof(ObterPorId), new { id = quarto.Id }, quarto);
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<QuartoResponse>> Atualizar(Guid id, AtualizarQuartoRequest request, CancellationToken ct) =>
            Ok(await service.AtualizarAsync(id, request, ct));

        [HttpPatch("{id:guid}/ativar")]
        public async Task<ActionResult<QuartoResponse>> Ativar(Guid id, CancellationToken ct) =>
            Ok(await service.AtivarAsync(id, ct));

        [HttpPatch("{id:guid}/desativar")]
        public async Task<ActionResult<QuartoResponse>> Desativar(Guid id, CancellationToken ct) =>
            Ok(await service.DesativarAsync(id, ct));

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Remover(Guid id, CancellationToken ct)
        {
            await service.RemoverAsync(id, ct);
            return NoContent();
        }
    }
}
