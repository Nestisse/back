using Dto.Music;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ArtistController : ControllerBase
{
    private readonly IArtistRepository<ArtistEntity> _artistRepository;

    public ArtistController(IArtistRepository<ArtistEntity> artistRepository)
    {
        _artistRepository = artistRepository;
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpGet("search")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ArtistDto>>> Search(
        [FromQuery] string q,
        [FromQuery] int limit = 15)
    {
        if (limit is < 1 or > 50)
        {
            limit = 15;
        }

        var artists = await _artistRepository.SearchByNameAsync(q ?? string.Empty, limit);
        return Ok(artists.Select(a => new ArtistDto { Id = a.Id, Name = a.Name }).ToList());
    }
}
