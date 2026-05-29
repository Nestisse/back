using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Dto.Auth;
using Shared;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;

namespace Services;

public record TokenResult(string Token, DateTime Expiration);

public class AuthService : IAuthService<RegisterDto, LoginDto>
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _configuration;

    public AuthService(SignInManager<IdentityUser> signInManager, RoleManager<IdentityRole> roleManager, IUserRepository userRepository, IConfiguration configuration)
    {
        _signInManager = signInManager;
        _roleManager = roleManager;
        _userRepository = userRepository;
        _configuration = configuration;
    }

    public async Task<IdentityResult> RegisterAsync(RegisterDto model)
    {
        var userExists = await _signInManager.UserManager.FindByNameAsync(model.Username);
        if (userExists != null)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = $"Username {model.Username} already exists."
            });
        }

        if (!await _roleManager.RoleExistsAsync(Role.User.ToString()))
        {
            throw new InvalidOperationException($"Default role '{Role.User}' does not exist.");
        }

        var user = new IdentityUser { UserName = model.Username, Email = model.Email };
        var result = await _userRepository.CreateUserAsync(user, model.Password);

        if (!result.Succeeded)
        {
            return result;
        }

        var roleResult = await _userRepository.AddUserToRoleAsync(user, Role.User.ToString());
        if (!roleResult.Succeeded)
        {
            return roleResult;
        }

        return result;
    }

    public async Task<string?> LoginAsync(LoginDto model) => await LoginBase(model);

    public async Task<string?> LoginAdminAsync(LoginDto model) =>
        await LoginBase(model, user => _signInManager.UserManager.IsInRoleAsync(user, Role.Admin.ToString()));

    public async Task<IdentityResult> PromoteToAdminAsync(string username)
    {
        var user = await _userRepository.GetUserByUsernameAsync(username);
        if (user == null)
        {
            return IdentityResult.Failed(new IdentityError { Description = "User not found." });
        }

        return await _userRepository.AddUserToRoleAsync(user, Role.Admin.ToString());
    }

    private async Task<List<Claim>> BuildClaimsAsync(IdentityUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.UserName!),
            new(ClaimTypes.NameIdentifier, user.Id)
        };

        var roles = await _userRepository.GetUserRolesAsync(user);
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        return claims;
    }

    private async Task<JwtSecurityToken> BuildToken(List<Claim> claims)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Secret"]!));
        var expireMinutes = _configuration.GetValue("Jwt:ExpireMinutes", 60);

        return new JwtSecurityToken(
            expires: DateTime.UtcNow.AddMinutes(expireMinutes),
            claims: claims,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );
    }

    private async Task<string?> LoginBase(LoginDto model, Func<IdentityUser, Task<bool>>? extraCheck = null)
    {
        var user = await _userRepository.GetUserByUsernameAsync(model.Username);
        if (user == null) { return null; }

        var result = await _userRepository.CheckPasswordSignInAsync(user, model.Password, false);
        if (result != SignInResult.Success) { return null; }

        if (extraCheck != null && !await extraCheck(user)) { return null; }

        return await BuildTokenForUser(user);
    }

    private async Task<string?> BuildTokenForUser(IdentityUser user)
    {
        var claims = await BuildClaimsAsync(user);
        var token = await BuildToken(claims);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}