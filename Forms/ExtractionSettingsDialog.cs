using BadgesBase.Models;
using BadgesBase.Services;

namespace BadgesBase.Forms;

/// <summary>
/// Dialog for configuring extraction settings.
/// </summary>
public class ExtractionSettingsDialog : Form
{
    private readonly ConfigurationService _configService;
    private NumericUpDown _numWhiteThreshold = null!;
    private NumericUpDown _numMinRegionSize = null!;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExtractionSettingsDialog"/> class.
    /// </summary>
    /// <param name="configService">The configuration service.</param>
    public ExtractionSettingsDialog(ConfigurationService configService)
    {
        ArgumentNullException.ThrowIfNull(configService);
        _configService = configService;
        InitializeComponent();
        LoadSettings();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Text = "Параметры извлечения";
        Size = new Size(320, 200);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        int y = 20;

        // White threshold
        Label lblThreshold = new()
        {
            Text = "Порог белого цвета (0-255):",
            Location = new Point(20, y),
            AutoSize = true
        };
        Controls.Add(lblThreshold);

        _numWhiteThreshold = new NumericUpDown
        {
            Location = new Point(200, y),
            Width = 80,
            Minimum = 0,
            Maximum = 255,
            Value = 250
        };
        Controls.Add(_numWhiteThreshold);
        y += 40;

        // Min region size
        Label lblRegionSize = new()
        {
            Text = "Минимальный размер региона:",
            Location = new Point(20, y),
            AutoSize = true
        };
        Controls.Add(lblRegionSize);

        _numMinRegionSize = new NumericUpDown
        {
            Location = new Point(200, y),
            Width = 80,
            Minimum = 1,
            Maximum = 10000,
            Value = 100
        };
        Controls.Add(_numMinRegionSize);
        y += 60;

        // Buttons
        Button btnOK = new()
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Location = new Point(100, y),
            Width = 80
        };
        btnOK.Click += OnOK;
        Controls.Add(btnOK);

        Button btnCancel = new()
        {
            Text = "Отмена",
            DialogResult = DialogResult.Cancel,
            Location = new Point(200, y),
            Width = 80
        };
        Controls.Add(btnCancel);

        AcceptButton = btnOK;
        CancelButton = btnCancel;

        ResumeLayout(false);
    }

    private void LoadSettings()
    {
        ExtractionSettings settings = _configService.GetExtractionSettings();
        _numWhiteThreshold.Value = settings.WhiteThreshold;
        _numMinRegionSize.Value = settings.MinRegionSize;
    }

    private void OnOK(object? sender, EventArgs e)
    {
        ExtractionSettings settings = new()
        {
            WhiteThreshold = (int)_numWhiteThreshold.Value,
            MinRegionSize = (int)_numMinRegionSize.Value
        };

        try
        {
            _configService.UpdateExtractionSettings(settings);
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
