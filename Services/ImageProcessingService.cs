using BadgesBase.Models;
using System.Drawing.Imaging;

namespace BadgesBase.Services;

/// <summary>
/// Service for image processing operations.
/// </summary>
public class ImageProcessingService
{
    private readonly ConfigurationService _configService;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImageProcessingService"/> class.
    /// </summary>
    /// <param name="configService">The configuration service.</param>
    public ImageProcessingService(ConfigurationService configService)
    {
        ArgumentNullException.ThrowIfNull(configService);
        _configService = configService;
    }

    /// <summary>
    /// Creates a thumbnail of the specified size.
    /// </summary>
    /// <param name="source">The source image.</param>
    /// <param name="size">The thumbnail size (max dimension).</param>
    /// <returns>The thumbnail image.</returns>
    public Bitmap CreateThumbnail(Bitmap source, int size)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);

        float ratio = Math.Min((float)size / source.Width, (float)size / source.Height);
        int newWidth = Math.Max(1, (int)(source.Width * ratio));
        int newHeight = Math.Max(1, (int)(source.Height * ratio));

        Bitmap thumbnail = new(newWidth, newHeight, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(thumbnail))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(source, 0, 0, newWidth, newHeight);
        }

        return thumbnail;
    }

    /// <summary>
    /// Occurs when extraction progress changes.
    /// </summary>
    public event EventHandler<ProgressInfo>? ProgressChanged;

    private void ReportProgress(string stage, int current, int total)
    {
        int percent = total > 0 ? (int)((double)current / total * 100) : 0;
        ProgressChanged?.Invoke(this, new ProgressInfo(stage, percent));
    }

    /// <summary>
    /// Extracts regions from a source image based on current extraction settings.
    /// Removes regions whose bounding boxes are fully contained within another region's bounding box.
    /// </summary>
    /// <param name="source">The source image.</param>
    /// <returns>List of extracted regions.</returns>
    public List<ExtractedRegion> ExtractRegions(Bitmap source)
    {
        ArgumentNullException.ThrowIfNull(source);

        ExtractionSettings settings = _configService.GetExtractionSettings();
        settings.Validate();

        int width = source.Width;
        int height = source.Height;
        int totalPixels = width * height;
        int processedPixels = 0;
        int lastReportedPercent = -1;

        void ReportScanProgress()
        {
            int percent = (int)((double)processedPixels / totalPixels * 100);
            if (percent != lastReportedPercent)
            {
                lastReportedPercent = percent;
                ReportProgress("сканирование", percent, 100);
            }
        }

        // Create working bitmap and clean noise
        ReportProgress("подготовка", 0, 100);
        using Bitmap working = new(source);
        ReportProgress("подготовка", 50, 100);
        CleanNoise(working, settings.WhiteThreshold);
        ReportProgress("подготовка", 100, 100);

        // Find all connected regions using simple visited array
        bool[,] visited = new bool[width, height];
        List<RegionInfo> regions = [];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                processedPixels++;

                if (visited[x, y])
                    continue;

                Color pixel = working.GetPixel(x, y);
                if (IsWhite(pixel, settings.WhiteThreshold))
                {
                    if (processedPixels % 1000 == 0)
                        ReportScanProgress();
                    continue;
                }

                RegionInfo region = FindRegion(working, visited, x, y, settings.WhiteThreshold);
                if (region.PixelCount >= settings.MinRegionSize)
                    regions.Add(region);
            }
        }

        ReportProgress("сканирование", 100, 100);

        if (regions.Count == 0)
        {
            ReportProgress("готово", 100, 100);
            return [];
        }

        // Filter out regions whose bounding boxes are contained within another region's bounding box
        List<RegionInfo> filteredRegions = FilterNestedRegions(regions);

        ReportProgress("создание изображений", 0, filteredRegions.Count);

        // Create result regions
        List<ExtractedRegion> result = [];
        for (int i = 0; i < filteredRegions.Count; i++)
        {
            RegionInfo region = filteredRegions[i];

            // Simply extract the bounding rectangle from original image
            Bitmap regionImage = ExtractBoundingBox(source, region);
            ExtractedRegion extracted = new(regionImage)
            {
                PixelCount = region.PixelCount,
                Name = $"Badge_{result.Count + 1}"
            };
            result.Add(extracted);

            ReportProgress("создание изображений", i + 1, filteredRegions.Count);
        }

        ReportProgress("готово", 100, 100);
        return result;
    }

    private List<RegionInfo> FilterNestedRegions(List<RegionInfo> regions)
    {
        // Sort by bounding box area (largest first) so outer regions are processed first
        // This ensures that thin frames/containers are handled before their contents
        var sorted = regions.OrderByDescending(r => r.BoundingBoxArea).ToList();
        List<RegionInfo> result = [];

        foreach (RegionInfo candidate in sorted)
        {
            bool isContained = false;
            foreach (RegionInfo keeper in result)
            {
                if (IsBoundingBoxContained(candidate, keeper))
                {
                    isContained = true;
                    break;
                }
            }

            if (!isContained)
                result.Add(candidate);
        }

        return result;
    }

    private static bool IsBoundingBoxContained(RegionInfo inner, RegionInfo outer)
    {
        // Check if inner's bounding box is fully contained within outer's bounding box
        // Add small padding to avoid false positives for adjacent regions
        const int padding = 2;
        return inner.MinX >= outer.MinX + padding &&
               inner.MaxX <= outer.MaxX - padding &&
               inner.MinY >= outer.MinY + padding &&
               inner.MaxY <= outer.MaxY - padding;
    }

    private static Bitmap ExtractBoundingBox(Bitmap source, RegionInfo region)
    {
        int width = region.MaxX - region.MinX + 1;
        int height = region.MaxY - region.MinY + 1;

        Bitmap result = new(width, height, PixelFormat.Format32bppArgb);

        // Copy pixels from bounding box
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color pixel = source.GetPixel(region.MinX + x, region.MinY + y);
                result.SetPixel(x, y, pixel);
            }
        }

        return result;
    }

    /// <summary>
    /// Cleans noise by removing pixels with fewer than 2 non-white neighbors.
    /// </summary>
    /// <param name="bitmap">The bitmap to clean (modified in place).</param>
    /// <param name="whiteThreshold">The white color threshold.</param>
    public void CleanNoise(Bitmap bitmap, int whiteThreshold)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        int width = bitmap.Width;
        int height = bitmap.Height;
        bool[,] toRemove = new bool[width, height];

        // First pass: mark pixels to remove
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color pixel = bitmap.GetPixel(x, y);
                if (IsWhite(pixel, whiteThreshold))
                    continue;

                int nonWhiteNeighbors = CountNonWhiteNeighbors(bitmap, x, y, whiteThreshold);
                if (nonWhiteNeighbors < 2)
                    toRemove[x, y] = true;
            }
        }

        // Second pass: remove marked pixels
        Color white = Color.FromArgb(255, 255, 255, 255);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (toRemove[x, y])
                    bitmap.SetPixel(x, y, white);
            }
        }
    }

    private RegionInfo FindRegion(Bitmap bitmap, bool[,] visited, int startX, int startY, int whiteThreshold)
    {
        int width = bitmap.Width;
        int height = bitmap.Height;
        List<(int x, int y)> pixels = [];
        Queue<(int x, int y)> queue = new();

        queue.Enqueue((startX, startY));
        visited[startX, startY] = true;

        int minX = startX, maxX = startX;
        int minY = startY, maxY = startY;

        while (queue.Count > 0)
        {
            (int x, int y) = queue.Dequeue();
            pixels.Add((x, y));

            minX = Math.Min(minX, x);
            maxX = Math.Max(maxX, x);
            minY = Math.Min(minY, y);
            maxY = Math.Max(maxY, y);

            // Check all 8 neighbors (4-connected + 4 diagonal)
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0)
                        continue;

                    int nx = x + dx;
                    int ny = y + dy;

                    if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                        continue;
                    if (visited[nx, ny])
                        continue;

                    Color neighborPixel = bitmap.GetPixel(nx, ny);
                    if (IsWhite(neighborPixel, whiteThreshold))
                        continue;

                    visited[nx, ny] = true;
                    queue.Enqueue((nx, ny));
                }
            }
        }

        return new RegionInfo
        {
            Pixels = pixels,
            MinX = minX,
            MaxX = maxX,
            MinY = minY,
            MaxY = maxY,
            PixelCount = pixels.Count
        };
    }

    private RegionInfo FindRegionWithMap(Bitmap bitmap, int[,] regionMap, int startX, int startY, int whiteThreshold, int regionId)
    {
        int width = bitmap.Width;
        int height = bitmap.Height;
        List<(int x, int y)> pixels = [];
        Queue<(int x, int y)> queue = new();

        queue.Enqueue((startX, startY));
        regionMap[startX, startY] = regionId;

        int minX = startX, maxX = startX;
        int minY = startY, maxY = startY;

        while (queue.Count > 0)
        {
            (int x, int y) = queue.Dequeue();
            pixels.Add((x, y));

            minX = Math.Min(minX, x);
            maxX = Math.Max(maxX, x);
            minY = Math.Min(minY, y);
            maxY = Math.Max(maxY, y);

            (int dx, int dy)[] neighbors = [(-1, 0), (1, 0), (0, -1), (0, 1)];
            foreach ((int dx, int dy) in neighbors)
            {
                int nx = x + dx;
                int ny = y + dy;

                if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                    continue;
                if (regionMap[nx, ny] != 0)
                    continue;

                Color neighborPixel = bitmap.GetPixel(nx, ny);
                if (IsWhite(neighborPixel, whiteThreshold))
                    continue;

                regionMap[nx, ny] = regionId;
                queue.Enqueue((nx, ny));
            }
        }

        return new RegionInfo
        {
            Pixels = pixels,
            MinX = minX,
            MaxX = maxX,
            MinY = minY,
            MaxY = maxY,
            PixelCount = pixels.Count,
            RegionId = regionId
        };
    }

    private bool IsRegionNested(List<RegionInfo> regions, int[,] regionMap, int regionIndex, int width, int height)
    {
        RegionInfo region = regions[regionIndex];

        // Check if region touches image border - if so, it cannot be nested
        if (region.MinX == 0 || region.MaxX == width - 1 ||
            region.MinY == 0 || region.MaxY == height - 1)
            return false;

        // For several pixels in the region, trace outward in 4 directions
        // If all paths lead to the same parent region, this region is nested
        var checkPixels = new List<(int x, int y)>
        {
            region.Pixels[0],
            region.Pixels[region.Pixels.Count / 2],
            region.Pixels[^1]
        };

        int? parentRegion = null;

        foreach ((int px, int py) in checkPixels)
        {
            (int dx, int dy)[] directions = [(-1, 0), (1, 0), (0, -1), (0, 1)];
            foreach ((int dx, int dy) in directions)
            {
                int? foundParent = TraceToParent(regionMap, px, py, dx, dy, regionIndex + 1, width, height);
                if (foundParent == null)
                    return false; // Path to border found - not nested

                if (parentRegion == null)
                    parentRegion = foundParent;
                else if (parentRegion != foundParent)
                    return false; // Different parents - not nested in single region
            }
        }

        return parentRegion != null && parentRegion != regionIndex + 1;
    }

    private int? TraceToParent(int[,] regionMap, int startX, int startY, int dx, int dy, int excludeId, int width, int height)
    {
        int x = startX + dx;
        int y = startY + dy;

        while (x >= 0 && x < width && y >= 0 && y < height)
        {
            int id = regionMap[x, y];
            if (id != 0 && id != excludeId)
                return id; // Found parent region

            x += dx;
            y += dy;
        }

        return null; // Reached border
    }

    private bool IsRegionInsideRegion(RegionInfo inner, RegionInfo outer)
    {
        // Check if inner region's bounding box is inside outer's
        if (inner.MinX < outer.MinX || inner.MaxX > outer.MaxX ||
            inner.MinY < outer.MinY || inner.MaxY > outer.MaxY)
            return false;

        // Check if at least one pixel of inner region is surrounded by outer region
        // (simplified check - just verify bounding box containment)
        return true;
    }

    private void FillHolesInRegion(RegionInfo region, HashSet<(int x, int y)> allPixels, int[,] regionMap, Bitmap bitmap, int whiteThreshold)
    {
        // Find white pixels inside region bbox that are fully enclosed
        int width = bitmap.Width;
        int height = bitmap.Height;
        bool[,] visited = new bool[width, height];

        // Mark all pixels already in region as visited
        foreach ((int x, int y) in allPixels)
            visited[x, y] = true;

        // For each pixel in bbox, if white and not visited, check if it's a hole
        for (int y = region.MinY; y <= region.MaxY; y++)
        {
            for (int x = region.MinX; x <= region.MaxX; x++)
            {
                if (visited[x, y])
                    continue;

                Color pixel = bitmap.GetPixel(x, y);
                if (!IsWhite(pixel, whiteThreshold))
                {
                    visited[x, y] = true;
                    continue;
                }

                // Check if this white pixel is inside the region (cannot escape bbox without hitting region)
                if (IsPixelEnclosed(x, y, region, regionMap, visited, width, height))
                {
                    // Fill this hole
                    FloodFillHole(x, y, region, allPixels, bitmap, whiteThreshold);
                }
            }
        }
    }

    private bool IsPixelEnclosed(int startX, int startY, RegionInfo region, int[,] regionMap, bool[,] visited, int width, int height)
    {
        // BFS to check if we can escape the region's bbox without hitting a region pixel
        Queue<(int x, int y)> queue = new();
        HashSet<(int x, int y)> checkedPixels = new();

        queue.Enqueue((startX, startY));
        checkedPixels.Add((startX, startY));

        while (queue.Count > 0)
        {
            (int x, int y) = queue.Dequeue();

            // Check if we escaped the region bbox
            if (x < region.MinX || x > region.MaxX || y < region.MinY || y > region.MaxY)
                return false; // Can escape - not enclosed

            (int dx, int dy)[] neighbors = [(-1, 0), (1, 0), (0, -1), (0, 1)];
            foreach ((int dx, int dy) in neighbors)
            {
                int nx = x + dx;
                int ny = y + dy;

                if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                    return false; // Reached image border - can escape

                if (checkedPixels.Contains((nx, ny)))
                    continue;

                // If neighbor is part of the region, skip
                if (regionMap[nx, ny] == region.RegionId || visited[nx, ny])
                    continue;

                checkedPixels.Add((nx, ny));
                queue.Enqueue((nx, ny));
            }
        }

        return true; // Cannot escape - enclosed
    }

    private void FloodFillHole(int startX, int startY, RegionInfo region, HashSet<(int x, int y)> allPixels, Bitmap bitmap, int whiteThreshold)
    {
        Queue<(int x, int y)> queue = new();
        queue.Enqueue((startX, startY));

        while (queue.Count > 0)
        {
            (int x, int y) = queue.Dequeue();

            if (x < region.MinX || x > region.MaxX || y < region.MinY || y > region.MaxY)
                continue;

            if (allPixels.Contains((x, y)))
                continue;

            Color pixel = bitmap.GetPixel(x, y);
            if (!IsWhite(pixel, whiteThreshold))
                continue;

            allPixels.Add((x, y));

            (int dx, int dy)[] neighbors = [(-1, 0), (1, 0), (0, -1), (0, 1)];
            foreach ((int dx, int dy) in neighbors)
            {
                queue.Enqueue((x + dx, y + dy));
            }
        }
    }

    private Bitmap ExtractRegionImageFromPixels(Bitmap source, RegionInfo region, HashSet<(int x, int y)> pixels)
    {
        int width = region.MaxX - region.MinX + 1;
        int height = region.MaxY - region.MinY + 1;

        Bitmap result = new(width, height, PixelFormat.Format32bppArgb);

        // Fill with white background
        using (Graphics g = Graphics.FromImage(result))
        {
            g.Clear(Color.White);
        }

        // Copy pixels
        foreach ((int x, int y) in pixels)
        {
            Color pixel = source.GetPixel(x, y);
            result.SetPixel(x - region.MinX, y - region.MinY, pixel);
        }

        return result;
    }

    private Bitmap ExtractRegionImage(Bitmap source, RegionInfo region)
    {
        int width = region.MaxX - region.MinX + 1;
        int height = region.MaxY - region.MinY + 1;

        Bitmap result = new(width, height, PixelFormat.Format32bppArgb);

        // Fill with transparent/white background
        using (Graphics g = Graphics.FromImage(result))
        {
            g.Clear(Color.White);
        }

        // Copy region pixels
        foreach ((int x, int y) in region.Pixels)
        {
            Color pixel = source.GetPixel(x, y);
            result.SetPixel(x - region.MinX, y - region.MinY, pixel);
        }

        return result;
    }

    private int CountNonWhiteNeighbors(Bitmap bitmap, int x, int y, int whiteThreshold)
    {
        int count = 0;
        int width = bitmap.Width;
        int height = bitmap.Height;

        // Check all 8 neighbors (4-connected + 4 diagonal)
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0)
                    continue;

                int nx = x + dx;
                int ny = y + dy;

                if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                    continue;

                Color neighbor = bitmap.GetPixel(nx, ny);
                if (!IsWhite(neighbor, whiteThreshold))
                    count++;
            }
        }

        return count;
    }

    private static bool IsWhite(Color color, int threshold) =>
        color.R >= threshold && color.G >= threshold && color.B >= threshold;

    /// <summary>
    /// Represents extraction progress information.
    /// </summary>
    public class ProgressInfo
    {
        /// <summary>
        /// Gets the current processing stage.
        /// </summary>
        public string Stage { get; }

        /// <summary>
        /// Gets the progress percentage (0-100) within the current stage.
        /// </summary>
        public int Percent { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="ProgressInfo"/> class.
        /// </summary>
        /// <param name="stage">The processing stage.</param>
        /// <param name="percent">The progress percentage.</param>
        public ProgressInfo(string stage, int percent)
        {
            Stage = stage;
            Percent = percent;
        }

        /// <summary>
        /// Returns a formatted progress string.
        /// </summary>
        public override string ToString() => $"{Stage}... {Percent}%";
    }

    private class RegionInfo
    {
        public List<(int x, int y)> Pixels = [];
        public int MinX;
        public int MaxX;
        public int MinY;
        public int MaxY;
        public int PixelCount;
        public int RegionId;

        /// <summary>
        /// Gets the bounding box area (width * height).
        /// </summary>
        public int BoundingBoxArea => (MaxX - MinX + 1) * (MaxY - MinY + 1);
    }
}
