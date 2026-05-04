using Dto;
using Dto.Query;
using Microsoft.AspNetCore.Mvc;
using Services;
using Shared;



namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MusicController : ControllerBase
{
    private readonly MusicService _musicService;
    private readonly ILogger<MusicController> _logger;
    private readonly IMusicRepository<MusicDto> _musicRepository;
    private readonly IMatcher<MatchQueryDto> _matcher;

    public MusicController(MusicService musicService, IMusicRepository<MusicDto> musicRepository, IMatcher<MatchQueryDto> matcher, ILogger<MusicController> logger)
    {
        _musicService = musicService;
        _musicRepository = musicRepository;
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

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<MusicDto?>> InsertMusic([FromBody] MusicDto music)
    {
        var insertedMusic = await _musicRepository.Insert(music);
        return Ok(insertedMusic);
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadMusic([FromBody] MusicUploadDto request)
    {
        // Validations préliminaires
        if (request.Music == null ||
            string.IsNullOrEmpty(request.Music.Title) ||
            request.Music.Album == null ||
            request.Music.Album.MainArtist == null ||
            string.IsNullOrEmpty(request.Music.Album.MainArtist.Name))
        {
            return BadRequest(new { Error = "Music title and main artist name from the album are required." });
        }

        if (request.Fingerprints == null || !request.Fingerprints.Any())
        {
            return BadRequest(new { Error = "At least one fingerprint is required." });
        }

        try
        {
            var createdMusic = await _musicService.AddMusicWithFingerprintsAsync(request);

            return Ok(new
            {
                Message = "Music added successfully",
                Id = createdMusic.Id,
                Title = createdMusic.Title,
                Artist = request.Music.Album.MainArtist.Name,
                Album = request.Music.Album?.Title ?? "Single"
            });
        }
        catch (ArgumentException ex)
        {
            // Exception en cas de données (liste de fingerprints vide par exemple)
            _logger.LogWarning("Invalid request data: {Message}", ex.Message);
            return BadRequest(new { Error = "Invalid input data", Details = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            // Exception en cas d'erreur de logique métier
            _logger.LogError(ex, "Business logic or insertion error: {Message}", ex.Message);
            return StatusCode(500, new { Error = "Processing error", Details = ex.Message });
        }
        catch (Exception ex)
        {
            // Exception en cas d'erreur sur la base de données
            var detailedError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            _logger.LogError(ex, "CRITICAL SYSTEM ERROR: {DetailedError}", detailedError);

            return StatusCode(500, new
            {
                Error = "An unexpected database or system error occurred",
                Type = ex.GetType().Name
            });
        }
    }
}