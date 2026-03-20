namespace StubEntities;

internal static class StubCsvPathResolver
{
    public static string ResolveCsvPath(string folder, string fileName)
    {
        var relativePath = Path.Combine("Data", folder, fileName);
        var fromBaseDirectory = Path.Combine(AppContext.BaseDirectory, relativePath);
        if (File.Exists(fromBaseDirectory))
        {
            return fromBaseDirectory;
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var fromWorkspaceRoot = Path.Combine(directory.FullName, "StubEntities", relativePath);
            if (File.Exists(fromWorkspaceRoot))
            {
                return fromWorkspaceRoot;
            }

            directory = directory.Parent;
        }

        return fromBaseDirectory;
    }

    public static string ResolveCsvDirectory(string folder)
    {
        var relativePath = Path.Combine("Data", folder);
        var fromBaseDirectory = Path.Combine(AppContext.BaseDirectory, relativePath);
        if (Directory.Exists(fromBaseDirectory))
        {
            return fromBaseDirectory;
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var fromWorkspaceRoot = Path.Combine(directory.FullName, "StubEntities", relativePath);
            if (Directory.Exists(fromWorkspaceRoot))
            {
                return fromWorkspaceRoot;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException($"Unable to find the CSV directory: {fromBaseDirectory}");
    }
}