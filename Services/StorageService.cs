using BadgesBase.Models;

namespace BadgesBase.Services;

/// <summary>
/// Service for managing badge storage and file operations.
/// </summary>
public class StorageService : IDisposable
{
    private BadgeStorage? _currentStorage;
    private FileSystemWatcher? _watcher;
    private readonly Lock _lock = new();

    /// <summary>
    /// Gets the current storage.
    /// </summary>
    public BadgeStorage? CurrentStorage
    {
        get
        {
            lock (_lock)
                return _currentStorage;
        }
    }

    /// <summary>
    /// Occurs when the storage contents change.
    /// </summary>
    public event EventHandler? StorageChanged;

    /// <summary>
    /// Opens a storage at the specified path.
    /// </summary>
    /// <param name="path">The root directory path.</param>
    /// <returns>The opened storage.</returns>
    /// <exception cref="DirectoryNotFoundException">Thrown when directory does not exist.</exception>
    public BadgeStorage OpenStorage(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        if (!Directory.Exists(path))
            throw new DirectoryNotFoundException($"Directory not found: {path}");

        lock (_lock)
        {
            StopWatching();

            _currentStorage = new BadgeStorage(path);
            _currentStorage.Refresh();

            StartWatching(path);

            return _currentStorage;
        }
    }

    /// <summary>
    /// Refreshes the current storage.
    /// </summary>
    public void Refresh()
    {
        EventHandler? handler;
        lock (_lock)
        {
            _currentStorage?.Refresh();
            handler = StorageChanged;
        }
        // Invoke event outside of lock to avoid deadlock
        handler?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Renames a badge file.
    /// </summary>
    /// <param name="badge">The badge to rename.</param>
    /// <param name="newName">The new name (without extension).</param>
    public void RenameBadge(Badge badge, string newName)
    {
        ArgumentNullException.ThrowIfNull(badge);
        ArgumentException.ThrowIfNullOrEmpty(newName);

        if (newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("Invalid file name characters", nameof(newName));

        string newPath = Path.Combine(badge.Directory, newName + badge.Extension);

        if (File.Exists(newPath))
            throw new IOException($"File already exists: {newPath}");

        File.Move(badge.FilePath, newPath);
        Refresh();
    }

    /// <summary>
    /// Moves a badge to a different directory.
    /// </summary>
    /// <param name="badge">The badge to move.</param>
    /// <param name="targetRelativePath">The target directory relative to storage root.</param>
    public void MoveBadge(Badge badge, string targetRelativePath)
    {
        ArgumentNullException.ThrowIfNull(badge);

        lock (_lock)
        {
            if (_currentStorage == null)
                throw new InvalidOperationException("No storage is open");

            string targetDir = Path.Combine(_currentStorage.RootPath, targetRelativePath);
            if (!Directory.Exists(targetDir))
                Directory.CreateDirectory(targetDir);

            string newPath = Path.Combine(targetDir, Path.GetFileName(badge.FilePath));

            if (File.Exists(newPath))
                throw new IOException($"File already exists: {newPath}");

            File.Move(badge.FilePath, newPath);
            Refresh();
        }
    }

    /// <summary>
    /// Deletes a badge file.
    /// </summary>
    /// <param name="badge">The badge to delete.</param>
    public void DeleteBadge(Badge badge)
    {
        ArgumentNullException.ThrowIfNull(badge);

        File.Delete(badge.FilePath);
        Refresh();
    }

    /// <summary>
    /// Creates a new directory in the storage.
    /// </summary>
    /// <param name="relativePath">The relative path of the new directory.</param>
    public void CreateDirectory(string relativePath)
    {
        ArgumentException.ThrowIfNullOrEmpty(relativePath);

        lock (_lock)
        {
            if (_currentStorage == null)
                throw new InvalidOperationException("No storage is open");

            string fullPath = Path.Combine(_currentStorage.RootPath, relativePath);
            Directory.CreateDirectory(fullPath);
            Refresh();
        }
    }

    /// <summary>
    /// Imports a file into the storage.
    /// </summary>
    /// <param name="sourcePath">The source file path.</param>
    /// <param name="targetRelativePath">The target directory relative to storage root.</param>
    /// <param name="targetName">The target file name (without extension).</param>
    public void ImportFile(string sourcePath, string targetRelativePath, string targetName)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourcePath);
        ArgumentException.ThrowIfNullOrEmpty(targetName);

        lock (_lock)
        {
            if (_currentStorage == null)
                throw new InvalidOperationException("No storage is open");

            string targetDir = Path.Combine(_currentStorage.RootPath, targetRelativePath);
            if (!Directory.Exists(targetDir))
                Directory.CreateDirectory(targetDir);

            string ext = Path.GetExtension(sourcePath);
            string newPath = Path.Combine(targetDir, targetName + ext);

            int counter = 1;
            string baseName = targetName;
            while (File.Exists(newPath))
            {
                newPath = Path.Combine(targetDir, $"{baseName}_{counter}{ext}");
                counter++;
            }

            File.Copy(sourcePath, newPath);
            Refresh();
        }
    }

    /// <summary>
    /// Disposes the service and stops file watching.
    /// </summary>
    public void Dispose()
    {
        StopWatching();
        GC.SuppressFinalize(this);
    }

    private void StartWatching(string path)
    {
        _watcher = new FileSystemWatcher(path)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite,
            Filter = "*.png"
        };

        _watcher.Created += OnWatcherEvent;
        _watcher.Deleted += OnWatcherEvent;
        _watcher.Renamed += OnWatcherEvent;
        _watcher.Changed += OnWatcherEvent;

        _watcher.EnableRaisingEvents = true;
    }

    private void StopWatching()
    {
        if (_watcher != null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Dispose();
            _watcher = null;
        }
    }

    private void OnWatcherEvent(object sender, FileSystemEventArgs e) => Refresh();
}
