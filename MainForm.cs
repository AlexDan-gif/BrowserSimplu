using Microsoft.Data.Sqlite;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace BrowserSimplu;

public class MainForm : Form
{
    private const string HomeUrl = "https://www.wikipedia.org";

    private readonly WebView2 webView = new() { Dock = DockStyle.Fill };
    private readonly ToolStripButton btnBack = new() { Text = "Back", Enabled = false };
    private readonly ToolStripButton btnForward = new() { Text = "Forward", Enabled = false };
    private readonly ToolStripButton btnHome = new() { Text = "Home" };
    private readonly ToolStripButton btnGo = new() { Text = "Go" };
    private readonly ToolStripTextBox txtAddress = new() { AutoSize = false, Width = 500 };

    // lista folosita la blocare; se incarca din baza de date
    private List<string> _keywords = new();

    public MainForm()
    {
        Text = "Browser simplu";
        ClientSize = new Size(1000, 650);
        StartPosition = FormStartPosition.CenterScreen;

        btnBack.Image = Image.FromFile("Icons/back.png");
        btnForward.Image = Image.FromFile("Icons/forward.png");
        btnHome.Image = Image.FromFile("Icons/home.png");
        btnGo.Image = Image.FromFile("Icons/go.png");

        var toolStrip = new ToolStrip();
        toolStrip.Items.AddRange([btnBack, btnForward, btnHome, txtAddress, btnGo]);
        foreach (ToolStripItem item in toolStrip.Items)
            item.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;

        var menuView = new ToolStripMenuItem("Vizualizare / Stergere");
        var menuAdd = new ToolStripMenuItem("Adaugare");
        var menuLog = new ToolStripMenuItem("Jurnal pagini blocate");
        var menuKeywords = new ToolStripMenuItem("Cuvinte-cheie");
        menuKeywords.DropDownItems.AddRange([menuView, menuAdd, menuLog]);
        var menuStrip = new MenuStrip();
        menuStrip.Items.Add(menuKeywords);

        Controls.Add(webView);          // Fill: se adauga primul
        Controls.Add(toolStrip);
        Controls.Add(menuStrip);
        MainMenuStrip = menuStrip;

        Load += MainForm_Load;
        btnBack.Click += BtnBack_Click;
        btnForward.Click += BtnForward_Click;
        btnHome.Click += BtnHome_Click;
        btnGo.Click += BtnGo_Click;
        txtAddress.KeyDown += TxtAddress_KeyDown;
        menuView.Click += MenuView_Click;
        menuAdd.Click += MenuAdd_Click;
        menuLog.Click += MenuLog_Click;
    }

    private async void MainForm_Load(object? sender, EventArgs e)
    {
        try
        {
            await KeywordRepository.Instance.InitializeAsync();
            _keywords = await KeywordRepository.Instance.GetAllAsync();
        }
        catch (SqliteException ex)
        {
            ShowDbError(ex);
        }

        await webView.EnsureCoreWebView2Async();
        webView.CoreWebView2.NavigationStarting += CoreWebView2_NavigationStarting;
        webView.CoreWebView2.NavigationCompleted += CoreWebView2_NavigationCompleted;
        webView.CoreWebView2.Navigate(HomeUrl);
    }

    // ---------- navigare ----------

    private void BtnGo_Click(object? sender, EventArgs e)
    {
        GoToAddress();
    }

    private void TxtAddress_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;      // fara sunetul de "ding"
            GoToAddress();
        }
    }

    private void GoToAddress()
    {
        if (webView.CoreWebView2 is null)
            return;                         // inca nu s-a terminat initializarea

        string address = txtAddress.Text.Trim();
        if (address.Length == 0)
        {
            MessageBox.Show("Introdu o adresa.", "Adresa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!address.Contains("://"))
            address = "https://" + address;

        if (!Uri.TryCreate(address, UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            MessageBox.Show("Adresa nu este valida. Foloseste o adresa http sau https, de exemplu www.umfst.ro.",
                "Adresa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        webView.CoreWebView2.Navigate(uri.ToString());
    }

    private void BtnBack_Click(object? sender, EventArgs e)
    {
        if (webView.CanGoBack)
            webView.GoBack();
    }

    private void BtnForward_Click(object? sender, EventArgs e)
    {
        if (webView.CanGoForward)
            webView.GoForward();
    }

    private void BtnHome_Click(object? sender, EventArgs e)
    {
        if (webView.CoreWebView2 is not null)
            webView.CoreWebView2.Navigate(HomeUrl);
    }

    private void CoreWebView2_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        btnBack.Enabled = webView.CanGoBack;
        btnForward.Enabled = webView.CanGoForward;
        txtAddress.Text = webView.Source.ToString();
    }

    // ---------- blocare ----------

    private async void CoreWebView2_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        string url = e.Uri;
        string? found = null;
        foreach (string keyword in _keywords)
        {
            if (url.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                found = keyword;
                break;
            }
        }

        if (found is null)
            return;

        e.Cancel = true;

        try
        {
            await KeywordRepository.Instance.AddLogAsync(url, found);
        }
        catch (SqliteException ex)
        {
            ShowDbError(ex);
        }

        // mesajul se afiseaza dupa ce iese handler-ul, ca sa nu tina WebView2 pe loc
        BeginInvoke(() =>
        {
            MessageBox.Show($"Pagina a fost blocata.\nAdresa contine cuvantul-cheie \"{found}\".",
                "Pagina blocata", MessageBoxButtons.OK, MessageBoxIcon.Stop);
        });
    }

    // ---------- meniul Cuvinte-cheie ----------

    private async void MenuView_Click(object? sender, EventArgs e)
    {
        using var dlg = new KeywordsForm();
        dlg.ShowDialog(this);
        await ReloadKeywordsAsync();        // poate s-a sters ceva
    }

    private async void MenuAdd_Click(object? sender, EventArgs e)
    {
        using var dlg = new AddKeywordForm(_keywords);
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            bool added = await KeywordRepository.Instance.AddAsync(dlg.Keyword);
            if (!added)
                MessageBox.Show("Cuvantul-cheie exista deja.", "Adaugare");
        }
        catch (SqliteException ex)
        {
            ShowDbError(ex);
        }
        await ReloadKeywordsAsync();
    }

    private void MenuLog_Click(object? sender, EventArgs e)
    {
        using var dlg = new LogForm();
        dlg.ShowDialog(this);
    }

    private async Task ReloadKeywordsAsync()
    {
        try
        {
            _keywords = await KeywordRepository.Instance.GetAllAsync();
        }
        catch (SqliteException ex)
        {
            ShowDbError(ex);
        }
    }

    private void ShowDbError(SqliteException ex)
    {
        MessageBox.Show("Eroare la baza de date: " + ex.Message, "Eroare",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
