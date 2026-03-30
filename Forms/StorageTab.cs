using BadgesBase.Models;
using BadgesBase.Services;

namespace BadgesBase.Forms;

/// <summary>
/// Tab control for managing badge storage and print templates.
/// </summary>
public class StorageTab : UserControl
{
    private readonly StorageService _storageService;
    private readonly TemplateService _templateService;
    private readonly ConfigurationService _configService;
    private readonly ImageList _imageList = new();

    private TreeView _treeView = null!;
    private ListView _listView = null!;
    private PictureBox _templatePreview = null!;
    private Button _btnClearTemplate = null!;
    private Button _btnSaveTemplate = null!;
    private Label _lblTemplateInfo = null!;

    private readonly Dictionary<string, Bitmap> _thumbnails = [];
    private readonly List<TemplateBadge> _templateBadges = [];
    private Bitmap? _templateImage;

    /// <summary>
    /// Represents a badge in the template.
    /// </summary>
    private class TemplateBadge
    {
        public string FilePath { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StorageTab"/> class.
    /// </summary>
    /// <param name="storageService">The storage service.</param>
    /// <param name="templateService">The template service.</param>
    /// <param name="configService">The configuration service.</param>
    public StorageTab(StorageService storageService, TemplateService templateService, ConfigurationService configService)
    {
        ArgumentNullException.ThrowIfNull(storageService);
        ArgumentNullException.ThrowIfNull(templateService);
        ArgumentNullException.ThrowIfNull(configService);
        _storageService = storageService;
        _templateService = templateService;
        _configService = configService;
        _storageService.StorageChanged += OnStorageChanged;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        // ImageList for thumbnails
        _imageList.ImageSize = new Size(64, 64);
        _imageList.ColorDepth = ColorDepth.Depth32Bit;

        // Left panel (tree + list)
        Panel leftPanel = new()
        {
            Dock = DockStyle.Left,
            Width = 400
        };

        // TreeView for folders
        _treeView = new TreeView
        {
            Dock = DockStyle.Top,
            Height = 200,
            ShowLines = true,
            HideSelection = false
        };
        _treeView.AfterSelect += OnTreeViewSelect;
        _treeView.MouseUp += OnTreeViewMouseUp;

        // ListView for badges
        _listView = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.LargeIcon,
            LargeImageList = _imageList,
            AllowDrop = true,
            MultiSelect = true
        };
        _listView.ItemActivate += OnItemActivate;
        _listView.MouseUp += OnListViewMouseUp;
        _listView.DragEnter += OnDragEnter;
        _listView.DragDrop += OnDragDrop;

        Splitter leftSplitter = new()
        {
            Dock = DockStyle.Top,
            Height = 4
        };

        leftPanel.Controls.Add(_listView);
        leftPanel.Controls.Add(leftSplitter);
        leftPanel.Controls.Add(_treeView);

        // Right panel (template preview)
        Panel rightPanel = new()
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(10)
        };

        // Template info label
        _lblTemplateInfo = new Label
        {
            Dock = DockStyle.Top,
            Height = 30,
            Text = "Шаблон пуст. Двойной клик по значку для добавления.",
            TextAlign = ContentAlignment.MiddleCenter
        };

        // Template preview
        _templatePreview = new PictureBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.White
        };

        // Buttons panel
        Panel buttonsPanel = new()
        {
            Dock = DockStyle.Bottom,
            Height = 40
        };

        _btnClearTemplate = new Button
        {
            Text = "Очистить шаблон",
            Width = 130,
            Height = 30,
            Location = new Point(10, 5),
            Enabled = false
        };
        _btnClearTemplate.Click += OnClearTemplate;

        _btnSaveTemplate = new Button
        {
            Text = "Сохранить шаблон",
            Width = 130,
            Height = 30,
            Location = new Point(150, 5),
            Enabled = false
        };
        _btnSaveTemplate.Click += OnSaveTemplate;

        buttonsPanel.Controls.Add(_btnClearTemplate);
        buttonsPanel.Controls.Add(_btnSaveTemplate);

        rightPanel.Controls.Add(_templatePreview);
        rightPanel.Controls.Add(_lblTemplateInfo);
        rightPanel.Controls.Add(buttonsPanel);

        // Main splitter
        Splitter mainSplitter = new()
        {
            Dock = DockStyle.Left,
            Width = 4
        };

        // Layout
        Controls.Add(rightPanel);
        Controls.Add(mainSplitter);
        Controls.Add(leftPanel);

        ResumeLayout(false);
    }

    /// <summary>
    /// Refreshes the view.
    /// </summary>
    public void RefreshView()
    {
        LoadTreeView();
        LoadListView();
    }

    private void OnStorageChanged(object? sender, EventArgs e)
    {
        if (InvokeRequired)
            BeginInvoke(RefreshView);
        else
            RefreshView();
    }

    private void LoadTreeView()
    {
        _treeView.Nodes.Clear();

        BadgeStorage? storage = _storageService.CurrentStorage;
        if (storage == null)
            return;

        TreeNode root = new(storage.Name)
        {
            Tag = string.Empty,
            ImageIndex = 0
        };
        _treeView.Nodes.Add(root);

        foreach (string subdir in storage.Subdirectories.OrderBy(s => s))
        {
            string[] parts = subdir.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            TreeNode parent = root;

            for (int i = 0; i < parts.Length; i++)
            {
                string currentPath = string.Join(Path.DirectorySeparatorChar.ToString(), parts.Take(i + 1));
                TreeNode? existing = parent.Nodes.Cast<TreeNode>().FirstOrDefault(n => n.Text == parts[i]);

                if (existing == null)
                {
                    TreeNode node = new(parts[i])
                    {
                        Tag = currentPath
                    };
                    parent.Nodes.Add(node);
                    parent = node;
                }
                else
                {
                    parent = existing;
                }
            }
        }

        root.Expand();
    }

    private void LoadListView()
    {
        ClearThumbnails();
        _listView.Items.Clear();
        _imageList.Images.Clear();

        BadgeStorage? storage = _storageService.CurrentStorage;
        if (storage == null)
            return;

        string? selectedPath = _treeView.SelectedNode?.Tag as string ?? string.Empty;
        List<Badge> badges = storage.GetBadgesInDirectory(selectedPath);

        foreach (Badge badge in badges.OrderBy(b => b.RelativePath).ThenBy(b => b.Name))
        {
            try
            {
                using Bitmap original = new(badge.FilePath);
                Bitmap thumbnail = CreateThumbnail(original, 64);
                _imageList.Images.Add(badge.FilePath, thumbnail);
                _thumbnails[badge.FilePath] = thumbnail;

                // Get the folder of this badge
                string? badgeFolder = Path.GetDirectoryName(badge.RelativePath);

                // Calculate relative path from selected folder
                string? relativeFolder = null;
                if (!string.IsNullOrEmpty(badgeFolder))
                {
                    if (string.IsNullOrEmpty(selectedPath))
                    {
                        // Root selected - show full folder path
                        relativeFolder = badgeFolder;
                    }
                    else if (badgeFolder.Equals(selectedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        // Badge is directly in selected folder - no prefix
                        relativeFolder = null;
                    }
                    else if (badgeFolder.StartsWith(selectedPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    {
                        // Badge is in subfolder - show relative path
                        relativeFolder = badgeFolder[(selectedPath.Length + 1)..];
                    }
                    else
                    {
                        // Badge is elsewhere (shouldn't happen with current logic)
                        relativeFolder = badgeFolder;
                    }
                }

                string displayName = string.IsNullOrEmpty(relativeFolder)
                    ? badge.Name
                    : $"[{relativeFolder}] {badge.Name}";

                ListViewItem item = new(displayName, badge.FilePath)
                {
                    Tag = badge
                };
                _listView.Items.Add(item);
            }
            catch
            {
                // Skip invalid images
            }
        }
    }

    private void OnTreeViewSelect(object? sender, TreeViewEventArgs e) => LoadListView();

    private void OnItemActivate(object? sender, EventArgs e)
    {
        // Double click - add all selected badges to template
        foreach (ListViewItem item in _listView.SelectedItems)
        {
            if (item.Tag is Badge badge)
                AddBadgeToTemplate(badge);
        }
    }

    private void OnListViewMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right)
            return;

        // Get selected badges
        List<Badge> selectedBadges = _listView.SelectedItems
            .Cast<ListViewItem>()
            .Select(i => i.Tag as Badge)
            .Where(b => b != null)
            .Cast<Badge>()
            .ToList();

        if (selectedBadges.Count == 0)
            return;

        ContextMenuStrip menu = new();
        bool singleSelection = selectedBadges.Count == 1;

        // Template operations (work with all selected)
        menu.Items.Add($"Добавить {selectedBadges.Count} в шаблон", null, (_, _) =>
        {
            foreach (Badge badge in selectedBadges)
                AddBadgeToTemplate(badge);
        });

        // Add maximum (alternates between selected badges if multiple)
        menu.Items.Add($"Добавить максимум ({selectedBadges.Count})", null, (_, _) => AddBadgeMax(selectedBadges));

        menu.Items.Add(new ToolStripSeparator());

        // Rename (only for single selection)
        if (singleSelection)
        {
            menu.Items.Add("Переименовать", null, (_, _) => RenameBadge(selectedBadges[0]));
        }

        // Move (works with multiple)
        menu.Items.Add($"Переместить ({selectedBadges.Count})", null, (_, _) => MoveBadges(selectedBadges));

        // Delete (works with multiple)
        menu.Items.Add($"Удалить ({selectedBadges.Count})", null, (_, _) => DeleteBadges(selectedBadges));

        menu.Show(_listView, e.Location);
    }

    private void AddBadgeToTemplate(Badge badge)
    {
        _templateBadges.Add(new TemplateBadge { FilePath = badge.FilePath, Name = badge.Name });
        RefreshTemplatePreview();
    }

    private void AddBadgeMax(List<Badge> badges)
    {
        if (badges.Count == 0)
            return;

        PrintSettings settings = _configService.GetPrintSettings();
        settings.Validate();

        int templateWidth = settings.GetTemplateWidthPixels();
        int templateHeight = settings.GetTemplateHeightPixels();
        int marginLeft = settings.GetMarginLeftPixels();
        int marginTop = settings.GetMarginTopPixels();
        int gapX = settings.GetGapXPixels();
        int gapY = settings.GetGapYPixels();

        // Find max badge size among all selected badges
        int maxBadgeSize = 0;
        foreach (Badge badge in badges)
        {
            using Bitmap img = new(badge.FilePath);
            maxBadgeSize = Math.Max(maxBadgeSize, Math.Max(img.Width, img.Height));
        }

        int availableWidth = templateWidth - marginLeft * 2;
        int availableHeight = templateHeight - marginTop * 2;

        if (availableWidth < maxBadgeSize || availableHeight < maxBadgeSize)
        {
            MessageBox.Show("Значки слишком большие для шаблона", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int cols = 1 + (availableWidth - maxBadgeSize) / (maxBadgeSize + gapX);
        int rows = 1 + (availableHeight - maxBadgeSize) / (maxBadgeSize + gapY);
        int maxCount = cols * rows;

        int addedCount = 0;
        for (int i = 0; i < maxCount; i++)
        {
            Badge badge = badges[i % badges.Count]; // Cycle through badges
            _templateBadges.Add(new TemplateBadge { FilePath = badge.FilePath, Name = badge.Name });
            addedCount++;
        }

        RefreshTemplatePreview();
        string message = badges.Count == 1
            ? $"Добавлено {addedCount} значков"
            : $"Добавлено {addedCount} значков ({badges.Count} типов, чередуются)";
        MessageBox.Show(message, "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void RefreshTemplatePreview()
    {
        if (_templateBadges.Count == 0)
        {
            ClearTemplatePreview();
            return;
        }

        try
        {
            List<Bitmap> images = [];
            try
            {
                foreach (TemplateBadge tb in _templateBadges)
                {
                    Bitmap img = new(tb.FilePath);
                    images.Add(img);
                }

                _templateImage?.Dispose();
                _templateImage = _templateService.GenerateTemplate(images);
                _templatePreview.Image?.Dispose();
                _templatePreview.Image = new Bitmap(_templateImage);

                GridLayout layout = _templateService.CalculateGrid(images.Max(i => Math.Max(i.Width, i.Height)));
                _lblTemplateInfo.Text = $"Значков: {_templateBadges.Count} | Сетка: {layout.Columns}x{layout.Rows} | Вместимость: {layout.Capacity}";

                _btnClearTemplate.Enabled = true;
                _btnSaveTemplate.Enabled = true;
            }
            finally
            {
                foreach (Bitmap img in images)
                    img.Dispose();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка генерации шаблона: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ClearTemplatePreview()
    {
        _templateImage?.Dispose();
        _templateImage = null;
        _templatePreview.Image?.Dispose();
        _templatePreview.Image = null;
        _lblTemplateInfo.Text = "Шаблон пуст. Двойной клик по значку для добавления.";
        _btnClearTemplate.Enabled = false;
        _btnSaveTemplate.Enabled = false;
    }

    private void OnClearTemplate(object? sender, EventArgs e)
    {
        _templateBadges.Clear();
        ClearTemplatePreview();
    }

    private void OnSaveTemplate(object? sender, EventArgs e)
    {
        if (_templateImage == null)
            return;

        using SaveFileDialog dialog = new()
        {
            Filter = "PNG files|*.png|All files|*.*",
            Title = "Сохранить шаблон",
            FileName = "template.png"
        };

        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        try
        {
            _templateImage.Save(dialog.FileName, System.Drawing.Imaging.ImageFormat.Png);
            MessageBox.Show("Шаблон сохранён", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RenameBadge(Badge badge)
    {
        using InputDialog dialog = new("Переименование", "Введите новое имя:", badge.Name);
        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        string newName = dialog.InputText;
        if (string.IsNullOrWhiteSpace(newName) || newName == badge.Name)
            return;

        try
        {
            _storageService.RenameBadge(badge, newName);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка переименования: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void MoveBadge(Badge badge) => MoveBadges([badge]);

    private void MoveBadges(List<Badge> badges)
    {
        BadgeStorage? storage = _storageService.CurrentStorage;
        if (storage == null || badges.Count == 0)
            return;

        // Start from the folder where the first badge is currently located
        string startPath = badges[0].Directory;
        if (!Directory.Exists(startPath))
            startPath = storage.RootPath;

        // Ensure trailing backslash for proper folder selection
        if (!startPath.EndsWith(Path.DirectorySeparatorChar))
            startPath += Path.DirectorySeparatorChar;

        using FolderBrowserDialog dialog = new()
        {
            Description = $"Выберите папку назначения для {badges.Count} значков",
            SelectedPath = startPath
        };

        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        string targetPath = dialog.SelectedPath;
        if (!targetPath.StartsWith(storage.RootPath, StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Можно перемещать только внутри текущего хранилища", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string relativePath = targetPath[storage.RootPath.Length..].TrimStart(Path.DirectorySeparatorChar);

        int success = 0;
        int failed = 0;

        foreach (Badge badge in badges)
        {
            try
            {
                _storageService.MoveBadge(badge, relativePath);
                success++;
            }
            catch
            {
                failed++;
            }
        }

        if (failed > 0)
        {
            MessageBox.Show($"Перемещено: {success}, ошибок: {failed}", "Результат", MessageBoxButtons.OK, failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }

    private void DeleteBadge(Badge badge) => DeleteBadges([badge]);

    private void DeleteBadges(List<Badge> badges)
    {
        if (badges.Count == 0)
            return;

        string message = badges.Count == 1
            ? $"Удалить '{badges[0].Name}'?"
            : $"Удалить {badges.Count} значков?";

        DialogResult result = MessageBox.Show(
            message,
            "Подтверждение удаления",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (result != DialogResult.Yes)
            return;

        int success = 0;
        int failed = 0;

        foreach (Badge badge in badges)
        {
            try
            {
                _storageService.DeleteBadge(badge);
                success++;
            }
            catch
            {
                failed++;
            }
        }

        if (failed > 0)
        {
            MessageBox.Show($"Удалено: {success}, ошибок: {failed}", "Результат", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnTreeViewMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right)
            return;

        TreeNode? node = _treeView.GetNodeAt(e.X, e.Y);
        if (node == null)
            return;

        _treeView.SelectedNode = node;
        string? relativePath = node.Tag as string ?? string.Empty;
        bool isRoot = string.IsNullOrEmpty(relativePath);

        ContextMenuStrip menu = new();

        // Create subfolder (available for all nodes)
        menu.Items.Add("Создать подпапку", null, (_, _) => CreateSubFolder(node));

        if (!isRoot)
        {
            menu.Items.Add("Переименовать папку", null, (_, _) => RenameFolder(node));
            menu.Items.Add("Удалить папку", null, (_, _) => DeleteFolder(node));
        }

        menu.Show(_treeView, e.Location);
    }

    private void CreateSubFolder(TreeNode parentNode)
    {
        BadgeStorage? storage = _storageService.CurrentStorage;
        if (storage == null)
            return;

        string? parentPath = parentNode.Tag as string ?? string.Empty;

        using InputDialog dialog = new("Создать папку", "Введите имя новой папки:", "Новая папка");
        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        string folderName = dialog.InputText;
        if (string.IsNullOrWhiteSpace(folderName))
            return;

        // Sanitize folder name
        char[] invalidChars = Path.GetInvalidFileNameChars();
        folderName = new string(folderName.Select(c => invalidChars.Contains(c) ? '_' : c).ToArray());

        string newRelativePath = string.IsNullOrEmpty(parentPath)
            ? folderName
            : Path.Combine(parentPath, folderName);

        string fullPath = Path.Combine(storage.RootPath, newRelativePath);

        if (Directory.Exists(fullPath))
        {
            MessageBox.Show("Папка с таким именем уже существует", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Directory.CreateDirectory(fullPath);
            _storageService.Refresh();

            // Select the new node after refresh
            TreeNode newNode = new(folderName)
            {
                Tag = newRelativePath
            };
            parentNode.Nodes.Add(newNode);
            parentNode.Expand();
            _treeView.SelectedNode = newNode;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка создания папки: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RenameFolder(TreeNode node)
    {
        BadgeStorage? storage = _storageService.CurrentStorage;
        if (storage == null)
            return;

        string? relativePath = node.Tag as string;
        if (string.IsNullOrEmpty(relativePath))
            return; // Cannot rename root

        string currentName = node.Text;

        using InputDialog dialog = new("Переименование", "Введите новое имя папки:", currentName);
        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        string newName = dialog.InputText;
        if (string.IsNullOrWhiteSpace(newName) || newName == currentName)
            return;

        // Sanitize folder name
        char[] invalidChars = Path.GetInvalidFileNameChars();
        newName = new string(newName.Select(c => invalidChars.Contains(c) ? '_' : c).ToArray());

        string parentPath = Path.GetDirectoryName(relativePath) ?? string.Empty;
        string newRelativePath = string.IsNullOrEmpty(parentPath)
            ? newName
            : Path.Combine(parentPath, newName);

        string oldFullPath = Path.Combine(storage.RootPath, relativePath);
        string newFullPath = Path.Combine(storage.RootPath, newRelativePath);

        if (Directory.Exists(newFullPath))
        {
            MessageBox.Show("Папка с таким именем уже существует", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Directory.Move(oldFullPath, newFullPath);
            _storageService.Refresh();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка переименования: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteFolder(TreeNode node)
    {
        BadgeStorage? storage = _storageService.CurrentStorage;
        if (storage == null)
            return;

        string? relativePath = node.Tag as string;
        if (string.IsNullOrEmpty(relativePath))
            return; // Cannot delete root

        string folderName = node.Text;
        string fullPath = Path.Combine(storage.RootPath, relativePath);

        // Check if folder is empty
        bool isEmpty = true;
        try
        {
            isEmpty = !Directory.EnumerateFileSystemEntries(fullPath).Any();
        }
        catch { }

        string message = isEmpty
            ? $"Удалить папку '{folderName}'?"
            : $"Удалить папку '{folderName}' и всё её содержимое?";

        DialogResult result = MessageBox.Show(
            message,
            "Подтверждение удаления",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (result != DialogResult.Yes)
            return;

        try
        {
            Directory.Delete(fullPath, true);
            _storageService.Refresh();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnDragEnter(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
            e.Effect = DragDropEffects.Copy;
    }

    private void OnDragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(DataFormats.FileDrop) != true)
            return;

        string[]? files = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (files == null)
            return;

        string? targetPath = _treeView.SelectedNode?.Tag as string ?? string.Empty;

        foreach (string file in files.Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                string name = Path.GetFileNameWithoutExtension(file);
                _storageService.ImportFile(file, targetPath, name);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка импорта '{file}': {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private static Bitmap CreateThumbnail(Bitmap source, int size)
    {
        float ratio = Math.Min((float)size / source.Width, (float)size / source.Height);
        int newWidth = Math.Max(1, (int)(source.Width * ratio));
        int newHeight = Math.Max(1, (int)(source.Height * ratio));

        Bitmap thumbnail = new(size, size);
        using (Graphics g = Graphics.FromImage(thumbnail))
        {
            g.Clear(Color.White);
            int offsetX = (size - newWidth) / 2;
            int offsetY = (size - newHeight) / 2;
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(source, offsetX, offsetY, newWidth, newHeight);
        }

        return thumbnail;
    }

    private void ClearThumbnails()
    {
        foreach (Bitmap bmp in _thumbnails.Values)
            bmp.Dispose();
        _thumbnails.Clear();
    }

    /// <summary>
    /// Disposes the control.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _storageService.StorageChanged -= OnStorageChanged;
            ClearThumbnails();
            _imageList.Dispose();
            _templateImage?.Dispose();
            _templatePreview.Image?.Dispose();
        }
        base.Dispose(disposing);
    }
}
