using Dto.Auth;
using Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService<RegisterDto, LoginDto> _authService;

    public AuthController(IAuthService<RegisterDto, LoginDto> authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterDto model)
    {
        var result = await _authService.RegisterAsync(model);
        return result.Succeeded ? Ok("User registered successfully.") : BadRequest(result.Errors);
    }

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginDto model)
    {
        var token = await _authService.LoginAsync(model);
        if (token == null) return Unauthorized("Invalid credentials.");

        return Ok(new { token });
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPost("promote/{username}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> PromoteToAdmin(string username)
    {
        var result = await _authService.PromoteToAdminAsync(username);
        return result.Succeeded ? Ok($"{username} is now an Admin.") : BadRequest(result.Errors);
    }
}