using Hotelaria.Api.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Hotelaria.Api;

internal sealed class RespostasDeErroDoMvc : IClientErrorFactory
{
    public IActionResult GetClientError(ActionContext actionContext, IClientErrorActionResult clientError)
    {
        var codigo = clientError.StatusCode.GetValueOrDefault(StatusCodes.Status400BadRequest);
        var mensagem = codigo == StatusCodes.Status415UnsupportedMediaType
            ? "Envie o corpo da requisição no formato application/json."
            : "A requisição não pôde ser processada.";

        return new ObjectResult(new ErroResponse(codigo, mensagem)) { StatusCode = codigo };
    }
}
