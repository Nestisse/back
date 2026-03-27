using Microsoft.AspNetCore.DataProtection;
using backend.Extensions;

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
        .AddIdentityConfig()
        .AddJwtAuth(builder.Configuration);
}

builder.Services.AddAppServices(useStubs);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")  // origine Svelte
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddControllers();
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

if (!useStubs)
{
    app.UseAuthentication();
}

// Toujours actif pour que [Authorize] sur les endpoints protégés s'applique lorsque JWT est configuré.
app.UseAuthorization();

app.MapControllers();
app.Run();