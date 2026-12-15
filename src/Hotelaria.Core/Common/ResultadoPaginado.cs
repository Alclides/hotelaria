namespace Hotelaria.Core.Common;

public sealed record ResultadoPaginado<T>(
    IReadOnlyList<T> Itens, int PaginaAtual, int TamanhoPagina, int TotalRegistros)
{
    public int TotalPaginas => (int)Math.Ceiling((double)TotalRegistros / TamanhoPagina);
    public bool TemPaginaAnterior => PaginaAtual > 1;
    public bool TemProximaPagina => PaginaAtual < TotalPaginas;
}
