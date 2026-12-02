using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Hotelaria.Api.Middlewares
{
    public class RegistroDeRequisicoes(RequestDelegate proximo, ILogger<RegistroDeRequisicoes> logger)
    {
        public async Task InvokeAsync(HttpContext contexto)
        {
            var inicio = Stopwatch.GetTimestamp();
            var status = StatusCodes.Status500InternalServerError;
            Exception? erroPropagado = null;
            var cancelada = false;

            try
            {
                await proximo(contexto);
                status = contexto.Response.StatusCode;
            }
            catch (Exception erro)
            {
                erroPropagado = erro;
                cancelada = erro is OperationCanceledException or IOException
                    && contexto.RequestAborted.IsCancellationRequested;
                if (cancelada)
                    status = StatusCodes.Status499ClientClosedRequest;

                throw;
            }
            finally
            {
                // Uma resposta já iniciada mantém seu status mesmo se falhar durante o envio.
                if (contexto.Response.HasStarted)
                    status = contexto.Response.StatusCode;

                var falha = contexto.Features.Get<IExceptionHandlerFeature>();
                var endpoint = falha?.Endpoint ?? contexto.GetEndpoint();
                var rota = (endpoint as RouteEndpoint)?.RoutePattern.RawText ?? endpoint?.DisplayName ?? "(sem rota)";
                var acao = endpoint?.Metadata.GetMetadata<ControllerActionDescriptor>();
                var nomeDaAcao = acao is null ? "-" : $"{acao.ControllerName}.{acao.ActionName}";
                var valoresDaRota = falha?.RouteValues ?? contexto.Request.RouteValues;
                var recursoId = Guid.TryParse(valoresDaRota["id"] as string, out var id) ? id.ToString() : "-";
                var tipoDaFalha = (falha?.Error ?? erroPropagado)?.GetType().Name;
                var traceId = Activity.Current?.Id ?? contexto.TraceIdentifier;

                var nivel = status switch
                {
                    >= 500 => LogLevel.Error,
                    _ when erroPropagado is not null && !cancelada => LogLevel.Error,
                    >= 400 => LogLevel.Warning,
                    _ when tipoDaFalha is not null => LogLevel.Warning,
                    _ => LogLevel.Information
                };

                logger.Log(nivel,
                    "HTTP {Metodo} {Rota} retornou {StatusCode} em {DuracaoMs:F1} ms | ação {Acao} | recurso {RecursoId} | requisição {TraceId} | falha {TipoDaFalha}",
                    contexto.Request.Method, rota, status, Stopwatch.GetElapsedTime(inicio).TotalMilliseconds,
                    nomeDaAcao, recursoId, traceId, tipoDaFalha ?? "-");
            }
        }
    }
}
