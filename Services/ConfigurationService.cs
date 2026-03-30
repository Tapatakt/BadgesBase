using BadgesBase.Models;
using System.Text.Json;

namespace BadgesBase.Services;

/// <summary>
/// Service for managing application configuration.
/// </summary>
public class ConfigurationService
{
    private readonly string _configPath;
    private readonly Lock _lock = new();
    private AppConfig _config = new();

    /// <summary>
    /// Gets the current configuration.
    /// </summary>
    public AppConfig Config
    {
        get
        {
            lock (_lock)
                return _config;
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigurationService"/> class.
    /// </summary>
    public ConfigurationService()
    {
        string appDir = AppDomain.CurrentDomain.BaseDirectory;
        _configPath = Path.Combine(appDir, "config.json");
    }

    /// <summary>
    /// Loads configuration from file.
    /// </summary>
    public void Load()
    {
        lock (_lock)
        {
            if (!File.Exists(_configPath))
            {
                _config = new AppConfig();
                return;
            }

            try
            {
                string json = File.ReadAllText(_configPath);
                AppConfig? loaded = JsonSerializer.Deserialize<AppConfig>(json, GetJsonOptions());
                _config = loaded ?? new AppConfig();
            }
            catch (JsonException)
            {
                _config = new AppConfig();
            }
        }
    }

    /// <summary>
    /// Saves configuration to file.
    /// </summary>
    public void Save()
    {
        lock (_lock)
        {
            string json = JsonSerializer.Serialize(_config, GetJsonOptions());
            File.WriteAllText(_configPath, json);
        }
    }

    /// <summary>
    /// Updates the last opened path and adds to known storages.
    /// </summary>
    /// <param name="path">The storage path.</param>
    public void UpdateLastOpenedPath(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        lock (_lock)
        {
            _config.LastOpenedPath = path;
            if (!_config.KnownStorages.Contains(path, StringComparer.OrdinalIgnoreCase))
                _config.KnownStorages.Add(path);
        }
    }

    /// <summary>
    /// Gets the extraction settings.
    /// </summary>
    /// <returns>The extraction settings.</returns>
    public ExtractionSettings GetExtractionSettings()
    {
        lock (_lock)
            return _config.ExtractionSettings;
    }

    /// <summary>
    /// Updates the extraction settings.
    /// </summary>
    /// <param name="settings">The new settings.</param>
    public void UpdateExtractionSettings(ExtractionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();

        lock (_lock)
            _config.ExtractionSettings = settings;
    }

    /// <summary>
    /// Gets the print settings.
    /// </summary>
    /// <returns>The print settings.</returns>
    public PrintSettings GetPrintSettings()
    {
        lock (_lock)
            return _config.PrintSettings;
    }

    /// <summary>
    /// Updates the print settings.
    /// </summary>
    /// <param name="settings">The new settings.</param>
    public void UpdatePrintSettings(PrintSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();

        lock (_lock)
            _config.PrintSettings = settings;
    }

    private static JsonSerializerOptions GetJsonOptions() => new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
}
