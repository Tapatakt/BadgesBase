namespace BadgesBase.Models;

/// <summary>
/// Represents a storage location containing badge files.
/// </summary>
public class BadgeStorage
{
    /// <summary>
    /// Gets the root directory path of the storage.
    /// </summary>
    public string RootPath { get; }

    /// <summary>
    /// Gets the display name of the storage (folder name).
    /// </summary>
    public string Name => System.IO.Path.GetFileName(RootPath);

    /// <summary>
    /// Gets all badge files in the storage (including subdirectories).
    /// </summary>
    public List<Badge> Badges { get; } = [];

    /// <summary>
    /// Gets all subdirectories relative to root.
    /// </summary>
    public List<string> Subdirectories { get; } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="BadgeStorage"/> class.
    /// </summary>
    /// <param name="rootPath">The root directory path.</param>
    public BadgeStorage(string rootPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(rootPath);
        RootPath = rootPath;
    }

    /// <summary>
    /// Refreshes the storage by scanning the directory structure.
    /// </summary>
    public void Refresh()
    {
        Badges.Clear();
        Subdirectories.Clear();

        if (!Directory.Exists(RootPath))
            return;

        // Get all PNG files
        string[] files = Directory.GetFiles(RootPath, "*.png", SearchOption.AllDirectories);
        foreach (string file in files)
        {
            Badge badge = new(file);
            string relativeDir = Path.GetDirectoryName(file) ?? string.Empty;
            if (relativeDir.StartsWith(RootPath, StringComparison.OrdinalIgnoreCase))
                relativeDir = relativeDir[RootPath.Length..].TrimStart(Path.DirectorySeparatorChar);
            badge.RelativePath = string.IsNullOrEmpty(relativeDir)
                ? badge.Name
                : Path.Combine(relativeDir, badge.Name);
            Badges.Add(badge);
        }

        // Get all subdirectories
        string[] dirs = Directory.GetDirectories(RootPath, "*", SearchOption.AllDirectories);
        foreach (string dir in dirs)
        {
            string relative = dir[RootPath.Length..].TrimStart(Path.DirectorySeparatorChar);
            if (!string.IsNullOrEmpty(relative))
                Subdirectories.Add(relative);
        }
    }

    /// <summary>
    /// Gets badges in a specific subdirectory recursively (including all subfolders).
    /// </summary>
    /// <param name="relativePath">The relative path to the subdirectory (empty for root).</param>
    /// <returns>List of badges in the directory and all subdirectories.</returns>
    public List<Badge> GetBadgesInDirectory(string relativePath)
    {
        return Badges
            .Where(b =>
            {
                if (string.IsNullOrEmpty(relativePath))
                    return true; // Root - return all badges

                // Get the directory part of the badge's relative path
                string? badgeDir = Path.GetDirectoryName(b.RelativePath);
                if (badgeDir == null)
                    return false;

                // Check if badge is in the selected folder or any of its subfolders
                return badgeDir.Equals(relativePath, StringComparison.OrdinalIgnoreCase) ||
                       badgeDir.StartsWith(relativePath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
            })
            .ToList();
    }
}
