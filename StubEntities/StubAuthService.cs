using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Dto.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Shared;

namespace StubEntities;

public class StubAuthService : IAuthService<RegisterDto, LoginDto>
{
    private readonly IConfiguration _configuration;

    public StubAuthService(IConfiguration configuration)
    {
        _configuration = configuration;
        StubUserStore.EnsureInitialized(configuration);
    }

    public Task<IdentityResult> RegisterAsync(RegisterDto model)
    {
        if (StubUserStore.UsernameExists(model.Username))
        {
            return Task.FromResult(IdentityResult.Failed(new IdentityError
            {
                Description = $"Username {model.Username} already exists."
            }));
        }

        StubUserStore.Add(model.Username, model.Email, model.Password, Role.User.ToString());
        return Task.FromResult(IdentityResult.Success);
    }

    public Task<string?> LoginAsync(LoginDto model) =>
        Task.FromResult(Login(model.Username, model.Password));

    public Task<string?> LoginAdminAsync(LoginDto model)
    {
        var user = StubUserStore.FindByUsername(model.Username);
        if (user == null || user.Password != model.Password || !user.IsInRole(Role.Admin.ToString()))
        {
            return Task.FromResult<string?>(null);
        }

        return Task.FromResult<string?>(BuildToken(user));
    }

    public Task<IdentityResult> PromoteToAdminAsync(string username)
    {
        var user = StubUserStore.FindByUsername(username);
        if (user == null)
        {
            return Task.FromResult(IdentityResult.Failed(new IdentityError { Description = "User not found." }));
        }

        StubUserStore.TryAddRole(user, Role.Admin.ToString());
        return Task.FromResult(IdentityResult.Success);
    }

    private string? Login(string username, string password)
    {
        var user = StubUserStore.FindByUsername(username);
        if (user == null || user.Password != password)
        {
            return null;
        }

        return BuildToken(user);
    }

    private string BuildToken(StubUserRecord user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.NameIdentifier, user.Id)
        };

        claims.AddRange(user.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var key = JwtSigningKey.Create(_configuration["Jwt:Secret"]!);
        var expireMinutes = GetExpireMinutes(_configuration);

        var token = new JwtSecurityToken(
            expires: DateTime.UtcNow.AddMinutes(expireMinutes),
            claims: claims,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static int GetExpireMinutes(IConfiguration configuration) =>
        configuration.GetValue("Jwt:ExpirationMinutes",
            configuration.GetValue("Jwt:ExpireMinutes", 60));
}
