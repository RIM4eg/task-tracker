using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace TaskTracker.Api;

internal sealed class ApiInfoDocumentTransformer : IOpenApiDocumentTransformer
{
    private const string Description =
        """
        Backend for a small engineering task tracker. Users work in projects; projects contain tasks with a status,
        an assignee and a deadline; tasks have comments and file attachments.

        ## Connecting

        - All endpoints live under `/api` on the server listed below (`http://localhost:5000` when running locally).
        - Send `Authorization: Bearer <JWT>` with every `/api` request. The contract declares authentication, but this
          version of the API does not validate tokens yet.
        - Requests and responses use JSON (`application/json`), except file upload and download.

        ## Errors

        Errors are problem details (RFC 9457, `application/problem+json`) with `status`, `title` and `detail`.

        - `400` — validation failed; `errors` maps each invalid field to its messages.
        - `404` — a resource in the URL does not exist.
        - `409` — the request conflicts with existing data, such as a duplicate email or an assignee who does not
          work in the task's project.

        ## Data formats

        - IDs are UUIDs.
        - Dates such as `deadline` are `YYYY-MM-DD`, without a time.
        - Enums are strings; for example, a task `status` is `Todo`, `InProgress` or `Done`.
        - Lists are returned in full, without pagination.
        - Upload a file with `POST /api/tasks/{taskId}/attachments` as `multipart/form-data` with one part named
          `file`, up to 25 MB. Download it with `GET /api/attachments/{id}/content`.
        """;

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info.Title = "Engineering Task Tracker API";
        document.Info.Description = Description;
        return Task.CompletedTask;
    }
}
