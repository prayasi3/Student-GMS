namespace Milestone1.Data;

/// <summary>All file locations in one place. The root folder is injected.</summary>
public sealed class AppPaths
{
    public AppPaths(string rootFolder)
    {
        DatabaseFile = Path.Combine(rootFolder, "student-grades.db3");
        PhotoFolder = Path.Combine(rootFolder, "photos");
        LogFile = Path.Combine(rootFolder, "app.log");

        Directory.CreateDirectory(PhotoFolder);
    }

    public string DatabaseFile { get; }

    public string PhotoFolder { get; }

    public string LogFile { get; }
}