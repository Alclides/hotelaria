using Hotelaria.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Hotelaria.Tests;

internal sealed class BancoDeTeste : IDisposable
{
    private readonly string arquivo = Path.GetTempFileName();

    public string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = arquivo,
        Pooling = false,
        ForeignKeys = true
    }.ToString();

    public HotelariaDbContext CriarContexto() => new(
        new DbContextOptionsBuilder<HotelariaDbContext>().UseSqlite(ConnectionString).Options);

    public async Task MigrarAsync()
    {
        await using var contexto = CriarContexto();
        await contexto.Database.MigrateAsync();
    }

    public void Dispose()
    {
        File.Delete(arquivo);
        File.Delete(arquivo + "-wal");
        File.Delete(arquivo + "-shm");
        File.Delete(arquivo + "-journal");
    }
}
