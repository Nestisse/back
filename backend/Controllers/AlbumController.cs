using AutoMapper;
using Dto.Music;
using Dto.Music.Requests;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;
using Shared;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AlbumController : ControllerBase
{
    private readonly AlbumService _albumService;
    private readonly IAlbumRepository<AlbumEntity> _albumEntityRepository;
    private readonly IArtistRepository<ArtistEntity> _artistRepository;
    private readonly IMapper _mapper;

    public AlbumController(
        AlbumService albumService,
        IAlbumRepository<AlbumEntity> albumEntityRepository,
        IArtistRepository<ArtistEntity> artistRepository,
        IMapper mapper)
    {
        _albumService = albumService;
        _albumEntityRepository = albumEntityRepository;
        _artistRepository = artistRepository;
        _mapper = mapper;
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<AlbumListPageDto>> ListAlbums(
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        [FromQuery] string? q,
        [FromQuery] string? sortBy,
        [FromQuery] string? sortDir)
    {
        var query = AlbumCatalogQuery.FromRequest(page, pageSize, q, sortBy, sortDir);
        return Ok(await _albumService.ListPageAsync(query));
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

    [Authorize(Policy = "AdminOnly")]
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AlbumWithMusicsDto>> GetAlbumById(int id)
    {
        var album = await _albumService.GetByIdWithMusics(id);
        if (album == null)
        {
            return NotFound();
        }

        return Ok(album);
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPatch("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AlbumWithMusicsDto>> UpdateAlbum(int id, [FromBody] AlbumUpdateRequest request)
    {
        try
        {
            var updated = await _albumService.UpdateAsync(id, request);
            return updated == null ? NotFound() : Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { Error = ex.Message });
        }
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpDelete("bulk")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AlbumBulkDeleteResponse>> DeleteAlbumsBulk(
        [FromBody] AlbumBulkDeleteRequest request)
    {
        if (request.Ids.Count == 0)
        {
            return BadRequest(new { Error = "At least one album id is required." });
        }

        var result = await _albumService.DeleteManyAsync(request.Ids);
        return Ok(new AlbumBulkDeleteResponse
        {
            DeletedCount = result.DeletedIds.Count,
            NotFoundIds = result.NotFoundIds.ToList(),
        });
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAlbum(int id)
    {
        var deleted = await _albumService.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
