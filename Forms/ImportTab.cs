using BadgesBase.Models;
using BadgesBase.Services;
using System.Diagnostics;

namespace BadgesBase.Forms;

/// <summary>
/// Tab control for importing badges from PNG files.
/// </summary>
public class ImportTab : UserControl
{
    private readonly StorageService _storageService;
    private readonly ImageProcessingService _imageService;
    private Button _btnSelectFile = null!;
    private Button _btnImport = null!;
    private FlowLayoutPanel _previewPanel = null!;
    private Label _lblStatus = null!;
    private List<ExtractedRegionWrapper> _regions = [];
    private string? _sourceFilePath;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImportTab"/> class.
    /// </summary>
    /// <param name="storageService">The storage service.</param>
    /// <param name="imageService">The image processing service.</param>
    public ImportTab(StorageService storageService, ImageProcessingService imageService)
    {
        ArgumentNullException.ThrowIfNull(storageService);
        ArgumentNullException.ThrowIfNull(imageService);
        _storageService = storageService;
        _imageService = imageService;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        // Select file button
        _btnSelectFile = new Button
        {
            Text = "Выбрать файл",
            Width = 120,
            Height = 30,
            Location = new Point(10, 10)
        };
        _btnSelectFile.Click += OnSelectFile;

        // Import button
        _btnImport = new Button
        {
            Text = "Импортировать выбранные",
            Width = 180,
            Height = 30,
            Location = new Point(140, 10),
            Enabled = false
        };
        _btnImport.Click += OnImport;

        // Status label
        _lblStatus = new Label
        {
            Location = new Point(330, 17),
            AutoSize = true,
            Text = "Выберите PNG файл для импорта"
        };

        // Preview panel
        _previewPanel = new FlowLayoutPanel
        {
            Location = new Point(10, 50),
            Size = new Size(760, 480),
            BorderStyle = BorderStyle.FixedSingle,
            AutoScroll = true,
            WrapContents = true
        };

        // Layout
        Controls.Add(_previewPanel);
        Controls.Add(_lblStatus);
        Controls.Add(_btnImport);
        Controls.Add(_btnSelectFile);

        ResumeLayout(false);
    }

    private void OnSelectFile(object? sender, EventArgs e)
    {
        using OpenFileDialog dialog = new()
        {
            Filter = "PNG files|*.png|All files|*.*",
            Title = "Выберите PNG файл с изображениями значков"
        };

        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        _sourceFilePath = dialog.FileName;
        ProcessFile();
    }

    private void ProcessFile()
    {
        if (_sourceFilePath == null || !File.Exists(_sourceFilePath))
            return;

        ClearRegions();
        _btnImport.Enabled = false;
        _lblStatus.Text = "подготовка... 0%";
        Application.DoEvents();

        try
        {
            using Bitmap source = new(_sourceFilePath);

            // Subscribe to progress updates
            void OnProgress(object? sender, ImageProcessingService.ProgressInfo progress)
            {
                _lblStatus.Text = progress.ToString();
                Application.DoEvents();
            }

            _imageService.ProgressChanged += OnProgress;
            List<ExtractedRegion> regions;
            try
            {
                regions = _imageService.ExtractRegions(source);
            }
            finally
            {
                _imageService.ProgressChanged -= OnProgress;
            }

            foreach (ExtractedRegion region in regions)
                AddRegionPreview(region);

            _lblStatus.Text = $"Найдено регионов: {regions.Count}";
            _btnImport.Enabled = regions.Count > 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка обработки: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _lblStatus.Text = "Ошибка обработки файла";
        }
    }

    private void AddRegionPreview(ExtractedRegion region)
    {
        GroupBox group = new()
        {
            Text = region.Name,
            Width = 140,
            Height = 180,
            Margin = new Padding(5)
        };

        // Checkbox
        CheckBox chk = new()
        {
            Text = "Импортировать",
            Location = new Point(5, 20),
            Checked = region.IsSelected,
            Width = 120
        };
        chk.CheckedChanged += (_, _) => region.IsSelected = chk.Checked;

        // PictureBox
        PictureBox pic = new()
        {
            Location = new Point(5, 45),
            Size = new Size(128, 100),
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle,
            Image = new Bitmap(region.Image)
        };

        // TextBox for name
        TextBox txt = new()
        {
            Location = new Point(5, 150),
            Width = 128,
            Text = region.Name
        };
        txt.TextChanged += (_, _) =>
        {
            region.Name = txt.Text;
            group.Text = txt.Text;
        };

        group.Controls.Add(chk);
        group.Controls.Add(pic);
        group.Controls.Add(txt);

        _previewPanel.Controls.Add(group);
        _regions.Add(new ExtractedRegionWrapper(region, pic));
    }

    private void OnImport(object? sender, EventArgs e)
    {
        if (_sourceFilePath == null)
            return;

        List<ExtractedRegion> selected = _regions
            .Where(r => r.Region.IsSelected && !string.IsNullOrWhiteSpace(r.Region.Name))
            .Select(r => r.Region)
            .ToList();

        if (selected.Count == 0)
        {
            MessageBox.Show("Не выбрано ни одного региона для импорта", "Предупреждение", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Ask for target folder
        BadgeStorage? storage = _storageService.CurrentStorage;
        if (storage == null)
        {
            MessageBox.Show("Сначала откройте хранилище", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string startPath = storage.RootPath;
        if (!startPath.EndsWith(Path.DirectorySeparatorChar))
            startPath += Path.DirectorySeparatorChar;

        using FolderBrowserDialog folderDialog = new()
        {
            Description = "Выберите папку для сохранения значков",
            SelectedPath = startPath
        };

        if (folderDialog.ShowDialog() != DialogResult.OK)
            return;

        string targetPath = folderDialog.SelectedPath;
        if (!targetPath.StartsWith(storage.RootPath, StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Можно сохранять только внутри текущего хранилища", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string relativePath = targetPath[storage.RootPath.Length..].TrimStart(Path.DirectorySeparatorChar);

        _btnImport.Enabled = false;
        _lblStatus.Text = "Импорт...";
        Application.DoEvents();

        int success = 0;
        int failed = 0;

        foreach (ExtractedRegion region in selected)
        {
            try
            {
                // Create a copy of the image to avoid conflicts with PictureBox
                using Bitmap copy = new(region.Image);

                string tempFile = Path.Combine(Path.GetTempPath(), $"badge_{Guid.NewGuid()}.png");
                copy.Save(tempFile, System.Drawing.Imaging.ImageFormat.Png);

                _storageService.ImportFile(tempFile, relativePath, region.Name);

                try { File.Delete(tempFile); } catch { }
                success++;
            }
            catch (Exception ex)
            {
                failed++;
                Debug.WriteLine($"Import error: {ex.Message}");
            }
        }

        string message = $"Импортировано: {success}";
        if (failed > 0)
            message += $", ошибок: {failed}";

        MessageBox.Show(message, "Импорт завершён", MessageBoxButtons.OK, MessageBoxIcon.Information);

        ClearRegions();
        _lblStatus.Text = "Выберите PNG файл для импорта";
        _sourceFilePath = null;
    }

    private void ClearRegions()
    {
        foreach (ExtractedRegionWrapper wrapper in _regions)
            wrapper.Dispose();
        _regions.Clear();
        _previewPanel.Controls.Clear();
    }

    /// <summary>
    /// Disposes the control.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
            ClearRegions();
        base.Dispose(disposing);
    }

    private class ExtractedRegionWrapper : IDisposable
    {
        public ExtractedRegion Region { get; }
        private readonly PictureBox _pictureBox;

        public ExtractedRegionWrapper(ExtractedRegion region, PictureBox pictureBox)
        {
            Region = region;
            _pictureBox = pictureBox;
        }

        public void Dispose()
        {
            _pictureBox.Image?.Dispose();
            Region.Dispose();
        }
    }
}
