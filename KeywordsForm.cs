using Microsoft.Data.Sqlite;

namespace BrowserSimplu;

public class KeywordsForm : Form
{
    private readonly ListBox lstKeywords = new() { Dock = DockStyle.Fill };
    private readonly Button btnDelete = new() { Text = "Sterge", AutoSize = true };

    public KeywordsForm()
    {
        Text = "Cuvinte-cheie";
        ClientSize = new Size(300, 320);
        StartPosition = FormStartPosition.CenterParent;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40 };
        buttons.Controls.Add(btnDelete);

        Controls.Add(lstKeywords);
        Controls.Add(buttons);

        Load += KeywordsForm_Load;
        btnDelete.Click += BtnDelete_Click;
    }

    private async void KeywordsForm_Load(object? sender, EventArgs e)
    {
        try
        {
            foreach (string keyword in await KeywordRepository.Instance.GetAllAsync())
                lstKeywords.Items.Add(keyword);
        }
        catch (SqliteException ex)
        {
            MessageBox.Show("Lista nu a putut fi citita: " + ex.Message, "Eroare",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (lstKeywords.SelectedItem is not string keyword)
        {
            MessageBox.Show("Selecteaza un cuvant-cheie.", "Stergere");
            return;
        }

        var answer = MessageBox.Show($"Stergi \"{keyword}\"?", "Confirmare",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes)
            return;

        btnDelete.Enabled = false;
        try
        {
            if (await KeywordRepository.Instance.DeleteAsync(keyword))
                lstKeywords.Items.Remove(keyword);
        }
        catch (SqliteException ex)
        {
            MessageBox.Show("Cuvantul nu a putut fi sters: " + ex.Message, "Eroare",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnDelete.Enabled = true;
        }
    }
}
