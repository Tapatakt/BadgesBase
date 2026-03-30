namespace BadgesBase.Models;

/// <summary>
/// Settings for generating print templates.
/// </summary>
public class PrintSettings
{
    /// <summary>
    /// Gets or sets a value indicating whether to use millimeters (true) or pixels (false).
    /// </summary>
    public bool UseMillimeters { get; set; } = true;

    /// <summary>
    /// Gets or sets the DPI resolution (used when UseMillimeters is true).
    /// </summary>
    public int Dpi { get; set; } = 300;

    /// <summary>
    /// Gets or sets the template width (in mm or pixels depending on UseMillimeters).
    /// </summary>
    public int TemplateWidth { get; set; } = 210;

    /// <summary>
    /// Gets or sets the template height (in mm or pixels depending on UseMillimeters).
    /// </summary>
    public int TemplateHeight { get; set; } = 297;

    /// <summary>
    /// Gets or sets the left margin (in mm or pixels depending on UseMillimeters).
    /// </summary>
    public int MarginLeft { get; set; } = 10;

    /// <summary>
    /// Gets or sets the top margin (in mm or pixels depending on UseMillimeters).
    /// </summary>
    public int MarginTop { get; set; } = 10;

    /// <summary>
    /// Gets or sets the horizontal gap between badges (in mm or pixels depending on UseMillimeters).
    /// </summary>
    public int GapX { get; set; } = 5;

    /// <summary>
    /// Gets or sets the vertical gap between badges (in mm or pixels depending on UseMillimeters).
    /// </summary>
    public int GapY { get; set; } = 5;

    /// <summary>
    /// Validates the settings.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when settings are invalid.</exception>
    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(Dpi, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(TemplateWidth, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(TemplateHeight, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(MarginLeft);
        ArgumentOutOfRangeException.ThrowIfNegative(MarginTop);
        ArgumentOutOfRangeException.ThrowIfNegative(GapX);
        ArgumentOutOfRangeException.ThrowIfNegative(GapY);

        int minDimension = UseMillimeters ? 10 : 50;
        if (TemplateWidth < minDimension || TemplateHeight < minDimension)
            throw new ArgumentOutOfRangeException("Template dimensions are too small");
    }

    /// <summary>
    /// Converts millimeters to pixels.
    /// </summary>
    /// <param name="mm">Value in millimeters.</param>
    /// <returns>Value in pixels.</returns>
    public int MillimetersToPixels(int mm) => (int)(mm * Dpi / 25.4);

    /// <summary>
    /// Converts pixels to millimeters.
    /// </summary>
    /// <param name="pixels">Value in pixels.</param>
    /// <returns>Value in millimeters.</returns>
    public int PixelsToMillimeters(int pixels) => (int)(pixels * 25.4 / Dpi);

    /// <summary>
    /// Gets the template width in pixels.
    /// </summary>
    /// <returns>Width in pixels.</returns>
    public int GetTemplateWidthPixels() => UseMillimeters ? MillimetersToPixels(TemplateWidth) : TemplateWidth;

    /// <summary>
    /// Gets the template height in pixels.
    /// </summary>
    /// <returns>Height in pixels.</returns>
    public int GetTemplateHeightPixels() => UseMillimeters ? MillimetersToPixels(TemplateHeight) : TemplateHeight;

    /// <summary>
    /// Gets the left margin in pixels.
    /// </summary>
    /// <returns>Left margin in pixels.</returns>
    public int GetMarginLeftPixels() => UseMillimeters ? MillimetersToPixels(MarginLeft) : MarginLeft;

    /// <summary>
    /// Gets the top margin in pixels.
    /// </summary>
    /// <returns>Top margin in pixels.</returns>
    public int GetMarginTopPixels() => UseMillimeters ? MillimetersToPixels(MarginTop) : MarginTop;

    /// <summary>
    /// Gets the horizontal gap in pixels.
    /// </summary>
    /// <returns>Horizontal gap in pixels.</returns>
    public int GetGapXPixels() => UseMillimeters ? MillimetersToPixels(GapX) : GapX;

    /// <summary>
    /// Gets the vertical gap in pixels.
    /// </summary>
    /// <returns>Vertical gap in pixels.</returns>
    public int GetGapYPixels() => UseMillimeters ? MillimetersToPixels(GapY) : GapY;
}
