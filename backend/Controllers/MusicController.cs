using Dto.Music;
using Dto.Music.Requests;
using Dto.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Services;
using Services.Matching;
using Shared;
using Shared.Observability.Match;
using Shared.Session;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MusicController : ControllerBase
{
    private readonly ILogger<MusicController> _logger;
    private readonly IMusicRepository<MusicDto> _musicRepository;
    private readonly MusicService _musicService;
    private readonly MusicCreationService _musicCreationService;
    private readonly IBatchMatchingService _batchMatchingService;
    private readonly IMatchTelemetry _telemetry;
    private readonly ISessionStore _sessionStore;

    public MusicController(
        IMusicRepository<MusicDto> musicRepository,
        MusicService musicService,
        MusicCreationService musicCreationService,
        IBatchMatchingService batchMatchingService,
        IMatchTelemetry telemetry,
        ILogger<MusicController> logger,
        ISessionStore sessionStore)
    {
        _musicRepository = musicRepository;
        _musicService = musicService;
        _musicCreationService = musicCreationService;
        _batchMatchingService = batchMatchingService;
        _telemetry = telemetry;
        _logger = logger;
        _sessionStore = sessionStore;
    }

    [HttpPost("match")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status410Gone)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<MatchingSessionBatchDto>> MatchMusic([FromBody] MatchQueryDto query)
    {
        try
        {
            var sessionId = query.SessionId ?? _sessionStore.CreateSession();
            if (query.SessionId.HasValue && !_sessionStore.SessionExists(sessionId))
                throw new KeyNotFoundException("Session not found");

            var result = await _batchMatchingService.ProcessBatch(sessionId, query.Fingerprints);

            if (result.Status == MatchingSessionBatchDtoStatus.Failed)
            {
                _telemetry.RecordRequest(HttpOutcomes.Error);
                return StatusCode(
                    StatusCodes.Status410Gone,
                    new { Error = "Matching session is no longer active." });
            }

            if (result.Status == MatchingSessionBatchDtoStatus.Success && result.MatchedMusicId.HasValue)
            {
                var music = await LoadResultMusicAsync(result.MatchedMusicId.Value);
                if (music == null)
                {
                    _telemetry.RecordRequest(HttpOutcomes.OrphanMatch);
                    _logger.LogWarning(
                        "Match found with ID {MatchId}, but no corresponding music found in repository.",
                        result.MatchedMusicId.Value);
                    return UnprocessableEntity(new { Error = "Match found but corresponding music not found." });
                }
                result.Music = music;
                _telemetry.RecordRequest(HttpOutcomes.Success);
            }

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            _telemetry.RecordRequest(HttpOutcomes.Error);
            _logger.LogWarning("Matching failed: {Message}", ex.Message);
            return UnprocessableEntity(new { Error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            _telemetry.RecordRequest(HttpOutcomes.Error);
            _logger.LogWarning("Matching session not found: {Message}", ex.Message);
            return NotFound(new { Error = ex.Message });
        }
        catch (Exception ex)
        {
            _telemetry.RecordRequest(HttpOutcomes.Error);
            _logger.LogError(
                "An error occurred while processing the match request : {Message}",
                ex.Message);
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                "An error occurred while processing the request.");
        }
    }

    private async Task<MusicDto?> LoadResultMusicAsync(int musicId)
    {
        using var phase = _telemetry.TrackPhase(MatchPhases.LoadResultMusic);
        phase.Activity?.SetTag("match.music_id", musicId);

        var music = await _musicRepository.GetByIdReadOnlyAsync(musicId);

        phase.Activity?.SetTag("match.result_found", music != null);
        phase.SetOutcome(music != null ? PhaseOutcomes.Ok : PhaseOutcomes.NotFound);
        return music;
    }

    [HttpPost("match/{sessionId}/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public ActionResult<object> CancelMatchSession(Guid sessionId)
    {
        try
        {
            if (!_sessionStore.CancelSession(sessionId))
            {
                return NotFound(new { error = "Session not found or already ended." });
            }

            return Ok(new
            {
                sessionId,
                status = SessionStatus.Cancelled.ToString().ToLowerInvariant()
            });
        }
        catch (Exception ex)
        {
            _telemetry.RecordRequest(HttpOutcomes.Error);
            _logger.LogError("Error closing session: {Message}", ex.Message);
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                "An error occurred while closing the session.");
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
