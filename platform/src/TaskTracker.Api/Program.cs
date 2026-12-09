using TaskTracker.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
var databaseConnectionString = builder.Configuration.GetConnectionString("Database");
var s3Options = builder.Configuration.GetSection("S3").Get<S3Options>() ?? throw new InvalidOperationException("S3 configuration is missing.");
builder.Services.AddDatabaseInfrastructure(databaseConnectionString);
builder.Services.AddS3Infrastructure(s3Options);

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

public partial class Program { }
