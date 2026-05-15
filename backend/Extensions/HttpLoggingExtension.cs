using Microsoft.AspNetCore.HttpLogging;

namespace backend.Extensions;

public static class HttpLoggingExtension
{
    public static IServiceCollection AddEndpointHttpLogging(this IServiceCollection services)
    {
        services.AddHttpLogging(options =>
        {
            options.CombineLogs = true;
            options.LoggingFields = HttpLoggingFields.RequestMethod
                | HttpLoggingFields.RequestPath
                | HttpLoggingFields.ResponseStatusCode
                | HttpLoggingFields.Duration;
        });

        return services;
    }
}
