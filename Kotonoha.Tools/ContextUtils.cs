using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using Kotonoha.Data;

namespace Kotonoha.Tools;

static class ContextUtils
{
    public static DbContextOptions<T> SqliteFileOptions<T>(string path) where T : DbContext
    {
        var connectionStringBuilder = new SqliteConnectionStringBuilder()
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWriteCreate,
        };

        var optionsBuilder = new DbContextOptionsBuilder<T>()
            .UseSqlite(connectionStringBuilder.ConnectionString);

        return optionsBuilder.Options;
    }
}