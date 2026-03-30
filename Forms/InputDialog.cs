namespace BadgesBase.Forms;

/// <summary>
/// Simple input dialog for text entry.
/// </summary>
public class InputDialog : Form
{
    private TextBox _textBox = null!;

    /// <summary>
    /// Gets the entered text.
    /// </summary>
    public string InputText => _textBox.Text;

    /// <summary>
    /// Initializes a new instance of the <see cref="InputDialog"/> class.
    /// </summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="prompt">The prompt text.</param>
    /// <param name="defaultValue">The default value.</param>
    public InputDialog(string title, string prompt, string defaultValue = "")
    {
        InitializeComponent(title, prompt, defaultValue);
    }

    private void InitializeComponent(string title, string prompt, string defaultValue)
    {
        SuspendLayout();

        Text = title;
        Size = new Size(400, 150);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        Label lblPrompt = new()
        {
            Text = prompt,
            Location = new Point(10, 10),
            AutoSize = true
        };
        Controls.Add(lblPrompt);

        _textBox = new TextBox
        {
            Text = defaultValue,
            Location = new Point(10, 35),
            Width = 360
        };
        Controls.Add(_textBox);

        Button btnOK = new()
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Location = new Point(110, 70),
            Width = 80
        };
        Controls.Add(btnOK);

        Button btnCancel = new()
        {
            Text = "Отмена",
            DialogResult = DialogResult.Cancel,
            Location = new Point(210, 70),
            Width = 80
        };
        Controls.Add(btnCancel);

        AcceptButton = btnOK;
        CancelButton = btnCancel;

        ResumeLayout(false);
    }
}
