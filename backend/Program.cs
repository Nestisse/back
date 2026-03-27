using Microsoft.AspNetCore.DataProtection;
using backend.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(builder.Configuration["DataProtection:KeyPath"] ?? throw new InvalidOperationException("Data Protection key path is not configured.")));

builder.Services
    .AddDatabase(builder.Configuration)
    .AddIdentityConfig()
    .AddJwtAuth(builder.Configuration)
    .AddAppServices()
    .AddSwaggerWithJwt();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API v1");
    });
}

await app.Services.MigrateDatabaseAsync();
await app.Services.SeedRolesAsync();
await app.Services.SeedAdminAsync(app.Configuration, app.Logger);

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();