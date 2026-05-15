using Dto.Music;
using Entities;
using Microsoft.AspNetCore.Mvc;
using Shared;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AlbumController : ControllerBase
{
    private readonly IAlbumRepository<AlbumEntity, AlbumWithMusicsDto> _albumRepository;

    public AlbumController(IAlbumRepository<AlbumEntity, AlbumWithMusicsDto> albumRepository)
    {
        _albumRepository = albumRepository;
    }

    [HttpGet("{id}")]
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

