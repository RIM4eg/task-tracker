using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.DependencyInjection;

namespace TaskTracker.Infrastructure;

public static class S3InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddS3Infrastructure(
        this IServiceCollection services,
        S3Options options)
    {
        services.AddSingleton(options);
        if (!string.IsNullOrWhiteSpace(options.BucketName))
        {
            services.AddSingleton<IAmazonS3>(_ => CreateS3Client(options));
        }

        services.AddHealthChecks()
            .AddCheck<S3ReadinessCheck>("s3", timeout: TimeSpan.FromSeconds(3));

        return services;
    }

    private static AmazonS3Client CreateS3Client(S3Options options)
    {
        if (string.IsNullOrWhiteSpace(options.ServiceUrl))
        {
            return new AmazonS3Client(RegionEndpoint.GetBySystemName(options.Region));
        }

        var config = new AmazonS3Config
        {
            ServiceURL = options.ServiceUrl,
            AuthenticationRegion = options.Region,
            ForcePathStyle = true
        };

        return options.UseAnonymousCredentials
            ? new AmazonS3Client(new AnonymousAWSCredentials(), config)
            : new AmazonS3Client(config);
    }
}
