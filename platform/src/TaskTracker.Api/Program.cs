using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api;
using TaskTracker.Application.Attachments;
using TaskTracker.Application.Comments;
using TaskTracker.Infrastructure;
using TaskTracker.Infrastructure.Attachments;
using TaskTracker.Infrastructure.Comments;
using TaskTracker.Application.Projects;
using TaskTracker.Application.Tasks;
using TaskTracker.Application.Users;
using TaskTracker.Infrastructure.Projects;
using TaskTracker.Infrastructure.Tasks;
using TaskTracker.Infrastructure.Users;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers()
    .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions));
// The OpenAPI document reads these options, so it describes JSON exactly as the controllers send it.
builder.Services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<ApiInfoDocumentTransformer>();
    options.AddDocumentTransformer<BearerSecurityDocumentTransformer>();
});
var databaseConnectionString = builder.Configuration.GetConnectionString("Database");
var s3Options = builder.Configuration.GetSection("S3").Get<S3Options>() ?? throw new InvalidOperationException("S3 configuration is missing.");
builder.Services.AddDatabaseInfrastructure(databaseConnectionString);
builder.Services.AddS3Infrastructure(s3Options);
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddSingleton<UserMapper>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddSingleton<ProjectMapper>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<ITaskRepository, TaskRepository>();
builder.Services.AddSingleton<TaskMapper>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<ICommentRepository, CommentRepository>();
builder.Services.AddSingleton<CommentMapper>();
builder.Services.AddScoped<ICommentService, CommentService>();
builder.Services.AddSingleton<IFileStorage, S3FileStorage>();
builder.Services.AddScoped<IAttachmentRepository, AttachmentRepository>();
builder.Services.AddSingleton<AttachmentMapper>();
builder.Services.AddScoped<IAttachmentService, AttachmentService>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapOpenApi();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Task Tracker API v1"));
app.MapControllers();
app.MapGet("/health/live", () => TypedResults.Ok())
    .WithName("GetLiveness")
    .WithSummary("Check API liveness")
    .WithDescription("Returns HTTP 200 when the API process is able to serve requests.");
app.MapHealthChecks("/health/ready").ExcludeFromDescription();

app.Run();

static void ConfigureJson(JsonSerializerOptions options)
{
    options.Converters.Add(new JsonStringEnumConverter());
    options.NumberHandling = JsonNumberHandling.Strict;
}

/// <summary>Exposes the API entry point for integration testing.</summary>
public partial class Program { }
