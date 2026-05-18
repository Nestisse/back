using Dto;
using Dto.Query;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Shared;

namespace StubEntities;

public class StubUserService : IUserService
{
    private const int MaxPageSize = 50;

    public StubUserService(IConfiguration configuration)
    {
        StubUserStore.EnsureInitialized(configuration);
    }

    public Task<PagedResult<UserDto>> GetAllAsync(UserQueryDto query)
    {
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var page = Math.Max(query.Page, 1);

        IEnumerable<StubUserRecord> items = StubUserStore.GetAll();

        if (!string.IsNullOrWhiteSpace(query.Username))
        {
            items = items.Where(u =>
                u.UserName.Contains(query.Username, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query.Email))
        {
            items = items.Where(u =>
                u.Email != null &&
                u.Email.Contains(query.Email, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            items = items.Where(u => u.IsInRole(query.Role));
        }

        items = (query.SortBy?.ToLower()) switch
        {
            "email" => query.Descending
                ? items.OrderByDescending(u => u.Email)
                : items.OrderBy(u => u.Email),
            _ => query.Descending
                ? items.OrderByDescending(u => u.UserName)
                : items.OrderBy(u => u.UserName),
        };

        var totalCount = items.Count();
        var pageItems = items
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapToDto)
            .ToList();

        return Task.FromResult(new PagedResult<UserDto>
        {
            Items = pageItems,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public Task<UserDto?> GetByIdAsync(string id)
    {
        var user = StubUserStore.FindById(id);
        return Task.FromResult(user == null ? null : MapToDto(user));
    }

    public Task<UserUpdateResult> UpdateAsync(string id, UpdateUserDto dto)
    {
        var user = StubUserStore.FindById(id);
        if (user == null)
        {
            return Task.FromResult(UserUpdateResult.Missing());
        }

        if (!string.IsNullOrWhiteSpace(dto.UserName) &&
            StubUserStore.GetAll().Any(u =>
                u.Id != id &&
                string.Equals(u.UserName, dto.UserName, StringComparison.OrdinalIgnoreCase)))
        {
            return Task.FromResult(UserUpdateResult.Failure([
                new IdentityError { Code = "DuplicateUserName", Description = "Username already taken." }
            ]));
        }

        if (!string.IsNullOrWhiteSpace(dto.UserName))
        {
            user.UserName = dto.UserName;
        }

        if (!string.IsNullOrWhiteSpace(dto.Email))
        {
            user.Email = dto.Email;
        }

        return Task.FromResult(UserUpdateResult.Success(MapToDto(user)));
    }

    public Task<bool> DeleteAsync(string id)
    {
        var user = StubUserStore.FindById(id);
        if (user == null)
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(StubUserStore.Remove(user));
    }

    private static UserDto MapToDto(StubUserRecord user) => new()
    {
        Id = user.Id,
        UserName = user.UserName,
        Email = user.Email,
        Roles = user.Roles.OrderBy(r => r).ToList()
    };
}
