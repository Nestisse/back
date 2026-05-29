using Microsoft.AspNetCore.Identity;

public interface IUserRepository
{
    Task<IdentityUser?> GetUserByUsernameAsync(string username);
    Task<IdentityResult> CreateUserAsync(IdentityUser user, string password);
    Task<IdentityUser?> GetUserByIdAsync(string userId);
    Task<List<IdentityUser>> GetAllUsersAsync();
    Task<IdentityResult> AddUserToRoleAsync(IdentityUser user, string roleName);
    Task<List<string>> GetUserRolesAsync(IdentityUser user);
    Task<IdentityResult> DeleteUserAsync(IdentityUser user);
    Task<SignInResult> CheckPasswordSignInAsync(IdentityUser user, string password, bool lockoutOnFailure);
}