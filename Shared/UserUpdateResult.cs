using Dto;
using Microsoft.AspNetCore.Identity;

namespace Shared;

public sealed class UserUpdateResult
{
    public UserDto? User { get; init; }
    public IEnumerable<IdentityError>? Errors { get; init; }
    public bool NotFound { get; init; }

    public bool Succeeded => User != null;

    public static UserUpdateResult Success(UserDto user) => new() { User = user };

    public static UserUpdateResult Failure(IEnumerable<IdentityError> errors) => new() { Errors = errors };

    public static UserUpdateResult Missing() => new() { NotFound = true };
}
