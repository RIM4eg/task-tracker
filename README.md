# Engineering Task Tracker

## Run locally

From the repository root:

```sh
docker compose up --build
```

## Tests

Run all backend tests from the repository root:

```sh
dotnet test platform/TaskTracker.slnx
```

Integration tests use Testcontainers and require Docker.

The API is available at <http://localhost:5000>. Explore the API in [Swagger UI](http://localhost:5000/swagger) or view the generated [OpenAPI JSON](http://localhost:5000/openapi/v1.json). PostgreSQL and S3Mock are also available on localhost at ports `5432` and `9090`, matching `appsettings.json` so the API can run directly from an IDE.

The API reads defaults from `platform/src/TaskTracker.Api/appsettings.json`. Compose overrides the database and S3 endpoints through environment variables.

To debug the API from an IDE or run it with `dotnet` on the host, start only its dependencies first:

```sh
docker compose up -d postgres s3mock
dotnet run --project platform/src/TaskTracker.Api
```

The Compose ports are bound to localhost and match the API's local settings.

Versioned SQL migrations in `platform/src/TaskTracker.Infrastructure/Database/Migrations/` are applied by the API at startup. Use UTC timestamps in Evolve's version segments, for example `V2026_12_09_143015__Create_projects.sql` (`VYYYY_MM_DD_HHmmss__Description.sql`).

To fill a local database with sample users, projects, tasks and comments, run this after the API has applied the migrations:

```sh
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U task_tracker -d task_tracker < platform/fixtures/seed.sql
```

The script uses fixed IDs and skips rows that already exist, so it is safe to run again. It is not a migration and never runs automatically.

## Build

With the .NET SDK version from `global.json` installed, run from the repository root:

```sh
dotnet build platform/TaskTracker.slnx
```

## Frontend

See [spa/README.md](spa/README.md).
