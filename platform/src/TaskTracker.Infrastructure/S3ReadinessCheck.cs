using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TaskTracker.Infrastructure;

internal sealed class S3ReadinessCheck(S3Options options, IAmazonS3? client = null) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken)
    {
        if (client is null)
        {
            return HealthCheckResult.Unhealthy("The S3 bucket is not configured.");
        }

        await client.ListObjectsV2Async(new ListObjectsV2Request
        {
            BucketName = options.BucketName,
            MaxKeys = 1
        }, cancellationToken);

        return HealthCheckResult.Healthy();
    }
}
