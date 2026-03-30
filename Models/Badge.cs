namespace BadgesBase.Models;

/// <summary>
/// Represents a badge image file in the storage.
/// </summary>
public class Badge
{
    /// <summary>
    /// Gets the full file path.
    /// </summary>
    public string FilePath { get; }

    /// <summary>
    /// Gets the file name without extension.
    /// </summary>
    public string Name => System.IO.Path.GetFileNameWithoutExtension(FilePath);

    /// <summary>
    /// Gets the file extension.
    /// </summary>
    public string Extension => System.IO.Path.GetExtension(FilePath);

    /// <summary>
    /// Gets the full directory path.
    /// </summary>
    public string Directory => System.IO.Path.GetDirectoryName(FilePath) ?? string.Empty;

    /// <summary>
    /// Gets the relative path from storage root.
    /// </summary>
    public string RelativePath { get; set; } = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="Badge"/> class.
    /// </summary>
    /// <param name="filePath">The full path to the badge file.</param>
    public Badge(string filePath)
    {
        ArgumentException.ThrowIfNullOrEmpty(filePath);
        FilePath = filePath;
    }
}
