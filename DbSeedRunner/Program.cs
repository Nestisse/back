using Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using StubEntities;

internal static class Program
{
    private const int FingerprintLogEvery = 100_000;
    private const int DefaultFingerprintSqlTimeoutSeconds = 0;

    public static async Task<int> Main()
    {
        try
        {
            if (!ShouldSeed())
            {
                Console.WriteLine("App data seeding skipped: Seed__AppDataFromCsv is false.");
                return 0;
            }

            var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Console.Error.WriteLine("ConnectionStrings__DefaultConnection is required.");
                return 1;
            }

            var options = new DbContextOptionsBuilder<AppDB>()
                .UseNpgsql(connectionString)
                .Options;

            await using var db = new AppDB(options);

            var hasData = await db.Artists.AnyAsync()
                || await db.Albums.AnyAsync()
                || await db.Musics.AnyAsync()
                || await db.Fingerprints.AnyAsync();

            if (hasData)
            {
                Console.WriteLine("App data seeding skipped: database already contains music data.");
                return 0;
            }

            var t0 = DateTime.UtcNow;
            Console.WriteLine("App data seeding started at {0}.", t0);

            var coreData = CsvSeedDataProvider.LoadCoreData();

            await using (var tx = await db.Database.BeginTransactionAsync())
            {
                await db.Artists.AddRangeAsync(coreData.Artists);
                await db.Albums.AddRangeAsync(coreData.Albums);
                await db.Musics.AddRangeAsync(coreData.Musics);
                await db.SaveChangesAsync();
                await tx.CommitAsync();
            }

            var fingerprintCount = await SeedFingerprintsAsync(db);

            await db.Database.ExecuteSqlRawAsync("""
                SELECT setval(pg_get_serial_sequence('"Artists"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Artists"), 1));
                SELECT setval(pg_get_serial_sequence('"Albums"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Albums"), 1));
                SELECT setval(pg_get_serial_sequence('"Musics"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Musics"), 1));
                """);

            Console.WriteLine(
                "App data seed completed: {0} artists, {1} albums, {2} musics, {3} fingerprints. Time taken: {4:F1} seconds.",
                coreData.Artists.Count,
                coreData.Albums.Count,
                coreData.Musics.Count,
                fingerprintCount,
                DateTime.UtcNow.Subtract(t0).TotalSeconds
            );

            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("App data seed failed: {0}", ex);
            return 1;
        }
    }

    private static bool ShouldSeed()
    {
        var raw = Environment.GetEnvironmentVariable("Seed__AppDataFromCsv");
        if (string.IsNullOrWhiteSpace(raw))
        {
            return true;
        }

        return bool.TryParse(raw, out var parsed) && parsed;
    }

    private static async Task<int> SeedFingerprintsAsync(AppDB db)
    {
        var sqlTimeoutSeconds = GetFingerprintSqlTimeoutSeconds();
        var useParallelCsv = ShouldUseParallelCsvParsing();
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        Console.WriteLine(
            "Fingerprint seed: CSV parsing {0}.",
            useParallelCsv ? "parallel" : "sequential");

        var scannedRows = 0;
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            await ExecuteNonQueryAsync(
                connection,
                sqlTimeoutSeconds,
                """
                DROP INDEX IF EXISTS "IX_Fingerprints_Token";
                ALTER TABLE "Fingerprints" DROP CONSTRAINT IF EXISTS "PK_Fingerprints";
                ALTER TABLE "Fingerprints" DROP CONSTRAINT IF EXISTS "FK_Fingerprints_Musics_MusicId";
                SET LOCAL session_replication_role = replica;
                SET LOCAL synchronous_commit = off;
                SET LOCAL maintenance_work_mem = '512MB';
                """,
                transaction
            );

            Console.WriteLine("Fingerprint COPY into Fingerprints started...");
            using (var importer = connection.BeginBinaryImport(
                """
                COPY "Fingerprints" ("MusicId", "Token", "AnchorTime")
                FROM STDIN (FORMAT BINARY)
                """))
            {
                void WriteRow(FingerprintCsvRow row)
                {
                    importer.StartRow();
                    importer.Write(row.MusicId, NpgsqlDbType.Integer);
                    importer.Write(row.Token, NpgsqlDbType.Bigint);
                    importer.Write(row.AnchorTime, NpgsqlDbType.Integer);

                    var count = Interlocked.Increment(ref scannedRows);
                    if (count % FingerprintLogEvery == 0)
                    {
                        Console.WriteLine("Fingerprint COPY progress: {0} rows...", count);
                    }
                }

                if (useParallelCsv)
                {
                    await FingerprintCsvParser.StreamRowsParallelAsync(WriteRow);
                }
                else
                {
                    foreach (var row in FingerprintCsvParser.StreamRows())
                    {
                        WriteRow(row);
                    }
                }

                importer.Complete();
            }

            Console.WriteLine("Fingerprint COPY completed ({0} rows). Rebuilding constraints...", scannedRows);

            await ExecuteNonQueryAsync(
                connection,
                sqlTimeoutSeconds,
                """
                ALTER TABLE "Fingerprints"
                    ADD CONSTRAINT "PK_Fingerprints" PRIMARY KEY ("MusicId", "Token", "AnchorTime");
                ALTER TABLE "Fingerprints"
                    ADD CONSTRAINT "FK_Fingerprints_Musics_MusicId"
                    FOREIGN KEY ("MusicId") REFERENCES "Musics" ("Id") ON DELETE CASCADE NOT VALID;
                ALTER TABLE "Fingerprints" VALIDATE CONSTRAINT "FK_Fingerprints_Musics_MusicId";
                CREATE INDEX "IX_Fingerprints_Token" ON "Fingerprints" ("Token") INCLUDE ("MusicId", "AnchorTime");
                SET LOCAL session_replication_role = DEFAULT;
                SET LOCAL synchronous_commit = DEFAULT;
                """,
                transaction
            );

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        Console.WriteLine("Fingerprint seed completed. Rebuilding match index...");
        await db.Database.ExecuteSqlRawAsync(
            """
            DROP INDEX IF EXISTS "IX_FingerprintMatchIndex_Token";
            SELECT zzazzam_rebuild_fingerprint_match_index();
            CREATE INDEX "IX_FingerprintMatchIndex_Token"
                ON "FingerprintMatchIndex" ("Token")
                INCLUDE ("MusicId", "AnchorTime");
            """);
        Console.WriteLine("Fingerprint match index rebuilt.");

        var total = await ExecuteScalarAsync(
            connection,
            sqlTimeoutSeconds,
            """SELECT COUNT(*) FROM "Fingerprints";"""
        );
        return total is int intCount ? intCount : Convert.ToInt32(total);
    }

    private static bool ShouldUseParallelCsvParsing()
    {
        var raw = Environment.GetEnvironmentVariable("Seed__ParallelFingerprintCsv");
        if (string.IsNullOrWhiteSpace(raw))
        {
            return true;
        }

        return bool.TryParse(raw, out var parsed) && parsed;
    }

    private static async Task ExecuteNonQueryAsync(
        NpgsqlConnection connection,
        int commandTimeout,
        string sql,
        NpgsqlTransaction? transaction = null
    )
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.CommandTimeout = commandTimeout;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<object?> ExecuteScalarAsync(
        NpgsqlConnection connection,
        int commandTimeout,
        string sql,
        NpgsqlTransaction? transaction = null
    )
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.CommandTimeout = commandTimeout;
        return await command.ExecuteScalarAsync();
    }

    private static int GetFingerprintSqlTimeoutSeconds()
    {
        var raw = Environment.GetEnvironmentVariable("Seed__FingerprintSqlTimeoutSeconds");
        if (string.IsNullOrWhiteSpace(raw))
        {
            return DefaultFingerprintSqlTimeoutSeconds;
        }

        return int.TryParse(raw, out var parsed) && parsed >= 0
            ? parsed
            : DefaultFingerprintSqlTimeoutSeconds;
    }
}
