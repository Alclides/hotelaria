namespace Hotelaria.Infrastructure.Repositories;

internal static class BuscaSqlite
{
    public const string Escape = @"\";

    public static string PadraoContem(string termo) =>
        "%" + termo.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_") + "%";
}
