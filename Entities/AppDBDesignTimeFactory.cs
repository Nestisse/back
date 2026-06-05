using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Entities;

public sealed class AppDBDesignTimeFactory : IDesignTimeDbContextFactory<AppDB>
{
    public AppDB CreateDbContext(string[] args)
    {
        // Bundle build only needs a valid connection string shape; runtime uses env from compose.
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=efbundle_build;Username=ef;Password=ef";

        int? commandTimeoutSeconds = int.TryParse(
            Environment.GetEnvironmentVariable("Database__CommandTimeoutSeconds"),
            out var timeout)
            ? timeout
            : null;

        var options = new DbContextOptionsBuilder<AppDB>();
        options.UseNpgsql(connectionString, npgsql =>
        {
            if (commandTimeoutSeconds is not null)
                npgsql.CommandTimeout(commandTimeoutSeconds.Value);
        });

        return new AppDB(options.Options);
    }
}
