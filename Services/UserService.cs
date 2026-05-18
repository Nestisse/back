using Dto;
using Dto.Query;
using Entities;
using Shared;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Services;

public class UserService : PaginatedService<IdentityUser, UserDto, UserQueryDto>, IUserService
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly AppDB _db;

    public UserService(UserManager<IdentityUser> userManager, AppDB db)
    {
        _userManager = userManager;
        _db = db;
    }

    protected override IQueryable<IdentityUser> GetBaseQuery() => _userManager.Users;

    protected override IQueryable<IdentityUser> ApplyFilters(IQueryable<IdentityUser> query, UserQueryDto filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Username))
        {
            var pattern = $"%{filter.Username}%";
            query = query.Where(u => u.UserName != null && EF.Functions.ILike(u.UserName, pattern));
        }

        if (!string.IsNullOrWhiteSpace(filter.Email))
        {
            var pattern = $"%{filter.Email}%";
            query = query.Where(u => u.Email != null && EF.Functions.ILike(u.Email, pattern));
        }

        if (!string.IsNullOrWhiteSpace(filter.Role))
        {
            query = FilterByRole(query, filter.Role);
        }

        return query;
    }

    protected override IQueryable<IdentityUser> ApplySorting(IQueryable<IdentityUser> query, UserQueryDto filter)
    {
        return filter.SortBy?.ToLower() switch
        {
            "email" => filter.Descending
                ? query.OrderByDescending(u => u.Email)
                : query.OrderBy(u => u.Email),
            _ => filter.Descending
                ? query.OrderByDescending(u => u.UserName)
                : query.OrderBy(u => u.UserName),
        };
    }

    protected override Task<UserDto> MapToDtoAsync(IdentityUser entity) =>
        throw new NotSupportedException("Use MapEntitiesToDtosAsync for batch role mapping.");

    protected override async Task<List<UserDto>> MapEntitiesToDtosAsync(List<IdentityUser> entities)
    {
        if (entities.Count == 0)
        {
            return [];
        }

        var userIds = entities.Select(u => u.Id).ToList();

        var rolesByUser = await _db.Set<IdentityUserRole<string>>()
            .Where(ur => userIds.Contains(ur.UserId))
            .Join(
                _db.Set<IdentityRole>(),
                ur => ur.RoleId,
                r => r.Id,
                (ur, r) => new { ur.UserId, RoleName = r.Name })
            .GroupBy(x => x.UserId)
            .ToDictionaryAsync(
                g => g.Key,
                g => g.Select(x => x.RoleName!).Where(name => name != null).ToList());

        return entities.Select(u => new UserDto
        {
            Id = u.Id,
            UserName = u.UserName!,
            Email = u.Email,
            Roles = rolesByUser.GetValueOrDefault(u.Id, [])
        }).ToList();
    }

    public async Task<UserDto?> GetByIdAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return new UserDto
        {
            Id = user.Id,
            UserName = user.UserName!,
            Email = user.Email,
            Roles = roles.ToList()
        };
    }

    public async Task<UserUpdateResult> UpdateAsync(string id, UpdateUserDto dto)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return UserUpdateResult.Missing();
        }

        if (!string.IsNullOrWhiteSpace(dto.UserName))
        {
            var result = await _userManager.SetUserNameAsync(user, dto.UserName);
            if (!result.Succeeded)
            {
                return UserUpdateResult.Failure(result.Errors);
            }
        }

        if (!string.IsNullOrWhiteSpace(dto.Email))
        {
            var result = await _userManager.SetEmailAsync(user, dto.Email);
            if (!result.Succeeded)
            {
                return UserUpdateResult.Failure(result.Errors);
            }
        }

        return UserUpdateResult.Success(await GetByIdAsync(id) ?? new UserDto
        {
            Id = user.Id,
            UserName = user.UserName!,
            Email = user.Email,
            Roles = []
        });
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return false;
        }

        var result = await _userManager.DeleteAsync(user);
        return result.Succeeded;
    }

    private IQueryable<IdentityUser> FilterByRole(IQueryable<IdentityUser> query, string roleName)
    {
        var normalizedRole = roleName.ToUpperInvariant();

        var userIdsInRole = _db.Set<IdentityUserRole<string>>()
            .Join(
                _db.Set<IdentityRole>(),
                ur => ur.RoleId,
                r => r.Id,
                (ur, r) => new { ur.UserId, r.NormalizedName })
            .Where(x => x.NormalizedName == normalizedRole)
            .Select(x => x.UserId);

        return query.Where(u => userIdsInRole.Contains(u.Id));
    }
}
