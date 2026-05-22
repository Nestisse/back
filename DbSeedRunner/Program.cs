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

            await db.Artists.AddRangeAsync(coreData.Artists);
            await db.SaveChangesAsync();

            await db.Albums.AddRangeAsync(coreData.Albums);
            await db.SaveChangesAsync();

            await db.Musics.AddRangeAsync(coreData.Musics);
            await db.SaveChangesAsync();

            var fingerprintCount = await SeedFingerprintsAsync(db);

            await db.Database.ExecuteSqlRawAsync("""
                SELECT setval(pg_get_serial_sequence('"Artists"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Artists"), 1));
                SELECT setval(pg_get_serial_sequence('"Albums"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Albums"), 1));
                SELECT setval(pg_get_serial_sequence('"Musics"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Musics"), 1));
                """);

            Console.WriteLine(
                "App data seed completed: {0} artists, {1} albums, {2} musics, {3} fingerprints. Time taken: {4} seconds.",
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
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        await ExecuteNonQueryAsync(
            connection,
            sqlTimeoutSeconds,
            """
            DROP TABLE IF EXISTS fingerprints_stage;
            CREATE TEMP TABLE fingerprints_stage (
                "MusicId" integer NOT NULL,
                "Token" bigint NOT NULL,
                "AnchorTime" integer NOT NULL
            );
            """
        );

        Console.WriteLine("Fingerprint COPY to staging table started...");
        var scannedRows = 0;
        using (var importer = connection.BeginBinaryImport(
            """COPY fingerprints_stage ("MusicId", "Token", "AnchorTime") FROM STDIN (FORMAT BINARY)"""))
        {
            foreach (var fingerprint in CsvSeedDataProvider.StreamFingerprints())
            {
                importer.StartRow();
                importer.Write(fingerprint.MusicId, NpgsqlDbType.Integer);
                importer.Write(fingerprint.Token, NpgsqlDbType.Bigint);
                importer.Write(fingerprint.AnchorTime, NpgsqlDbType.Integer);

                scannedRows++;
                if (scannedRows % FingerprintLogEvery == 0)
                {
                    Console.WriteLine("Fingerprint stream progress: {0} rows scanned...", scannedRows);
                }
            }

            importer.Complete();
        }

        Console.WriteLine("Fingerprint bulk insert started ({0} staged rows)...", scannedRows);
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            await ExecuteNonQueryAsync(
                connection,
                sqlTimeoutSeconds,
                """
                DROP INDEX IF EXISTS "IX_Fingerprints_Token";
                DROP INDEX IF EXISTS "IX_Fingerprints_MusicId";
                SET LOCAL session_replication_role = replica;
                SET LOCAL synchronous_commit = off;
                """,
                transaction
            );

            await ExecuteNonQueryAsync(
                connection,
                sqlTimeoutSeconds,
                """
                INSERT INTO "Fingerprints" ("MusicId", "Token", "AnchorTime")
                SELECT "MusicId", "Token", "AnchorTime"
                FROM fingerprints_stage
                ON CONFLICT ("MusicId", "Token", "AnchorTime") DO NOTHING;
                """,
                transaction
            );

            await ExecuteNonQueryAsync(
                connection,
                sqlTimeoutSeconds,
                """
                SET LOCAL maintenance_work_mem = '512MB';
                CREATE INDEX "IX_Fingerprints_Token" ON "Fingerprints" ("Token");
                CREATE INDEX "IX_Fingerprints_MusicId" ON "Fingerprints" ("MusicId");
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

        Console.WriteLine("Fingerprint bulk insert completed.");

        var total = await ExecuteScalarAsync(
            connection,
            sqlTimeoutSeconds,
            """SELECT COUNT(*) FROM "Fingerprints";"""
        );
        await ExecuteNonQueryAsync(
            connection,
            sqlTimeoutSeconds,
            """DROP TABLE IF EXISTS fingerprints_stage;"""
        );
        return total is int intCount ? intCount : Convert.ToInt32(total);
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
