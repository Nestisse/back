using Dto.Music;
using Dto.Music.Requests;
using Dto.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;
using Shared;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MusicController : ControllerBase
{
    private readonly ILogger<MusicController> _logger;
    private readonly IMusicRepository<MusicDto> _musicRepository;
    private readonly IMusicAdminService _musicAdminService;
    private readonly MusicCreationService _musicCreationService;
    private readonly IMatcher<MatchQueryDto> _matcher;

    public MusicController(
        IMusicRepository<MusicDto> musicRepository,
        IMusicAdminService musicAdminService,
        MusicCreationService musicCreationService,
        IMatcher<MatchQueryDto> matcher,
        ILogger<MusicController> logger)
    {
        _musicRepository = musicRepository;
        _musicAdminService = musicAdminService;
        _musicCreationService = musicCreationService;
        _matcher = matcher;
        _logger = logger;
    }

    [HttpPost("match")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<MusicDto?>> MatchMusic([FromBody] MatchQueryDto query)
    {
        try
        {
            int? matchId = await _matcher.FindBestMatch(query);
            if (matchId == null)
            {
                return NotFound();
            }

            MusicDto? music = await _musicRepository.GetById(matchId.Value);
            if (music == null)
            {
                _logger.LogWarning("Match found with ID {MatchId}, but no corresponding music found in repository.", matchId.Value);
                return NotFound();
            }

            return Ok(music);
        }
        catch (Exception ex)
        {
            _logger.LogError("An error occurred while processing the match request : {Message}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing the request.");
        }
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<MusicDto>>> GetAll([FromQuery] MusicQueryDto query)
    {
        var result = await _musicAdminService.GetAllAsync(query);
        return Ok(result);
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<MusicDto?>> GetById(int id)
    {
        var music = await _musicRepository.GetById(id);
        if (music == null)
        {
            return NotFound(new { message = "Music not found." });
        }

        return Ok(music);
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<MusicDto?>> CreateMusic([FromBody] MusicCreateRequest request)
    {
        if (request.Fingerprints == null || request.Fingerprints.Count == 0)
        {
            return BadRequest(new { Error = "At least one fingerprint is required." });
        }

        try
        {
            var created = await _musicCreationService.CreateAsync(request);
            return created == null
                ? StatusCode(StatusCodes.Status500InternalServerError)
                : Ok(created);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid music create request");
            return BadRequest(new { Error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Music creation failed");
            return StatusCode(StatusCodes.Status500InternalServerError, new { Error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating music");
            return StatusCode(StatusCodes.Status500InternalServerError, new { Error = "An unexpected error occurred." });
        }
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _musicAdminService.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound(new { message = "Music not found." });
        }

        return NoContent();
    }
}
