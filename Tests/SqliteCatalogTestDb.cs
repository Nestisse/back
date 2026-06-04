using Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Entities.Triggers;

namespace Tests;

/// <summary>
/// SQLite in-memory catalog DB: no citext extension, orphan-artist triggers mirroring production.
/// </summary>
internal static class SqliteCatalogTestDb
{
    public static (SqliteConnection Connection, AppDB Db) Create()
    {
        var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDB>()
            .UseSqlite(connection)
            .Options;

        var db = new SqliteCatalogAppDb(options);
        db.Database.EnsureCreated();
        foreach (var ddl in CatalogOrphanArtistTriggerSql.SqliteTriggers)
        {
            db.Database.ExecuteSqlRaw(ddl);
        }

        return (connection, db);
    }

    private sealed class SqliteCatalogAppDb(DbContextOptions<AppDB> options) : AppDB(options)
    {
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ArtistEntity>()
                .Property(a => a.Name)
                .HasColumnType("TEXT");

            builder.Entity<AlbumEntity>()
                .Property(a => a.Title)
                .HasColumnType("TEXT");

            builder.Entity<MusicEntity>()
                .Property(m => m.Title)
                .HasColumnType("TEXT");
        }
    }
}
