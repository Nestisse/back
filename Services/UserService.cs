using Microsoft.AspNetCore.Identity;

namespace Services;

public class UserService : IUserRepository
{
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<IdentityResult> CreateUserAsync(IdentityUser user, string password)
    {
        return await _userRepository.CreateUserAsync(user, password);
    }

    public async Task<IdentityUser?> GetUserByIdAsync(string userId)
    {
        return await _userRepository.GetUserByIdAsync(userId);
    }

    public async Task<List<IdentityUser>> GetAllUsersAsync()
    {
        return await _userRepository.GetAllUsersAsync();
    }

    public async Task<IdentityResult> AddUserToRoleAsync(IdentityUser user, string roleName)
    {
        return await _userRepository.AddUserToRoleAsync(user, roleName);
    }

    public async Task<List<string>> GetUserRolesAsync(IdentityUser user)
    {
        return await _userRepository.GetUserRolesAsync(user);
    }

    public async Task<IdentityResult> DeleteUserAsync(IdentityUser user)
    {
        return await _userRepository.DeleteUserAsync(user);
    }

    public async Task<SignInResult> CheckPasswordSignInAsync(IdentityUser user, string password, bool lockoutOnFailure)
    {
        return await _userRepository.CheckPasswordSignInAsync(user, password, lockoutOnFailure);
    }

    public Task<IdentityUser?> GetUserByUsernameAsync(string username)
    {
        return _userRepository.GetUserByUsernameAsync(username);
    }
}