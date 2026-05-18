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
        return result.Succeeded
            ? Ok(new { message = "User registered successfully." })
            : BadRequest(result.Errors);
    }

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginDto model)
    {
        var token = await _authService.LoginAsync(model);
        return token != null
            ? Ok(new { token })
            : Unauthorized(new { message = "Invalid credentials." });
    }

    [HttpPost("admin/login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LoginAdmin([FromBody] LoginDto model)
    {
        var token = await _authService.LoginAdminAsync(model);
        return token != null
            ? Ok(new { token })
            : Unauthorized(new { message = "Invalid credentials." });
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPost("admin/promote/{username}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> PromoteToAdmin(string username)
    {
        var result = await _authService.PromoteToAdminAsync(username);
        return result.Succeeded
            ? Ok(new { message = $"{username} is now an Admin." })
            : BadRequest(result.Errors);
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpGet("verify")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Verify()
    {
        return Ok(new { valid = true });
    }
}
