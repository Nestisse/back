using Microsoft.EntityFrameworkCore;

namespace Repositories;

internal static class DbUniqueViolation
{
    internal static bool Is(DbUpdateException ex)
    {
        for (var inner = ex.InnerException; inner != null; inner = inner.InnerException)
        {
            if (inner.GetType().Name == "PostgresException" &&
                inner.GetType().GetProperty("SqlState")?.GetValue(inner) is "23505")
            {
                return true;
            }

            if (inner.Message.Contains(
                    "UNIQUE constraint failed",
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
