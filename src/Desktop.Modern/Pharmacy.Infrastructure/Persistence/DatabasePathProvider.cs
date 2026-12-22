namespace Pharmacy.Infrastructure.Persistence;

/// <summary>
/// Resolves the local SQLite database path under %LOCALAPPDATA%\PharmacyManagementSystem\pharmacy.db.
/// </summary>
public static class DatabasePathProvider
{
    public const string ApplicationFolderName = "PharmacyManagementSystem";
    public const string DatabaseFileName = "pharmacy.db";

    public static string GetDatabaseDirectory()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            localAppData = AppContext.BaseDirectory;
        }

        var directory = Path.Combine(localAppData, ApplicationFolderName);
        Directory.CreateDirectory(directory);
        return directory;
    }

    public static string GetDatabasePath(string? overridePath = null)
    {
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            var parentDir = Path.GetDirectoryName(overridePath);
            if (!string.IsNullOrWhiteSpace(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            return overridePath;
        }

        return Path.Combine(GetDatabaseDirectory(), DatabaseFileName);
    }

    public static string BuildSqliteConnectionString(string? overridePath = null)
    {
        var dbPath = GetDatabasePath(overridePath);
        return $"Data Source={dbPath};Foreign Keys=True;";
    }
}
