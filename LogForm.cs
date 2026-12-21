using Microsoft.Data.Sqlite;

namespace BrowserSimplu;


public class LogForm : Form
{
    private readonly ListBox lstLog = new() { Dock = DockStyle.Fill, HorizontalScrollbar = true };

    public LogForm()
    {
        Text = "Pagini blocate";
        ClientSize = new Size(600, 300);
        StartPosition = FormStartPosition.CenterParent;
        Controls.Add(lstLog);
        Load += LogForm_Load;
    }

    private async void LogForm_Load(object? sender, EventArgs e)
    {
        try
        {
            List<string> items = await KeywordRepository.Instance.GetLogAsync();
            if (items.Count == 0)
                lstLog.Items.Add("Nicio pagina blocata.");
            foreach (string item in items)
                lstLog.Items.Add(item);
        }
        catch (SqliteException ex)
        {
            MessageBox.Show("Jurnalul nu a putut fi citit: " + ex.Message, "Eroare",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
