using Microsoft.AspNetCore.Identity;

namespace Shared;

public interface IAuthService<TRegisterDto, TLoginDto>
{
    Task<IdentityResult> RegisterAsync(TRegisterDto model);
    Task<string?> LoginAsync(TLoginDto model);
    Task<IdentityResult> PromoteToAdminAsync(string username);

    Task<string?> LoginAdminAsync(TLoginDto model);
}