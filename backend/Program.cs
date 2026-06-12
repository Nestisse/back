using Microsoft.AspNetCore.DataProtection;
using Services;
using backend.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();
builder.AddAppLogging();
builder.AddAppOpenTelemetry();

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 32 * 1024 * 1024;
});

var useStubs = builder.Configuration.GetValue<bool>("Stub:Enabled");

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(builder.Configuration["DataProtection:KeyPath"] ?? throw new InvalidOperationException("Data Protection key path is not configured.")));

builder.Services.AddSwaggerWithJwt();

if (!useStubs)
{
    builder.Services
        .AddDatabase(builder.Configuration)
        .AddIdentityConfig()
        .AddJwtAuth(builder.Configuration);
}

builder.Services.Configure<MatchingOptions>(builder.Configuration.GetSection(MatchingOptions.SectionName));
builder.Services.Configure<MatchingSessionCleanupOptions>(
    builder.Configuration.GetSection(MatchingSessionCleanupOptions.SectionName));
builder.Services.Configure<FingerprintBlacklistOptions>(
    builder.Configuration.GetSection(FingerprintBlacklistOptions.SectionName));

builder.Services.AddAppServices(useStubs);

builder.Services.AddCorsPolicy(builder.Configuration["Cors:AllowedHosts"]?.Split(',') ?? Array.Empty<string>());

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddAuthorization(options =>
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API v1");
    });
}

if (!useStubs)
{
    await app.Services.SeedRolesAsync();
    await app.Services.SeedAdminAsync(app.Configuration, app.Logger);
}

app.UseCors("AllowFrontend");
app.UseHttpsRedirection();

app.UseRequestLogging();

if (!useStubs)
{
    app.UseAuthentication();
}

// Toujours actif pour que [Authorize] sur les endpoints protégés s'applique lorsque JWT est configuré.
app.UseAuthorization();

app.MapControllers();
app.Run();