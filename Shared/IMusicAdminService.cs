using Dto.Music;
using Dto.Query;

namespace Shared;

public interface IMusicAdminService
{
    Task<PagedResult<MusicDto>> GetAllAsync(MusicQueryDto query);
    Task<bool> DeleteAsync(int id);
}
