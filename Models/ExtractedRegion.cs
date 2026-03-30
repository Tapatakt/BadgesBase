namespace BadgesBase.Models;

/// <summary>
/// Represents an extracted region (potential badge) from a source image.
/// </summary>
public class ExtractedRegion
{
    /// <summary>
    /// Gets the extracted image.
    /// </summary>
    public Bitmap Image { get; }

    /// <summary>
    /// Gets the width of the region.
    /// </summary>
    public int Width => Image.Width;

    /// <summary>
    /// Gets the height of the region.
    /// </summary>
    public int Height => Image.Height;

    /// <summary>
    /// Gets or sets the pixel count of the region.
    /// </summary>
    public int PixelCount { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this region is selected for import.
    /// </summary>
    public bool IsSelected { get; set; } = false;

    /// <summary>
    /// Gets or sets the name for the imported badge.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExtractedRegion"/> class.
    /// </summary>
    /// <param name="image">The extracted image.</param>
    public ExtractedRegion(Bitmap image)
    {
        ArgumentNullException.ThrowIfNull(image);
        Image = image;
    }

    /// <summary>
    /// Disposes the underlying image.
    /// </summary>
    public void Dispose() => Image.Dispose();
}
