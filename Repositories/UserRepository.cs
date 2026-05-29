using Microsoft.AspNetCore.Identity;
using Repositories;

public class UserRepository : IUserRepository
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UserRepository(UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<IdentityUser?> GetUserByUsernameAsync(string username)
    {
        return await _userManager.FindByNameAsync(username);
    }

    public async Task<IdentityResult> CreateUserAsync(IdentityUser user, string password)
    {
        return await _userManager.CreateAsync(user, password);
    }

    public async Task<IdentityUser?> GetUserByIdAsync(string userId)
    {
        return await _userManager.FindByIdAsync(userId);
    }

    public async Task<List<IdentityUser>> GetAllUsersAsync()
    {
        return [.. _userManager.Users];
    }

    public async Task<IdentityResult> AddUserToRoleAsync(IdentityUser user, string roleName)
    {
        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            await _roleManager.CreateAsync(new IdentityRole(roleName));
        }
        return await _userManager.AddToRoleAsync(user, roleName);
    }

    public async Task<List<string>> GetUserRolesAsync(IdentityUser user)
    {
        return (List<string>)await _userManager.GetRolesAsync(user);
    }

    public async Task<IdentityResult> DeleteUserAsync(IdentityUser user)
    {
        return await _userManager.DeleteAsync(user);
    }

    public async Task<SignInResult> CheckPasswordSignInAsync(IdentityUser user, string password, bool lockoutOnFailure)
    {
        return await _userManager.CheckPasswordAsync(user, password)
            ? SignInResult.Success
            : SignInResult.Failed;
    }
}