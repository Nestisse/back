using Dto.Music;
using Dto.Music.Requests;
using Dto.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using backend.Observability.Match;
using Services;
using Shared;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MusicController : ControllerBase
{
    private readonly ILogger<MusicController> _logger;
    private readonly IMusicRepository<MusicDto> _musicRepository;
    private readonly MusicService _musicService;
    private readonly MusicCreationService _musicCreationService;
    private readonly IMatcher<MatchQueryDto> _matcher;
    private readonly MatchHttpTelemetry _matchTelemetry;

    public MusicController(
        IMusicRepository<MusicDto> musicRepository,
        MusicService musicService,
        MusicCreationService musicCreationService,
        IMatcher<MatchQueryDto> matcher,
        MatchHttpTelemetry matchTelemetry,
        ILogger<MusicController> logger)
    {
        _musicRepository = musicRepository;
        _musicService = musicService;
        _musicCreationService = musicCreationService;
        _matcher = matcher;
        _matchTelemetry = matchTelemetry;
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
                _matchTelemetry.RecordNotFound();
                return NotFound();
            }

            MusicDto? music = await _matchTelemetry.LoadResultMusicAsync(
                matchId.Value,
                () => _musicRepository.GetById(matchId.Value));
            if (music == null)
            {
                _logger.LogWarning(
                    "Match found with ID {MatchId}, but no corresponding music found in repository.",
                    matchId.Value);
                _matchTelemetry.RecordOrphanMatch();
                return NotFound();
            }

            _matchTelemetry.RecordSuccess();
            return Ok(music);
        }
        catch (Exception ex)
        {
            _matchTelemetry.RecordError();
            _logger.LogError(
                "An error occurred while processing the match request : {Message}",
                ex.Message);
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                "An error occurred while processing the request.");
        }
    }

    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MusicDto?>> GetMusicById(int id)
    {
        var music = await _musicRepository.GetById(id);
        if (music == null)
        {
            return NotFound();
        }
        return Ok(music);
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMusic(int id)
    {
        var deleted = await _musicService.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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
            _logger.LogWarning("Invalid music create request: {Message}", ex.Message);
            return BadRequest(new { Error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Music creation rejected: {Message}", ex.Message);
            return Conflict(new { Error = ex.Message });
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            _logger.LogWarning("Music creation conflict (duplicate key)");
            return Conflict(new
            {
                Error =
                    "Some fingerprints could not be stored (duplicate key)."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating music");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { Error = "An unexpected error occurred." });
        }
    }
}
