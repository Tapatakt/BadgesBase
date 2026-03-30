namespace BadgesBase.Models;

/// <summary>
/// Application configuration model.
/// </summary>
public class AppConfig
{
    /// <summary>
    /// Gets or sets the last opened storage path.
    /// </summary>
    public string LastOpenedPath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the list of known storage paths.
    /// </summary>
    public List<string> KnownStorages { get; set; } = [];

    /// <summary>
    /// Gets or sets the extraction settings.
    /// </summary>
    public ExtractionSettings ExtractionSettings { get; set; } = new();

    /// <summary>
    /// Gets or sets the print settings.
    /// </summary>
    public PrintSettings PrintSettings { get; set; } = new();
}
