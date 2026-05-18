using AutoMapper;
using Dto.Music;
using Dto.Query;
using Entities;
using Shared;
using Microsoft.EntityFrameworkCore;

namespace Services;

public class MusicAdminService : PaginatedService<MusicEntity, MusicDto, MusicQueryDto>, IMusicAdminService
{
    private readonly AppDB _db;
    private readonly IMusicPersistenceRepository<MusicEntity> _musicRepository;
    private readonly IMapper _mapper;

    public MusicAdminService(
        AppDB db,
        IMusicPersistenceRepository<MusicEntity> musicRepository,
        IMapper mapper)
    {
        _db = db;
        _musicRepository = musicRepository;
        _mapper = mapper;
    }

    protected override IQueryable<MusicEntity> GetBaseQuery()
    {
        return _db.Musics
            .Include(m => m.Album)
            .ThenInclude(a => a!.Artist)
            .Include(m => m.FeaturingArtists);
    }

    protected override IQueryable<MusicEntity> ApplyFilters(IQueryable<MusicEntity> query, MusicQueryDto filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Title))
        {
            var pattern = $"%{filter.Title}%";
            query = query.Where(m => EF.Functions.ILike(m.Title, pattern));
        }

        if (filter.AlbumId is int albumId)
        {
            query = query.Where(m => m.AlbumId == albumId);
        }

        return query;
    }

    protected override IQueryable<MusicEntity> ApplySorting(IQueryable<MusicEntity> query, MusicQueryDto filter)
    {
        return filter.SortBy?.ToLower() switch
        {
            "duration" => filter.Descending
                ? query.OrderByDescending(m => m.Duration)
                : query.OrderBy(m => m.Duration),
            "album" => filter.Descending
                ? query.OrderByDescending(m => m.Album!.Title)
                : query.OrderBy(m => m.Album!.Title),
            _ => filter.Descending
                ? query.OrderByDescending(m => m.Title)
                : query.OrderBy(m => m.Title),
        };
    }

    protected override Task<MusicDto> MapToDtoAsync(MusicEntity entity) =>
        Task.FromResult(_mapper.Map<MusicDto>(entity));

    public Task<bool> DeleteAsync(int id) => _musicRepository.DeleteAsync(id);
}
