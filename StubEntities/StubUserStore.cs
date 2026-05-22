using Microsoft.Extensions.Configuration;
using Shared;

namespace StubEntities;

internal sealed class StubUserRecord
{
    public required string Id { get; init; }
    public required string UserName { get; set; }
    public string? Email { get; set; }
    public required string Password { get; init; }
    public HashSet<string> Roles { get; } = [];

    public bool IsInRole(string role) =>
        Roles.Contains(role, StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// In-memory users for stub mode. Admin credentials default from <c>Admin:*</c> config or hardcoded fallbacks.
/// </summary>
internal static class StubUserStore
{
    private static readonly object Gate = new();
    private static List<StubUserRecord> _users = [];
    private static bool _initialized;

    public static void EnsureInitialized(IConfiguration configuration)
    {
        if (_initialized)
        {
            return;
        }

        lock (Gate)
        {
            if (_initialized)
            {
                return;
            }

            var adminUsername = configuration["Admin:Username"] ?? "robot_account";
            var adminPassword = configuration["Admin:Password"] ?? "Robot_password1234";
            var adminEmail = configuration["Admin:Email"] ?? "robot.account@dev.com";

            var admin = new StubUserRecord
            {
                Id = "stub-admin",
                UserName = adminUsername,
                Email = adminEmail,
                Password = adminPassword
            };
            admin.Roles.Add(Role.Admin.ToString());
            admin.Roles.Add(Role.User.ToString());

            var demo = new StubUserRecord
            {
                Id = "stub-user",
                UserName = "demo_user",
                Email = "demo@stub.local",
                Password = "Demo_password1"
            };
            demo.Roles.Add(Role.User.ToString());

            _users = [admin, demo];

            _initialized = true;
        }
    }

    public static IReadOnlyList<StubUserRecord> GetAll()
    {
        lock (Gate)
        {
            return _users.ToList();
        }
    }

    public static StubUserRecord? FindByUsername(string username)
    {
        lock (Gate)
        {
            return _users.FirstOrDefault(u =>
                string.Equals(u.UserName, username, StringComparison.OrdinalIgnoreCase));
        }
    }

    public static StubUserRecord? FindById(string id)
    {
        lock (Gate)
        {
            return _users.FirstOrDefault(u => u.Id == id);
        }
    }

    public static bool UsernameExists(string username)
    {
        lock (Gate)
        {
            return _users.Any(u =>
                string.Equals(u.UserName, username, StringComparison.OrdinalIgnoreCase));
        }
    }

    public static StubUserRecord Add(string username, string email, string password, params string[] roles)
    {
        lock (Gate)
        {
            var user = new StubUserRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                UserName = username,
                Email = email,
                Password = password,
                Roles = { }
            };

            foreach (var role in roles)
            {
                user.Roles.Add(role);
            }

            _users.Add(user);
            return user;
        }
    }

    public static bool TryAddRole(StubUserRecord user, string role)
    {
        lock (Gate)
        {
            return user.Roles.Add(role);
        }
    }

    public static bool Remove(StubUserRecord user)
    {
        lock (Gate)
        {
            return _users.Remove(user);
        }
    }
}
