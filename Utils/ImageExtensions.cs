using System.Drawing.Imaging;

namespace BadgesBase.Utils;

/// <summary>
/// Extension methods for image operations.
/// </summary>
public static class ImageExtensions
{
    /// <summary>
    /// Creates a resized copy of the image.
    /// </summary>
    /// <param name="source">The source image.</param>
    /// <param name="width">The target width.</param>
    /// <param name="height">The target height.</param>
    /// <returns>The resized image.</returns>
    public static Bitmap ResizeTo(this Image source, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

        Bitmap result = new(width, height, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(result))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(source, 0, 0, width, height);
        }

        return result;
    }

    /// <summary>
    /// Creates a copy of the image with the specified maximum dimension.
    /// </summary>
    /// <param name="source">The source image.</param>
    /// <param name="maxSize">The maximum width or height.</param>
    /// <returns>The resized image.</returns>
    public static Bitmap ResizeToMax(this Image source, int maxSize)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSize, 1);

        float ratio = Math.Min((float)maxSize / source.Width, (float)maxSize / source.Height);
        int newWidth = Math.Max(1, (int)(source.Width * ratio));
        int newHeight = Math.Max(1, (int)(source.Height * ratio));

        return source.ResizeTo(newWidth, newHeight);
    }
}
