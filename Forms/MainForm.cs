using BadgesBase.Models;
using BadgesBase.Services;

namespace BadgesBase.Forms;

/// <summary>
/// Main application window.
/// </summary>
public class MainForm : Form
{
    private readonly ConfigurationService _configService;
    private readonly StorageService _storageService;
    private readonly ImageProcessingService _imageService;
    private readonly TemplateService _templateService;

    private TabControl _tabControl = null!;
    private StorageTab _storageTab = null!;
    private ImportTab _importTab = null!;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainForm"/> class.
    /// </summary>
    public MainForm()
    {
        _configService = new ConfigurationService();
        _configService.Load();

        _storageService = new StorageService();
        _imageService = new ImageProcessingService(_configService);
        _templateService = new TemplateService(_configService);

        InitializeComponent();
        LoadInitialStorage();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Text = "BadgesBase - Управление значками";
        Size = new Size(1200, 800);
        StartPosition = FormStartPosition.CenterScreen;

        // Menu
        MenuStrip menu = new()
        {
            Dock = DockStyle.Top
        };

        ToolStripMenuItem fileMenu = new("Файл");
        fileMenu.DropDownItems.Add("Открыть папку", null, OnOpenFolder);
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("Выход", null, (_, _) => Close());
        menu.Items.Add(fileMenu);

        ToolStripMenuItem settingsMenu = new("Настройки");
        settingsMenu.DropDownItems.Add("Параметры извлечения...", null, OnExtractionSettings);
        settingsMenu.DropDownItems.Add("Настройки шаблона...", null, OnTemplateSettings);
        menu.Items.Add(settingsMenu);

        ToolStripMenuItem helpMenu = new("Справка");
        helpMenu.DropDownItems.Add("О программе", null, OnAbout);
        menu.Items.Add(helpMenu);

        MainMenuStrip = menu;

        // TabControl
        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill
        };

        _storageTab = new StorageTab(_storageService, _templateService, _configService)
        {
            Dock = DockStyle.Fill
        };
        TabPage storagePage = new("Хранилище");
        storagePage.Controls.Add(_storageTab);
        _tabControl.TabPages.Add(storagePage);

        _importTab = new ImportTab(_storageService, _imageService)
        {
            Dock = DockStyle.Fill
        };
        TabPage importPage = new("Импорт");
        importPage.Controls.Add(_importTab);
        _tabControl.TabPages.Add(importPage);

        // Add controls
        Controls.Add(_tabControl);
        Controls.Add(menu);

        ResumeLayout(true);
        PerformLayout();
    }

    private void LoadInitialStorage()
    {
        string? lastPath = _configService.Config.LastOpenedPath;
        if (!string.IsNullOrEmpty(lastPath) && Directory.Exists(lastPath))
            OpenStorage(lastPath);
    }

    private void OnOpenFolder(object? sender, EventArgs e)
    {
        using FolderBrowserDialog dialog = new()
        {
            Description = "Выберите папку с изображениями значков",
            ShowNewFolderButton = true
        };

        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        OpenStorage(dialog.SelectedPath);
    }

    private void OpenStorage(string path)
    {
        try
        {
            _storageService.OpenStorage(path);
            _configService.UpdateLastOpenedPath(path);
            _configService.Save();

            _storageTab.RefreshView();

            Text = $"BadgesBase - {_storageService.CurrentStorage?.Name}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка открытия папки: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnExtractionSettings(object? sender, EventArgs e)
    {
        using ExtractionSettingsDialog dialog = new(_configService);
        dialog.ShowDialog(this);
    }

    private void OnTemplateSettings(object? sender, EventArgs e)
    {
        using TemplateSettingsDialog dialog = new(_configService);
        dialog.ShowDialog(this);
    }

    private void OnAbout(object? sender, EventArgs e)
    {
        MessageBox.Show(
            "BadgesBase - программа для управления значками и подготовки шаблонов печати\n\nВерсия 1.0",
            "О программе",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    /// <summary>
    /// Disposes the form and resources.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _storageService.Dispose();
            _configService.Save();
        }
        base.Dispose(disposing);
    }
}
