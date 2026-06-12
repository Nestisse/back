# Backend - API music / fingerprints

API ASP.NET Core (API REST) avec PostgreSQL, identité JWT, et endpoint de matching de fingerprints audio.

## Prérequis

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- PostgreSQL 16 pour une exécution hors Docker (`appsettings.*` ou chaîne de connexion locale)
- [Docker Compose](https://docs.docker.com/compose/) pour l’exécution conteneurisée

## Structure du dépôt

| Dossier / projet               | Rôle                                                          |
| ------------------------------ | ------------------------------------------------------------- |
| `backend/`                     | Point d’entrée web (`Program.cs`), contrôleurs, extensions DI |
| `Entities/`                    | Modèle EF Core, migrations (`AppDB`)                          |
| `DbSeedRunner/`                | Job console de seed des données métier depuis CSV             |
| `Services/`                    | Logique métier (auth, matching, etc.)                         |
| `Repositories/`                | Accès données (implémentation “réelle”)                       |
| `StubEntities/`                | Données de dev en mémoire (CSV sous `StubEntities/Data/`)     |
| `Dto/`, `Shared/`, `Mappings/` | DTOs, interfaces, profiles AutoMapper                         |
| `Tests/`                       | Tests xUnit                                                   |

## Configuration

Copier `.env.example` vers `.env`, puis ajuster les valeurs.

Variables notables :

| Variable                               | Rôle                                                                                                                 |
| -------------------------------------- | -------------------------------------------------------------------------------------------------------------------- |
| `POSTGRES_*`                           | Connexion PostgreSQL pour Docker                                                                                     |
| `JWT_SECRET`, `JWT_EXPIRATION_MINUTES` | JWT                                                                                                                  |
| `DATA_PROTECTION_KEY_PATH`             | Dossier des clés DataProtection (persisté sur le backend en dev via volume)                                          |
| `ADMIN_ACCOUNT_*`                      | Identifiants du compte admin robot (utilisés si `SEED_ADMIN_ACCOUNT=true`)                                           |
| `SEED_ADMIN_ACCOUNT`                   | `true` = au démarrage du backend, crée ou met à jour l’admin robot depuis `ADMIN_ACCOUNT_*`                          |
| `STUB_ENABLED`                         | `true` = stubs CSV/mémoire + pas de PostgreSQL/auth obligatoires ; `false` = Postgres + repositories + matching réel |
| `SEED_APP_DATA_FROM_CSV`               | Active le service `db-seed-app-data` pour injecter les données métier depuis CSV                                     |
| `SEED_FINGERPRINT_SQL_TIMEOUT_SECONDS` | Timeout SQL (s) du merge fingerprints dans `DbSeedRunner` (`0` = illimité)                                           |
| `SEED_PARALLEL_FINGERPRINT_CSV`        | Parse les CSV fingerprints en parallèle pendant le seed (`true` par défaut en compose dev)                           |
| `MIGRATION_COMMAND_TIMEOUT_SECONDS`    | Timeout SQL (s) de `db-apply-migrations` (`0` = illimité ; requis pour le backfill `FingerprintMatchIndex`)        |

En dotnet, ces variables suivent aussi la convention ASP.NET : doubles underscores → sections (`Jwt__Secret` → `Jwt:Secret`).

### Logging (EF / PostgreSQL)

| Environnement | `Microsoft.EntityFrameworkCore.Database.Command` | Effet |
| ------------- | ------------------------------------------------ | ----- |
| Development | `Information` | Requêtes SQL EF dans les logs (`Executed DbCommand`) |
| Production | `None` | Pas de SQL ligne à ligne |

Override temporaire en prod : `Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command=Information`.

### Observabilité OpenTelemetry (Npgsql)

Quand `OTEL_EXPORTER_OTLP_ENDPOINT` est défini (voir `docker-compose.observability.yml` ou `.env.example`), le backend exporte :

| Source | Rôle |
| ------ | ---- |
| `AddNpgsql` / `AddNpgsqlInstrumentation` | Spans et métriques driver Npgsql (commandes SQL, connexions) |
| `MatchTelemetry` | Spans/métriques métier du endpoint match |

Les spans DB proviennent uniquement de Npgsql (niveau driver). L’instrumentation EF Core n’est pas activée pour éviter des spans qui se chevaucheraient sur une même requête. Les logs EF (`Database.Command`) restent complémentaires en dev.

### Matching (`BatchMatchingOrchestrator`)

Définir dans `appsettings*.json` (ou équivalent environnement : `Matching__MinimumScore`, etc.) :


| Clé | Rôle |
| --- | --- |
| `Matching:MinimumScore` | Score cumulé minimum avant évaluation des règles d’acceptation (défaut : 50) |
| `Matching:MinimumWinnerRatio` | Ratio gagnant / second requis pour accepter le match (défaut : 1.4) |
| `Matching:GoldenMinimumScore` | Accepte le match même si le ratio est insuffisant (défaut : 90) |

`POST /api/music/match` accepte un `sessionId` optionnel dans le body (`MatchQueryDto`) pour enchaîner les batches. Réponse : `{ sessionId, status, music? }` - pas de score intermédiaire exposé au client.

Les fingerprints restent tous dans `Fingerprints` (archive). Le matching lit uniquement `FingerprintMatchIndex`, une table d’index chaud synchronisée par triggers PostgreSQL :

- `INSERT` sur `Fingerprints` → copie dans l’index si le token n’est pas blacklisté
- `INSERT` sur `BlacklistedTokens` → purge de l’index pour ce token

`FingerprintBlacklistDetectionHostedService` détecte périodiquement les tokens présents dans trop de musiques distinctes (`FingerprintBlacklist:MinDistinctMusicCount`, défaut 100) et les insère dans `BlacklistedTokens`.

La fonction C++ équivalente est `match_passes_acceptance` dans `fingerprint-cpp-lib/include/fingerprint/match.hpp`.

## Lancer avec Docker

**Développement** (`docker-compose.dev.yml`) - build local, volumes séparés, Swagger en `Development` :

```bash
docker compose -f docker-compose.dev.yml --env-file .env up --build
```

- API : [http://localhost:55455](http://localhost:55455)
- Swagger UI : [http://localhost:55455/swagger](http://localhost:55455/swagger)
- Postgres exposé sur le host : `localhost:55456`

Le service `postgres` a un healthcheck, puis la chaîne de bootstrap s’exécute avant l’API :

- `db-apply-migrations` applique les migrations EF
- `db-seed-app-data` seed les données métier (artists/albums/musics/fingerprints)
- `shazzamaleykum_backend` démarre ensuite et seed uniquement l’Identity (roles/admin)

**Production** (`docker-compose.yml`) - image registry, volumes distincts de ceux du dev.

```bash
docker compose --env-file .env up -d
```

Observability (Tempo, Prometheus, Grafana, OTel) est **optionnelle** via le merge file `docker-compose.observability.yml` (~1,5 Go RAM). Sans ce fichier : pas de stack observability, pas d’OTel in-app.

```bash
docker compose \
  -f docker-compose.yml \
  -f docker-compose.observability.yml \
  --env-file .env up -d
```

**Production avec build local** (sources sur le serveur, pas de pull registry, utile pour déployer en prod quand harbor est down) `docker-compose.build.yml` :

```bash
docker compose \
  -f docker-compose.yml \
  -f docker-compose.build.yml \
  -f docker-compose.observability.yml \
  --env-file .env up -d --build
```

Les volumes **dev** et **prod** ont des noms différents pour ne pas mélanger les données.

## Lancer en local (sans Docker)

```bash
dotnet restore
dotnet run --project backend/backend.csproj
```

Configurer la chaîne Postgres ou définir `STUB_ENABLED=true` sans base réelle selon le besoin. En `Development`, Swagger est activé dans `backend/Program.cs`.

## Stub vs mode “réel”

Contrôlé par `Stub:Enabled` (env `STUB__Enabled` / `STUB_ENABLED`).

- **Stub (`true`)** : données musiques/albums/artistes/fingerprints depuis `StubEntities/Data/**/*.csv`, même pipeline batch que en prod (`BatchMatchingOrchestrator`).
- **Réel (`false`)** : migrations EF via `db-apply-migrations`, seed app data via `db-seed-app-data`, seed Identity (roles/admin) côté backend, repositories EF, JWT.

## Données stub CSV (`StubEntities/Data`)

Les données CSV de stub sont générées depuis [fingerprint-cpp-lib](../fingerprint-cpp-lib/README.md) à partir des `samples/**/album_metadata.json` + `.wav`.

Le générateur produit l’ensemble des fichiers attendus :

- `Artists/artists.csv`
- `Albums/albums.csv`
- `Musics/musics.csv` (colonne `FeaturingArtistIds` : Deezer `contributors` + repli titre `feat.`/`ft.`/`featuring`)
- `Fingerprints/<MusicId>.csv`

Contrat audio de référence: **WAV PCM mono 16-bit en 44.1 kHz**.
Le backend ne resample pas; il suppose que les fingerprints de la base et les
requêtes runtime proviennent du même contrat de génération.

Depuis le clone **à côté** de ce dépôt (`sae/back` et `sae/fingerprint-cpp-lib`) :

```bash
cd ../fingerprint-cpp-lib
cmake -S . -B build && cmake --build build -j
python3 tools/generate_stub_data_from_samples.py \
  --output-dir ../back/StubEntities/Data
```

Le script est incrémental : il évite de régénérer les fingerprints inchangés via un cache sous `StubEntities/Data/.cache/`.

Forcer une régénération complète (par exemple après changement de l’algorithme de fingerprint) :

```bash
cd ../fingerprint-cpp-lib
python3 tools/generate_stub_data_from_samples.py \
  --output-dir ../back/StubEntities/Data \
  --force
```

**Note importante** : ces fichiers nourrissent les **stubs en mémoire** et servent aussi au service `db-seed-app-data` quand `SEED_APP_DATA_FROM_CSV=true`.

## Catalogue - suppressions en cascade et artistes orphelins

- **EF** : `Artist` → `Albums` → `Musics` → `Fingerprints` en `[DeleteBehavior(Cascade)]` sur les navigations ; `AppDB` ne garde que l’extension `citext`, le many-to-many et l’index fingerprint `INCLUDE`.
- **PostgreSQL** : triggers `zzazzam_prune_orphan_artists` (migration `CatalogOrphanArtistTriggers`) suppriment un artiste s’il n’a plus d’album ni de feat (`MusicFeaturingArtists`).

## Migrations EF Core

Cible : projet `Entities`, context `AppDB`, projet de démarrage `backend`.

```bash
make migration name=NomMigration
```

La cible `migration` du `Makefile` force `Stub__Enabled=false` pendant la commande, afin que le projet de démarrage enregistre `AppDB` comme en production (sans quoi `dotnet ef` peut échouer à résoudre `DbContextOptions<AppDB>`).

Équivalent manuel :

```bash
Stub__Enabled=false dotnet ef migrations add NomMigration \
  --project Entities \
  --startup-project backend \
  --context AppDB
```

Application des migrations sur une base existante (hors backend runtime) :

```bash
Stub__Enabled=false dotnet ef database update \
  --project Entities \
  --startup-project backend \
  --context AppDB
```

## Tests

```bash
dotnet test
```

En cas de souci MSBuild (pipes / plusieurs nœuds) :

```bash
dotnet test -m:1 /p:UseSharedCompilation=false
```
