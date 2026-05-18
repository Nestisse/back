using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using backend.Extensions;
using Shared;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();

var useStubs = builder.Configuration.GetValue<bool>("Stub:Enabled");

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(builder.Configuration["DataProtection:KeyPath"] ?? throw new InvalidOperationException("Data Protection key path is not configured.")));

builder.Services.AddSwaggerWithJwt();

if (!useStubs)
{
    builder.Services
        .AddDatabase(builder.Configuration)
        .AddIdentityConfig();
}

builder.Services.AddJwtAuth(builder.Configuration);
builder.Services.AddAppServices(useStubs);
builder.Services.AddCorsPolicy(builder.Configuration["Cors:AllowedHosts"]?.Split(',') ?? Array.Empty<string>());
builder.Services.AddEndpointHttpLogging();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddAuthorization(options =>
    options.AddPolicy("AdminOnly", policy =>
    {
        policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
        policy.RequireRole(Role.Admin.ToString());
    }));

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
app.UseHttpLogging();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
