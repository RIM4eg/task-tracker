namespace TaskTracker.Infrastructure;

public sealed class S3Options
{
    public string? ServiceUrl { get; init; }
    public string Region { get; init; } = "us-east-1";
    public string? BucketName { get; init; }
    public bool UseAnonymousCredentials { get; init; }
}
