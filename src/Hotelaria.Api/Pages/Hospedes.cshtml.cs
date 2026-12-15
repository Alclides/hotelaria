using Hotelaria.Api.DTOs;
using Hotelaria.Core.Common;
using Hotelaria.Core.DTOs;
using Hotelaria.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Hotelaria.Api.Pages;

public class HospedesModel(IHospedeService hospedes, ILogger<HospedesModel> logger) : PageModel
{
    private const string FalhaLista = "Não foi possível consultar a lista de hóspedes.";

    public ResultadoPaginado<HospedeResponse> Hospedes { get; private set; } = new([], 1, 20, 0);
    public string? ErroListaHospedes { get; private set; }
    public string Busca { get; private set; } = string.Empty;

    public async Task OnGetAsync([FromQuery] string? busca)
    {
        Busca = busca?.Trim() ?? string.Empty;
        try
        {
            Hospedes = await hospedes.ListarPaginadoAsync(new(), Busca);
        }
        catch (Exception erro)
        {
            logger.LogError(erro, "{Mensagem}", FalhaLista);
            ErroListaHospedes = FalhaLista;
        }
    }

    public Task<IActionResult> OnGetListarHospedesAsync([FromQuery] PaginacaoRequest paginacao, [FromQuery] string? busca) =>
        ExecutarAsync(async () =>
        {
            var resultado = await hospedes.ListarPaginadoAsync(paginacao, busca);
            // A exclusão do último item pode remover a página atual.
            var ultima = Math.Max(1, resultado.TotalPaginas);
            if (resultado.PaginaAtual > ultima)
                resultado = await hospedes.ListarPaginadoAsync(new()
                {
                    Pagina = ultima,
                    TamanhoPagina = resultado.TamanhoPagina
                }, busca);

            return Partial("_GridHospedes", resultado);
        }, FalhaLista);

    public Task<IActionResult> OnGetObterHospedeAsync(Guid id) => ExecutarAsync(
        async () => new JsonResult(await hospedes.ObterPorIdAsync(id)),
        "Não foi possível consultar o cadastro do hóspede.");

    public Task<IActionResult> OnPostCriarHospedeAsync([FromBody] CriarHospedeRequest? pedido) => ExecutarAsync(async () =>
    {
        if (pedido is null)
            return ResponderErro(StatusCodes.Status400BadRequest, "Envie um corpo de requisição válido em JSON.");

        await hospedes.CriarAsync(pedido);
        return new NoContentResult();
    }, "Não foi possível cadastrar o hóspede.");

    public Task<IActionResult> OnPostAtualizarHospedeAsync(Guid id, [FromBody] AtualizarHospedeRequest? pedido) => ExecutarAsync(async () =>
    {
        if (pedido is null)
            return ResponderErro(StatusCodes.Status400BadRequest, "Envie um corpo de requisição válido em JSON.");

        await hospedes.AtualizarAsync(id, pedido);
        return new NoContentResult();
    }, "Não foi possível atualizar o cadastro do hóspede.");

    public Task<IActionResult> OnPostExcluirHospedeAsync(Guid id) => ExecutarAsync(async () =>
    {
        await hospedes.RemoverAsync(id);
        return new NoContentResult();
    }, "Não foi possível excluir o cadastro do hóspede.");

    private async Task<IActionResult> ExecutarAsync(Func<Task<IActionResult>> operacao, string mensagemFalha)
    {
        if (!ModelState.IsValid)
            return ResponderErro(StatusCodes.Status400BadRequest, "Confira os campos obrigatórios ou inválidos.");

        try
        {
            return await operacao();
        }
        catch (NaoEncontradoException erro)
        {
            return ResponderErro(StatusCodes.Status404NotFound, erro.Message);
        }
        catch (DomainException erro)
        {
            return ResponderErro(StatusCodes.Status400BadRequest, erro.Message);
        }
        catch (Exception erro)
        {
            logger.LogError(erro, "{Mensagem}", mensagemFalha);
            return ResponderErro(StatusCodes.Status500InternalServerError, mensagemFalha);
        }
    }

    private static JsonResult ResponderErro(int codigo, string mensagem) =>
        new(new ErroResponse(codigo, mensagem)) { StatusCode = codigo };
}
