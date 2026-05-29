using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Services;
using Shared;

namespace backend.Controllers;

[Authorize(Policy = "AdminOnly")]
[ApiController]
[Route("api/[controller]")]
public class UserController(IUserService userService) : ControllerBase
{
    private readonly IUserService _userService = userService;

    public UserDto MapToDto(IdentityUser user, List<string> roles) => new UserDto
    {
        Id = user.Id,
        Username = user.UserName ?? string.Empty,
        Email = user.Email ?? string.Empty,
        Roles = roles
    };

    [Authorize(Policy = "AdminOnly")]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllUsers()
    {
        var users = await _userService.GetAllUsersAsync();
        var userDtos = new List<UserDto>();
        foreach (var user in users)
        {
            var roles = await _userService.GetUserRolesAsync(user);
            userDtos.Add(MapToDto(user, roles));
        }
        return Ok(userDtos);
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(string id)
    {
        var user = await _userService.GetUserByIdAsync(id);
        if (user == null)
        {
            return NotFound(new { message = "User not found." });
        }
        var roles = await _userService.GetUserRolesAsync(user);
        return Ok(MapToDto(user, roles));
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPost("promote/{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> PromoteToAdmin(string id)
    {

        var user = await _userService.GetUserByIdAsync(id);
        if (user == null)
        {
            return NotFound(new { message = "User not found." });
        }

        var result = await _userService.AddUserToRoleAsync(
            user,
            Role.Admin.ToString()
        );
        return result.Succeeded
            ? Ok(new { message = $"{user.UserName} is now an Admin." })
            : BadRequest(result.Errors);
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(string id)
    {
        var user = await _userService.GetUserByIdAsync(id);
        if (user == null)
        {
            return NotFound(new { message = "User not found." });

        }
        await _userService.DeleteUserAsync(user);
        return Ok(new { message = "User deleted successfully." });
    }

}