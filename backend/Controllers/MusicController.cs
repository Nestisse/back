using Dto;
using Dto.Query;
using Microsoft.AspNetCore.Mvc;
using Shared;



namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MusicController : ControllerBase
{
    private readonly ILogger<MusicController> _logger;
    private readonly IMusicRepository<MusicDto> _musicRepository;
    private readonly IMatcher<MatchQueryDto> _matcher;

    public MusicController(IMusicRepository<MusicDto> musicRepository, IMatcher<MatchQueryDto> matcher, ILogger<MusicController> logger)
    {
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
}