namespace BrowserSimplu;

public class AddKeywordForm : Form
{
    private readonly TextBox txtKeyword = new() { Dock = DockStyle.Fill };
    private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    private readonly List<string> _existing;

    // valoarea citita de MainForm dupa ShowDialog
    public string Keyword { get; private set; } = "";

    public AddKeywordForm(List<string> existing)
    {
        _existing = existing;

        Text = "Adaugare cuvant-cheie";
        ClientSize = new Size(360, 100);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        // padding mai mare in dreapta, ca sa aiba loc iconita de eroare
        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(10, 10, 30, 10) };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        fields.Controls.Add(new Label { Text = "Cuvant-cheie:", AutoSize = true, Anchor = AnchorStyles.Left });
        fields.Controls.Add(txtKeyword);

        var btnOk = new Button { Text = "OK" };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft,
        };
        buttons.Controls.AddRange([btnCancel, btnOk]);

        Controls.Add(fields);
        Controls.Add(buttons);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
        btnOk.Click += BtnOk_Click;
    }

    private void BtnOk_Click(object? sender, EventArgs e)
    {
        string keyword = txtKeyword.Text.Trim();
        string error = "";

        if (keyword.Length == 0)
            error = "Campul nu poate fi gol.";
        else if (keyword.Length > 64)
            error = "Cuvantul-cheie poate avea cel mult 64 de caractere.";
        else if (_existing.Any(k => string.Equals(k, keyword, StringComparison.OrdinalIgnoreCase)))
            error = "Cuvantul-cheie exista deja.";

        errors.SetError(txtKeyword, error);
        if (error != "")
            return;                             // formularul ramane deschis

        Keyword = keyword;
        DialogResult = DialogResult.OK;
    }
}
