namespace BadgesBase.Utils;

/// <summary>
/// Utility methods for path operations.
/// </summary>
public static class PathUtils
{
    /// <summary>
    /// Makes a path relative to a base path.
    /// </summary>
    /// <param name="fullPath">The full path.</param>
    /// <param name="basePath">The base path.</param>
    /// <returns>The relative path.</returns>
    public static string MakeRelative(string fullPath, string basePath)
    {
        ArgumentException.ThrowIfNullOrEmpty(fullPath);
        ArgumentException.ThrowIfNullOrEmpty(basePath);

        if (!basePath.EndsWith(Path.DirectorySeparatorChar.ToString()))
            basePath += Path.DirectorySeparatorChar;

        if (fullPath.StartsWith(basePath, StringComparison.OrdinalIgnoreCase))
            return fullPath[basePath.Length..];

        return fullPath;
    }

    /// <summary>
    /// Gets a unique file path by appending a counter if needed.
    /// </summary>
    /// <param name="directory">The target directory.</param>
    /// <param name="fileName">The desired file name.</param>
    /// <returns>A unique file path.</returns>
    public static string GetUniquePath(string directory, string fileName)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);
        ArgumentException.ThrowIfNullOrEmpty(fileName);

        string fullPath = Path.Combine(directory, fileName);
        if (!File.Exists(fullPath))
            return fullPath;

        string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
        string extension = Path.GetExtension(fileName);
        int counter = 1;

        do
        {
            string newName = $"{nameWithoutExt}_{counter}{extension}";
            fullPath = Path.Combine(directory, newName);
            counter++;
        } while (File.Exists(fullPath));

        return fullPath;
    }

    /// <summary>
    /// Sanitizes a file name by removing invalid characters.
    /// </summary>
    /// <param name="fileName">The file name to sanitize.</param>
    /// <returns>The sanitized file name.</returns>
    public static string SanitizeFileName(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return "unnamed";

        char[] invalidChars = Path.GetInvalidFileNameChars();
        string sanitized = new([.. fileName.Select(c => invalidChars.Contains(c) ? '_' : c)]);
        return sanitized.Trim();
    }
}
