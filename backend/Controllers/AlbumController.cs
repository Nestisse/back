using AutoMapper;
using Dto.Music;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AlbumController : ControllerBase
{
    private readonly IAlbumRepository<AlbumEntity, AlbumWithMusicsDto> _albumRepository;
    private readonly IAlbumRepository<AlbumEntity> _albumEntityRepository;
    private readonly IArtistRepository<ArtistEntity> _artistRepository;
    private readonly IMapper _mapper;

    public AlbumController(
        IAlbumRepository<AlbumEntity, AlbumWithMusicsDto> albumRepository,
        IAlbumRepository<AlbumEntity> albumEntityRepository,
        IArtistRepository<ArtistEntity> artistRepository,
        IMapper mapper)
    {
        _albumRepository = albumRepository;
        _albumEntityRepository = albumEntityRepository;
        _artistRepository = artistRepository;
        _mapper = mapper;
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpGet("resolve")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AlbumDto>> Resolve(
        [FromQuery] string artist,
        [FromQuery] string album)
    {
        if (string.IsNullOrWhiteSpace(artist) || string.IsNullOrWhiteSpace(album))
        {
            return BadRequest(new { Error = "Artist and album title are required." });
        }

        var artistEntity = await _artistRepository.GetByNameAsync(artist.Trim());
        if (artistEntity == null)
        {
            return NotFound();
        }

        var albumEntity = await _albumEntityRepository.GetByTitleAndArtistAsync(
            album.Trim(),
            artistEntity.Id);

        if (albumEntity == null)
        {
            return NotFound();
        }

        return Ok(_mapper.Map<AlbumDto>(albumEntity));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AlbumWithMusicsDto?>> GetAlbumById(int id)
    {
        var album = await _albumRepository.GetByIdWithMusics(id);
        if (album == null)
        {
            return NotFound();
        }

        return Ok(album);
    }
}
