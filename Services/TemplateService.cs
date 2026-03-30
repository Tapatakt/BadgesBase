using BadgesBase.Models;
using System.Drawing.Imaging;

namespace BadgesBase.Services;

/// <summary>
/// Service for generating print templates.
/// </summary>
public class TemplateService
{
    private readonly ConfigurationService _configService;

    /// <summary>
    /// Initializes a new instance of the <see cref="TemplateService"/> class.
    /// </summary>
    /// <param name="configService">The configuration service.</param>
    public TemplateService(ConfigurationService configService)
    {
        ArgumentNullException.ThrowIfNull(configService);
        _configService = configService;
    }

    /// <summary>
    /// Calculates the grid layout for badges.
    /// </summary>
    /// <param name="badgeSize">The size of each badge (assumed square).</param>
    /// <returns>The grid layout information.</returns>
    public GridLayout CalculateGrid(int badgeSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(badgeSize, 1);

        PrintSettings settings = _configService.GetPrintSettings();
        settings.Validate();

        int templateWidth = settings.GetTemplateWidthPixels();
        int templateHeight = settings.GetTemplateHeightPixels();
        int marginLeft = settings.GetMarginLeftPixels();
        int marginTop = settings.GetMarginTopPixels();
        int gapX = settings.GetGapXPixels();
        int gapY = settings.GetGapYPixels();

        int availableWidth = templateWidth - marginLeft - marginLeft;
        int availableHeight = templateHeight - marginTop - marginTop;

        // Calculate how many badges fit with fixed gaps
        int cols = 1;
        if (availableWidth >= badgeSize)
            cols = 1 + (availableWidth - badgeSize) / (badgeSize + gapX);

        int rows = 1;
        if (availableHeight >= badgeSize)
            rows = 1 + (availableHeight - badgeSize) / (badgeSize + gapY);

        // Use fixed gaps from settings, remaining space stays at bottom/right
        return new GridLayout
        {
            Columns = cols,
            Rows = rows,
            BadgeSize = badgeSize,
            MarginLeft = marginLeft,
            MarginTop = marginTop,
            GapX = gapX,
            GapY = gapY,
            ExtraGapX = 0,
            ExtraGapY = 0,
            TemplateWidth = templateWidth,
            TemplateHeight = templateHeight
        };
    }

    /// <summary>
    /// Generates a print template with the specified badges.
    /// </summary>
    /// <param name="badges">The list of badge images to include.</param>
    /// <returns>The generated template image.</returns>
    public Bitmap GenerateTemplate(List<Bitmap> badges)
    {
        ArgumentNullException.ThrowIfNull(badges);

        if (badges.Count == 0)
            throw new ArgumentException("At least one badge is required", nameof(badges));

        // Find max badge size for uniform grid
        int maxBadgeSize = badges.Max(b => Math.Max(b.Width, b.Height));
        GridLayout grid = CalculateGrid(maxBadgeSize);

        Bitmap template = new(grid.TemplateWidth, grid.TemplateHeight, PixelFormat.Format24bppRgb);

        using (Graphics g = Graphics.FromImage(template))
        {
            // White background
            g.Clear(Color.White);

            // Draw badges
            int badgeIndex = 0;
            for (int row = 0; row < grid.Rows && badgeIndex < badges.Count; row++)
            {
                for (int col = 0; col < grid.Columns && badgeIndex < badges.Count; col++)
                {
                    int x = grid.MarginLeft + col * (grid.BadgeSize + grid.GapX) + Math.Min(col, grid.ExtraGapX);
                    int y = grid.MarginTop + row * (grid.BadgeSize + grid.GapY) + Math.Min(row, grid.ExtraGapY);

                    Bitmap badge = badges[badgeIndex];

                    // Center the badge in its cell
                    int offsetX = (grid.BadgeSize - badge.Width) / 2;
                    int offsetY = (grid.BadgeSize - badge.Height) / 2;

                    g.DrawImage(badge, x + offsetX, y + offsetY);

                    badgeIndex++;
                }
            }
        }

        return template;
    }

    /// <summary>
    /// Saves the template to a file.
    /// </summary>
    /// <param name="template">The template image.</param>
    /// <param name="filePath">The output file path.</param>
    public void SaveTemplate(Bitmap template, string filePath)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentException.ThrowIfNullOrEmpty(filePath);

        template.Save(filePath, ImageFormat.Png);
    }
}

/// <summary>
/// Represents the grid layout for badge placement.
/// </summary>
public class GridLayout
{
    /// <summary>
    /// Gets the number of columns.
    /// </summary>
    public int Columns { get; set; }

    /// <summary>
    /// Gets the number of rows.
    /// </summary>
    public int Rows { get; set; }

    /// <summary>
    /// Gets the badge size in pixels.
    /// </summary>
    public int BadgeSize { get; set; }

    /// <summary>
    /// Gets the left margin in pixels.
    /// </summary>
    public int MarginLeft { get; set; }

    /// <summary>
    /// Gets the top margin in pixels.
    /// </summary>
    public int MarginTop { get; set; }

    /// <summary>
    /// Gets the horizontal gap between badges in pixels.
    /// </summary>
    public int GapX { get; set; }

    /// <summary>
    /// Gets the vertical gap between badges in pixels.
    /// </summary>
    public int GapY { get; set; }

    /// <summary>
    /// Gets the extra horizontal pixels to distribute.
    /// </summary>
    public int ExtraGapX { get; set; }

    /// <summary>
    /// Gets the extra vertical pixels to distribute.
    /// </summary>
    public int ExtraGapY { get; set; }

    /// <summary>
    /// Gets the template width in pixels.
    /// </summary>
    public int TemplateWidth { get; set; }

    /// <summary>
    /// Gets the template height in pixels.
    /// </summary>
    public int TemplateHeight { get; set; }

    /// <summary>
    /// Gets the total capacity of the grid.
    /// </summary>
    public int Capacity => Columns * Rows;
}
