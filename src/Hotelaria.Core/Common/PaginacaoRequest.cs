using System.ComponentModel.DataAnnotations;

namespace Hotelaria.Core.Common;

public sealed class PaginacaoRequest
{
    [Range(1, 1_000_000)]
    public int Pagina { get; init; } = 1;

    [Range(1, 100)]
    public int TamanhoPagina { get; init; } = 20;
}
