namespace Entities.Triggers;

/// <summary>
/// Keeps <c>FingerprintMatchIndex</c> in sync with <c>Fingerprints</c> and <c>BlacklistedTokens</c>.
/// </summary>
public static class FingerprintMatchIndexTriggerSql
{
    public static readonly string[] PostgreSqlUp =
    [
        """
            CREATE OR REPLACE FUNCTION zzazzam_sync_fingerprint_to_match_index()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $zzazzam$
            BEGIN
                IF NOT EXISTS (
                    SELECT 1 FROM "BlacklistedTokens" b WHERE b."Token" = NEW."Token") THEN
                    INSERT INTO "FingerprintMatchIndex" ("MusicId", "Token", "AnchorTime")
                    VALUES (NEW."MusicId", NEW."Token", NEW."AnchorTime")
                    ON CONFLICT DO NOTHING;
                END IF;
                RETURN NEW;
            END;
            $zzazzam$
            """,
        """
            CREATE OR REPLACE FUNCTION zzazzam_purge_blacklisted_token_from_match_index()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $zzazzam$
            BEGIN
                DELETE FROM "FingerprintMatchIndex" WHERE "Token" = NEW."Token";
                RETURN NEW;
            END;
            $zzazzam$
            """,
        """
            CREATE OR REPLACE FUNCTION zzazzam_rebuild_fingerprint_match_index()
            RETURNS void
            LANGUAGE plpgsql
            AS $zzazzam$
            BEGIN
                PERFORM set_config('maintenance_work_mem', '512MB', true);
                PERFORM set_config('work_mem', '64MB', true);
                PERFORM set_config('synchronous_commit', 'off', true);

                TRUNCATE "FingerprintMatchIndex";

                INSERT INTO "FingerprintMatchIndex" ("MusicId", "Token", "AnchorTime")
                SELECT f."MusicId", f."Token", f."AnchorTime"
                FROM "Fingerprints" f
                WHERE NOT EXISTS (
                    SELECT 1 FROM "BlacklistedTokens" b WHERE b."Token" = f."Token");
            END;
            $zzazzam$
            """,
        """
            SELECT zzazzam_rebuild_fingerprint_match_index()
            """,
        """
            ALTER TABLE "FingerprintMatchIndex"
                ADD CONSTRAINT "FK_FingerprintMatchIndex_Musics_MusicId"
                FOREIGN KEY ("MusicId") REFERENCES "Musics" ("Id") ON DELETE CASCADE
            """,
        """
            CREATE TRIGGER trg_fingerprints_sync_match_index
            AFTER INSERT ON "Fingerprints"
            FOR EACH ROW
            EXECUTE FUNCTION zzazzam_sync_fingerprint_to_match_index()
            """,
        """
            CREATE TRIGGER trg_blacklisted_tokens_purge_match_index
            AFTER INSERT ON "BlacklistedTokens"
            FOR EACH ROW
            EXECUTE FUNCTION zzazzam_purge_blacklisted_token_from_match_index()
            """,
    ];

    /// <summary>Separate EF migration: large index build (not CONCURRENTLY — Npgsql pipeline + EF bundle).</summary>
    public const string CreateTokenIndexSql = """
        CREATE INDEX IF NOT EXISTS "IX_FingerprintMatchIndex_Token"
            ON "FingerprintMatchIndex" ("Token")
            INCLUDE ("MusicId", "AnchorTime")
        """;

    public const string DropTokenIndexSql = """
        DROP INDEX IF EXISTS "IX_FingerprintMatchIndex_Token"
        """;

    public static readonly string[] PostgreSqlDown =
    [
        """DROP TRIGGER IF EXISTS trg_blacklisted_tokens_purge_match_index ON "BlacklistedTokens";""",
        """DROP TRIGGER IF EXISTS trg_fingerprints_sync_match_index ON "Fingerprints";""",
        """DROP FUNCTION IF EXISTS zzazzam_rebuild_fingerprint_match_index();""",
        """DROP FUNCTION IF EXISTS zzazzam_purge_blacklisted_token_from_match_index();""",
        """DROP FUNCTION IF EXISTS zzazzam_sync_fingerprint_to_match_index();""",
    ];
}
