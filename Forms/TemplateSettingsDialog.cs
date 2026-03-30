using BadgesBase.Models;
using BadgesBase.Services;

namespace BadgesBase.Forms;

/// <summary>
/// Dialog for configuring print template settings.
/// </summary>
public class TemplateSettingsDialog : Form
{
    private readonly ConfigurationService _configService;
    private RadioButton _rbMm = null!;
    private RadioButton _rbPixels = null!;
    private NumericUpDown _numDpi = null!;
    private NumericUpDown _numWidth = null!;
    private NumericUpDown _numHeight = null!;
    private NumericUpDown _numMarginLeft = null!;
    private NumericUpDown _numMarginTop = null!;
    private NumericUpDown _numGapX = null!;
    private NumericUpDown _numGapY = null!;

    /// <summary>
    /// Initializes a new instance of the <see cref="TemplateSettingsDialog"/> class.
    /// </summary>
    /// <param name="configService">The configuration service.</param>
    public TemplateSettingsDialog(ConfigurationService configService)
    {
        ArgumentNullException.ThrowIfNull(configService);
        _configService = configService;
        InitializeComponent();
        LoadSettings();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Text = "Настройки шаблона печати";
        Size = new Size(320, 420);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        int y = 20;

        // Unit selection
        Label lblUnit = new() { Text = "Единицы измерения:", Location = new Point(20, y), AutoSize = true };
        Controls.Add(lblUnit);
        y += 25;

        _rbMm = new RadioButton
        {
            Text = "Миллиметры",
            Location = new Point(20, y),
            Checked = true,
            Width = 120
        };
        _rbMm.CheckedChanged += OnUnitChanged;
        Controls.Add(_rbMm);

        _rbPixels = new RadioButton
        {
            Text = "Пиксели",
            Location = new Point(150, y),
            Width = 100
        };
        Controls.Add(_rbPixels);
        y += 35;

        // DPI
        Label lblDpi = new() { Text = "DPI:", Location = new Point(20, y), AutoSize = true };
        Controls.Add(lblDpi);

        _numDpi = new NumericUpDown
        {
            Location = new Point(150, y),
            Width = 120,
            Minimum = 72,
            Maximum = 1200,
            Value = 300
        };
        Controls.Add(_numDpi);
        y += 35;

        // Width
        Label lblWidth = new() { Text = "Ширина:", Location = new Point(20, y), AutoSize = true };
        Controls.Add(lblWidth);

        _numWidth = new NumericUpDown
        {
            Location = new Point(150, y),
            Width = 120,
            Minimum = 10,
            Maximum = 5000,
            Value = 210
        };
        Controls.Add(_numWidth);
        y += 35;

        // Height
        Label lblHeight = new() { Text = "Высота:", Location = new Point(20, y), AutoSize = true };
        Controls.Add(lblHeight);

        _numHeight = new NumericUpDown
        {
            Location = new Point(150, y),
            Width = 120,
            Minimum = 10,
            Maximum = 5000,
            Value = 297
        };
        Controls.Add(_numHeight);
        y += 35;

        // Margins
        Label lblMarginLeft = new() { Text = "Отступ слева:", Location = new Point(20, y), AutoSize = true };
        Controls.Add(lblMarginLeft);

        _numMarginLeft = new NumericUpDown
        {
            Location = new Point(150, y),
            Width = 120,
            Minimum = 0,
            Maximum = 500,
            Value = 10
        };
        Controls.Add(_numMarginLeft);
        y += 35;

        Label lblMarginTop = new() { Text = "Отступ сверху:", Location = new Point(20, y), AutoSize = true };
        Controls.Add(lblMarginTop);

        _numMarginTop = new NumericUpDown
        {
            Location = new Point(150, y),
            Width = 120,
            Minimum = 0,
            Maximum = 500,
            Value = 10
        };
        Controls.Add(_numMarginTop);
        y += 35;

        // Gaps
        Label lblGapX = new() { Text = "Промежуток X:", Location = new Point(20, y), AutoSize = true };
        Controls.Add(lblGapX);

        _numGapX = new NumericUpDown
        {
            Location = new Point(150, y),
            Width = 120,
            Minimum = 0,
            Maximum = 500,
            Value = 5
        };
        Controls.Add(_numGapX);
        y += 35;

        Label lblGapY = new() { Text = "Промежуток Y:", Location = new Point(20, y), AutoSize = true };
        Controls.Add(lblGapY);

        _numGapY = new NumericUpDown
        {
            Location = new Point(150, y),
            Width = 120,
            Minimum = 0,
            Maximum = 500,
            Value = 5
        };
        Controls.Add(_numGapY);
        y += 45;

        // Buttons
        Button btnOK = new()
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Location = new Point(60, y),
            Width = 80
        };
        btnOK.Click += OnOK;
        Controls.Add(btnOK);

        Button btnCancel = new()
        {
            Text = "Отмена",
            DialogResult = DialogResult.Cancel,
            Location = new Point(170, y),
            Width = 80
        };
        Controls.Add(btnCancel);

        AcceptButton = btnOK;
        CancelButton = btnCancel;

        ResumeLayout(false);
    }

    private void OnUnitChanged(object? sender, EventArgs e)
    {
        bool useMm = _rbMm.Checked;
        _numDpi.Enabled = useMm;

        int dpi = (int)_numDpi.Value;
        if (dpi < 1) dpi = 300;

        if (useMm)
        {
            _numWidth.Value = Math.Clamp((int)(_numWidth.Value * 25.4m / dpi), _numWidth.Minimum, _numWidth.Maximum);
            _numHeight.Value = Math.Clamp((int)(_numHeight.Value * 25.4m / dpi), _numHeight.Minimum, _numHeight.Maximum);
            _numMarginLeft.Value = Math.Clamp((int)(_numMarginLeft.Value * 25.4m / dpi), _numMarginLeft.Minimum, _numMarginLeft.Maximum);
            _numMarginTop.Value = Math.Clamp((int)(_numMarginTop.Value * 25.4m / dpi), _numMarginTop.Minimum, _numMarginTop.Maximum);
            _numGapX.Value = Math.Clamp((int)(_numGapX.Value * 25.4m / dpi), _numGapX.Minimum, _numGapX.Maximum);
            _numGapY.Value = Math.Clamp((int)(_numGapY.Value * 25.4m / dpi), _numGapY.Minimum, _numGapY.Maximum);
        }
        else
        {
            _numWidth.Value = Math.Clamp((int)(_numWidth.Value * dpi / 25.4m), _numWidth.Minimum, _numWidth.Maximum);
            _numHeight.Value = Math.Clamp((int)(_numHeight.Value * dpi / 25.4m), _numHeight.Minimum, _numHeight.Maximum);
            _numMarginLeft.Value = Math.Clamp((int)(_numMarginLeft.Value * dpi / 25.4m), _numMarginLeft.Minimum, _numMarginLeft.Maximum);
            _numMarginTop.Value = Math.Clamp((int)(_numMarginTop.Value * dpi / 25.4m), _numMarginTop.Minimum, _numMarginTop.Maximum);
            _numGapX.Value = Math.Clamp((int)(_numGapX.Value * dpi / 25.4m), _numGapX.Minimum, _numGapX.Maximum);
            _numGapY.Value = Math.Clamp((int)(_numGapY.Value * dpi / 25.4m), _numGapY.Minimum, _numGapY.Maximum);
        }
    }

    private void LoadSettings()
    {
        PrintSettings settings = _configService.GetPrintSettings();

        _rbMm.Checked = settings.UseMillimeters;
        _rbPixels.Checked = !settings.UseMillimeters;
        _numDpi.Value = settings.Dpi;
        _numWidth.Value = settings.TemplateWidth;
        _numHeight.Value = settings.TemplateHeight;
        _numMarginLeft.Value = settings.MarginLeft;
        _numMarginTop.Value = settings.MarginTop;
        _numGapX.Value = settings.GapX;
        _numGapY.Value = settings.GapY;

        _numDpi.Enabled = settings.UseMillimeters;
    }

    private void OnOK(object? sender, EventArgs e)
    {
        PrintSettings settings = new()
        {
            UseMillimeters = _rbMm.Checked,
            Dpi = (int)_numDpi.Value,
            TemplateWidth = (int)_numWidth.Value,
            TemplateHeight = (int)_numHeight.Value,
            MarginLeft = (int)_numMarginLeft.Value,
            MarginTop = (int)_numMarginTop.Value,
            GapX = (int)_numGapX.Value,
            GapY = (int)_numGapY.Value
        };

        try
        {
            _configService.UpdatePrintSettings(settings);
            _configService.Save();
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            DialogResult = DialogResult.None;
        }
    }
}
