namespace BadgesBase.Models;

/// <summary>
/// Settings for extracting badges from PNG files.
/// </summary>
public class ExtractionSettings
{
    /// <summary>
    /// Gets or sets the white color threshold (0-255).
    /// Pixels with all RGB components above this value are considered white.
    /// </summary>
    public int WhiteThreshold { get; set; } = 250;

    /// <summary>
    /// Gets or sets the minimum region size in pixels.
    /// Regions smaller than this will be filtered out.
    /// </summary>
    public int MinRegionSize { get; set; } = 100;

    /// <summary>
    /// Validates the settings.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when settings are invalid.</exception>
    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(WhiteThreshold, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(WhiteThreshold, 255);
        ArgumentOutOfRangeException.ThrowIfLessThan(MinRegionSize, 1);
    }
}
