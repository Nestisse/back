namespace Entities.Triggers;

/// <summary>
/// DB triggers that delete artists with no album ownership and no featuring credits.
/// One statement per migration <c>Sql()</c> call (EF/Npgsql does not reliably run multi-statement batches).
/// Trigger entrypoints use <c>RETURNS TRIGGER</c> (Postgres does not pass OLD/NEW to arbitrary void functions).
/// </summary>
public static class CatalogOrphanArtistTriggerSql
{
    public static readonly string[] PostgreSqlUp =
    [
        """
        CREATE OR REPLACE FUNCTION zzazzam_prune_artist_if_orphan(p_artist_id integer)
        RETURNS void
        LANGUAGE plpgsql
        AS $zzazzam$
        BEGIN
            DELETE FROM "Artists" a
            WHERE a."Id" = p_artist_id
              AND NOT EXISTS (
                  SELECT 1 FROM "Albums" al WHERE al."ArtistId" = a."Id")
              AND NOT EXISTS (
                  SELECT 1 FROM "MusicFeaturingArtists" mfa WHERE mfa."FeaturingArtistsId" = a."Id");
        END;
        $zzazzam$
        """,
        """
        CREATE OR REPLACE FUNCTION zzazzam_prune_all_orphan_artists()
        RETURNS void
        LANGUAGE plpgsql
        AS $zzazzam$
        BEGIN
            DELETE FROM "Artists" a
            WHERE NOT EXISTS (
                  SELECT 1 FROM "Albums" al WHERE al."ArtistId" = a."Id")
              AND NOT EXISTS (
                  SELECT 1 FROM "MusicFeaturingArtists" mfa WHERE mfa."FeaturingArtistsId" = a."Id");
        END;
        $zzazzam$
        """,
        """
        CREATE OR REPLACE FUNCTION zzazzam_trg_albums_after_delete_prune_artist()
        RETURNS TRIGGER
        LANGUAGE plpgsql
        AS $zzazzam$
        BEGIN
            PERFORM zzazzam_prune_artist_if_orphan(OLD."ArtistId");
            RETURN OLD;
        END;
        $zzazzam$
        """,
        """
        CREATE OR REPLACE FUNCTION zzazzam_trg_albums_after_update_prune_artist()
        RETURNS TRIGGER
        LANGUAGE plpgsql
        AS $zzazzam$
        BEGIN
            PERFORM zzazzam_prune_artist_if_orphan(OLD."ArtistId");
            RETURN NEW;
        END;
        $zzazzam$
        """,
        """
        CREATE OR REPLACE FUNCTION zzazzam_trg_musics_after_delete_prune_artists()
        RETURNS TRIGGER
        LANGUAGE plpgsql
        AS $zzazzam$
        BEGIN
            PERFORM zzazzam_prune_all_orphan_artists();
            RETURN OLD;
        END;
        $zzazzam$
        """,
        """
        CREATE OR REPLACE FUNCTION zzazzam_trg_mfa_after_delete_prune_artist()
        RETURNS TRIGGER
        LANGUAGE plpgsql
        AS $zzazzam$
        BEGIN
            PERFORM zzazzam_prune_artist_if_orphan(OLD."FeaturingArtistsId");
            RETURN OLD;
        END;
        $zzazzam$
        """,
        """
        CREATE TRIGGER trg_albums_prune_orphan_artists_after_delete
        AFTER DELETE ON "Albums"
        FOR EACH ROW
        EXECUTE FUNCTION zzazzam_trg_albums_after_delete_prune_artist()
        """,
        """
        CREATE TRIGGER trg_albums_prune_orphan_artists_after_update
        AFTER UPDATE OF "ArtistId" ON "Albums"
        FOR EACH ROW
        WHEN (OLD."ArtistId" IS DISTINCT FROM NEW."ArtistId")
        EXECUTE FUNCTION zzazzam_trg_albums_after_update_prune_artist()
        """,
        """
        CREATE TRIGGER trg_musics_prune_orphan_artists_after_delete
        AFTER DELETE ON "Musics"
        FOR EACH ROW
        EXECUTE FUNCTION zzazzam_trg_musics_after_delete_prune_artists()
        """,
        """
        CREATE TRIGGER trg_mfa_prune_orphan_artists_after_delete
        AFTER DELETE ON "MusicFeaturingArtists"
        FOR EACH ROW
        EXECUTE FUNCTION zzazzam_trg_mfa_after_delete_prune_artist()
        """,
        """
        SELECT zzazzam_prune_all_orphan_artists()
        """,
    ];

    public static readonly string[] PostgreSqlDown =
    [
        """
        DROP TRIGGER IF EXISTS trg_mfa_prune_orphan_artists_after_delete ON "MusicFeaturingArtists"
        """,
        """
        DROP TRIGGER IF EXISTS trg_musics_prune_orphan_artists_after_delete ON "Musics"
        """,
        """
        DROP TRIGGER IF EXISTS trg_albums_prune_orphan_artists_after_update ON "Albums"
        """,
        """
        DROP TRIGGER IF EXISTS trg_albums_prune_orphan_artists_after_delete ON "Albums"
        """,
        """
        DROP FUNCTION IF EXISTS zzazzam_trg_mfa_after_delete_prune_artist()
        """,
        """
        DROP FUNCTION IF EXISTS zzazzam_trg_musics_after_delete_prune_artists()
        """,
        """
        DROP FUNCTION IF EXISTS zzazzam_trg_albums_after_update_prune_artist()
        """,
        """
        DROP FUNCTION IF EXISTS zzazzam_trg_albums_after_delete_prune_artist()
        """,
        """
        DROP FUNCTION IF EXISTS zzazzam_prune_all_orphan_artists()
        """,
        """
        DROP FUNCTION IF EXISTS zzazzam_prune_artist_if_orphan(integer)
        """,
    ];

    /// <summary>SQLite triggers for in-memory tests (one statement per entry).</summary>
    public static readonly string[] SqliteTriggers =
    [
        """
        CREATE TRIGGER IF NOT EXISTS trg_albums_prune_orphan_artists_after_delete
        AFTER DELETE ON "Albums"
        FOR EACH ROW
        BEGIN
            DELETE FROM "Artists"
            WHERE "Id" = OLD."ArtistId"
              AND NOT EXISTS (SELECT 1 FROM "Albums" WHERE "ArtistId" = "Artists"."Id")
              AND NOT EXISTS (SELECT 1 FROM "MusicFeaturingArtists" WHERE "FeaturingArtistsId" = "Artists"."Id");
        END
        """,
        """
        CREATE TRIGGER IF NOT EXISTS trg_albums_prune_orphan_artists_after_update
        AFTER UPDATE OF "ArtistId" ON "Albums"
        FOR EACH ROW
        WHEN OLD."ArtistId" IS NOT NEW."ArtistId"
        BEGIN
            DELETE FROM "Artists"
            WHERE "Id" = OLD."ArtistId"
              AND NOT EXISTS (SELECT 1 FROM "Albums" WHERE "ArtistId" = "Artists"."Id")
              AND NOT EXISTS (SELECT 1 FROM "MusicFeaturingArtists" WHERE "FeaturingArtistsId" = "Artists"."Id");
        END
        """,
        """
        CREATE TRIGGER IF NOT EXISTS trg_musics_prune_orphan_artists_after_delete
        AFTER DELETE ON "Musics"
        FOR EACH ROW
        BEGIN
            DELETE FROM "Artists"
            WHERE NOT EXISTS (SELECT 1 FROM "Albums" WHERE "ArtistId" = "Artists"."Id")
              AND NOT EXISTS (SELECT 1 FROM "MusicFeaturingArtists" WHERE "FeaturingArtistsId" = "Artists"."Id");
        END
        """,
        """
        CREATE TRIGGER IF NOT EXISTS trg_mfa_prune_orphan_artists_after_delete
        AFTER DELETE ON "MusicFeaturingArtists"
        FOR EACH ROW
        BEGIN
            DELETE FROM "Artists"
            WHERE "Id" = OLD."FeaturingArtistsId"
              AND NOT EXISTS (SELECT 1 FROM "Albums" WHERE "ArtistId" = "Artists"."Id")
              AND NOT EXISTS (SELECT 1 FROM "MusicFeaturingArtists" WHERE "FeaturingArtistsId" = "Artists"."Id");
        END
        """,
    ];
}
