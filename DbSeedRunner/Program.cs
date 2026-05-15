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
                "App data seed completed: {0} artists, {1} albums, {2} musics, {3} fingerprints.",
                coreData.Artists.Count,
                coreData.Albums.Count,
                coreData.Musics.Count,
                fingerprintCount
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

        await using (var createStage = new NpgsqlCommand(
            """
            DROP TABLE IF EXISTS fingerprints_stage;
            CREATE TEMP TABLE fingerprints_stage (
                "MusicId" integer NOT NULL,
                "Token" bigint NOT NULL,
                "AnchorTime" integer NOT NULL
            );
            """,
            connection))
        {
            createStage.CommandTimeout = sqlTimeoutSeconds;
            await createStage.ExecuteNonQueryAsync();
        }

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

        Console.WriteLine("Fingerprint merge phase started (DISTINCT + ON CONFLICT)...");
        await using (var insertDistinct = new NpgsqlCommand(
            """
            INSERT INTO "Fingerprints" ("Token", "AnchorTime", "MusicId")
            SELECT DISTINCT ON ("Token", "AnchorTime")
                "Token",
                "AnchorTime",
                "MusicId"
            FROM fingerprints_stage
            ORDER BY "Token", "AnchorTime", "MusicId"
            ON CONFLICT ("Token", "AnchorTime") DO NOTHING;
            """,
            connection))
        {
            insertDistinct.CommandTimeout = sqlTimeoutSeconds;
            await insertDistinct.ExecuteNonQueryAsync();
        }
        Console.WriteLine("Fingerprint merge phase completed.");

        await using var countInserted = new NpgsqlCommand("""SELECT COUNT(*) FROM "Fingerprints";""", connection);
        countInserted.CommandTimeout = sqlTimeoutSeconds;
        var total = await countInserted.ExecuteScalarAsync();
        await using var dropStage = new NpgsqlCommand("""DROP TABLE IF EXISTS fingerprints_stage;""", connection);
        dropStage.CommandTimeout = sqlTimeoutSeconds;
        await dropStage.ExecuteNonQueryAsync();
        return total is int intCount ? intCount : Convert.ToInt32(total);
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
