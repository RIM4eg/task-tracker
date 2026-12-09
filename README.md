# Engineering Task Tracker

## Run locally

From the repository root:

```sh
cd devbox
docker compose up --build
```

The API is available at <http://localhost:5000>. Explore the API in [Swagger UI](http://localhost:5000/swagger) or view the generated [OpenAPI JSON](http://localhost:5000/openapi/v1.json). PostgreSQL and S3Mock are private to the Compose network.

The API reads defaults from `platform/src/TaskTracker.Api/appsettings.json`. Compose overrides the database and S3 endpoints through environment variables.

Versioned SQL migrations in `platform/src/TaskTracker.Infrastructure/Database/Migrations/` are applied by the API at startup. Use UTC timestamps in Evolve's version segments, for example `V2026_12_09_143015__Create_projects.sql` (`VYYYY_MM_DD_HHmmss__Description.sql`).

## Build

With the .NET SDK version from `global.json` installed, run from the repository root:

```sh
dotnet build platform/TaskTracker.slnx
```

## Frontend

See [spa/README.md](spa/README.md).
