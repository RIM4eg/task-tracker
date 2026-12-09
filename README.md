# Engineering Task Tracker

## Backend bootstrap

Install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) at the version pinned in `global.json`. From the repository root, run:

```bash
dotnet build platform/TaskTracker.slnx
dotnet run --project platform/src/TaskTracker.Api --no-build --launch-profile TaskTracker.Api
```

`GET http://localhost:5000/health/live` returns HTTP 200 when the API process is serving HTTP. It checks process liveness only.

Open [Swagger UI](http://localhost:5000/swagger) to explore the API or [OpenAPI JSON](http://localhost:5000/openapi/v1.json) to see the generated contract. The current document describes the liveness endpoint.

## Debug in VS Code

Open the repository root with the Microsoft C# extension installed. Run `npm ci` in `spa/` once before starting the frontend.

In **Run and Debug**, select **Backend + Frontend** and press F5. The backend listens on `http://localhost:5000`. Once Vite is ready, open `http://localhost:5173` in your browser. Select **Backend (.NET)** or **Frontend (Vite)** to start either process separately.

## Project dependencies

- **Domain** has no project references.
- **Application** references Domain and will define use-case and infrastructure contracts.
- **Infrastructure** references Application and Domain and will implement persistence and file storage.
- **API** references Application for HTTP-facing use cases and Infrastructure for dependency injection at startup.

The API registers controllers and standard Problem Details responses. ASP.NET Core generates the OpenAPI document at runtime from endpoint metadata, and Swagger UI displays it.

## Implementation sequence

Each dependent feature starts from `dev` after its prerequisites have been integrated through approved pull requests. Finalize the OpenAPI contract before generating the SPA client. Verify the backend and infrastructure with a platform-only devbox first, then add the SPA service when its image can be built.

## Frontend

See [SPA setup](spa/README.md) for the React board, backend connection, and API client generation.
