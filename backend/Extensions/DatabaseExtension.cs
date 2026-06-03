using Entities;
using Microsoft.EntityFrameworkCore;

namespace backend.Extensions;

public static class DatabaseExtensions
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDB>(options =>
        {
            var commandTimeoutSeconds = config.GetValue<int?>("Database:CommandTimeoutSeconds");
            options.UseNpgsql(
                config.GetConnectionString("DefaultConnection"),
                npgsql =>
                {
                    if (commandTimeoutSeconds is not null)
                        npgsql.CommandTimeout(commandTimeoutSeconds.Value);
                });
        });

        return services;
    }

}