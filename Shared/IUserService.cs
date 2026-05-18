using Dto;
using Dto.Query;

namespace Shared;

public interface IUserService
{
    Task<PagedResult<UserDto>> GetAllAsync(UserQueryDto query);
    Task<UserDto?> GetByIdAsync(string id);
    Task<UserUpdateResult> UpdateAsync(string id, UpdateUserDto dto);
    Task<bool> DeleteAsync(string id);
}
