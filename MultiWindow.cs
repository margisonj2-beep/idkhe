using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

class App : Form
{
    static readonly string Root = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "MultiWindowHelper");
    static readonly string GamesFile = Path.Combine(Root, "games.txt");
    static readonly Color Back = Color.FromArgb(24, 25, 29), Card = Color.FromArgb(38, 40, 46),
        Accent = Color.FromArgb(0, 122, 255);

    Mutex held;
    ListView accounts = new ListView();
    ImageList faces = new ImageList();
    ListBox games = new ListBox();
    TextBox user = new TextBox(), gameName = new TextBox(), gameLink = new TextBox();
    Label status = new Label();
    Button toggle;

    App()
    {
        Text = "Multi Window Helper";
        ClientSize = new Size(760, 500);
        BackColor = Back; ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        Heading("Accounts", 15); Heading("Games", 465);

        faces.ImageSize = new Size(96, 96);
        faces.ColorDepth = ColorDepth.Depth32Bit;
        accounts.SetBounds(15, 45, 435, 300);
        accounts.LargeImageList = faces;
        accounts.HideSelection = false;
        games.SetBounds(465, 45, 280, 230);
        foreach (Control c in new Control[] { accounts, games, user, gameName, gameLink })
        { c.BackColor = Card; c.ForeColor = Color.White; Controls.Add(c); }

        user.SetBounds(15, 355, 255, 27);
        Make("Add username", 280, 353, 170, AddAccount);
        Make("Remove account", 15, 390, 170, RemoveAccount);

        Label a = new Label(); a.Text = "Name"; a.SetBounds(465, 285, 60, 22);
        Label b = new Label(); b.Text = "Link"; b.SetBounds(465, 320, 60, 22);
        Controls.Add(a); Controls.Add(b);
        gameName.SetBounds(525, 283, 220, 27);
        gameLink.SetBounds(525, 318, 220, 27);
        Make("Add game", 465, 353, 135, AddGame);
        Make("Remove game", 610, 353, 135, RemoveGame);

        toggle = Make("Start multi window", 465, 390, 280, Toggle);
        Button open = Make("Open selected account", 15, 435, 730, Open);
        open.BackColor = Accent;
        status.SetBounds(15, 475, 730, 22);
        status.Text = "Close Roblox, press Start, then add your accounts. Unofficial tool.";
        Controls.Add(status);

        Directory.CreateDirectory(Root);
        LoadAccounts(); LoadGames();
    }

    void Heading(string text, int x)
    {
        Label l = new Label();
        l.Text = text; l.Font = new Font("Segoe UI", 14, FontStyle.Bold);
        l.SetBounds(x, 10, 200, 30);
        Controls.Add(l);
    }

    Button Make(string text, int x, int y, int w, EventHandler click)
    {
        Button b = new Button();
        b.Text = text; b.SetBounds(x, y, w, 34);
        b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0;
        b.BackColor = Card;
        b.Click += click;
        Controls.Add(b);
        return b;
    }

    void LoadAccounts()
    {
        accounts.Items.Clear(); faces.Images.Clear();
        foreach (string dir in Directory.GetDirectories(Root))
        {
            string name = Path.GetFileName(dir);
            Bitmap blank = new Bitmap(96, 96);
            using (Graphics g = Graphics.FromImage(blank))
            {
                g.Clear(Accent);
                g.DrawString(name.Substring(0, 1).ToUpper(), new Font("Segoe UI", 36), Brushes.White, 22, 12);
            }
            faces.Images.Add(name, blank);
            accounts.Items.Add(new ListViewItem(name, name));
            ThreadPool.QueueUserWorkItem(delegate { LoadFace(name); });
        }
    }

    // Public profile lookups only. No login or cookie is used.
    void LoadFace(string name)
    {
        try
        {
            using (WebClient web = new WebClient())
            {
                web.Headers[HttpRequestHeader.ContentType] = "application/json";
                string who = web.UploadString("https://users.roblox.com/v1/usernames/users",
                    "{\"usernames\":[\"" + name + "\"]}");
                string id = Regex.Match(who, "\"id\":(\\d+)").Groups[1].Value;
                if (id == "") return;
                string info = web.DownloadString("https://thumbnails.roblox.com/v1/users/avatar-headshot?userIds="
                    + id + "&size=150x150&format=Png");
                string url = Regex.Match(info, "\"imageUrl\":\"([^\"]+)\"").Groups[1].Value;
                if (url == "") return;
                Image face = Image.FromStream(new MemoryStream(web.DownloadData(url)));
                BeginInvoke((MethodInvoker)delegate
                {
                    int i = faces.Images.IndexOfKey(name);
                    if (i < 0) return;
                    faces.Images[i] = new Bitmap(face, 96, 96);
                    accounts.Refresh();
                });
            }
        }
        catch (Exception) { }
    }

    void AddAccount(object s, EventArgs e)
    {
        string n = user.Text.Trim();
        if (!Regex.IsMatch(n, "^[A-Za-z0-9_]{3,20}$"))
        { status.Text = "Type the account's Roblox username (not the display name)."; return; }
        Directory.CreateDirectory(Path.Combine(Root, n));
        user.Clear(); LoadAccounts();
    }

    void RemoveAccount(object s, EventArgs e)
    {
        if (accounts.SelectedItems.Count == 0) return;
        if (MessageBox.Show("Delete this saved login?", Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        try { Directory.Delete(Path.Combine(Root, accounts.SelectedItems[0].Text), true); LoadAccounts(); }
        catch (Exception) { status.Text = "Close that account's Edge window first."; }
    }

    List<string> ReadGames()
    {
        return File.Exists(GamesFile) ? new List<string>(File.ReadAllLines(GamesFile)) : new List<string>();
    }

    void LoadGames()
    {
        games.Items.Clear();
        games.Items.Add("Roblox home");
        foreach (string line in ReadGames()) games.Items.Add(line.Split('\t')[1]);
        games.SelectedIndex = 0;
    }

    void AddGame(object s, EventArgs e)
    {
        Match m = Regex.Match(gameLink.Text.Trim(), "(?:games/|^)(\\d+)");
        string n = gameName.Text.Trim().Replace("\t", " ");
        if (!m.Success || n == "") { status.Text = "Enter a name and a game link or place ID."; return; }
        File.AppendAllText(GamesFile, m.Groups[1].Value + "\t" + n + Environment.NewLine);
        gameName.Clear(); gameLink.Clear(); LoadGames();
    }

    void RemoveGame(object s, EventArgs e)
    {
        if (games.SelectedIndex < 1) return;
        List<string> all = ReadGames();
        all.RemoveAt(games.SelectedIndex - 1);
        File.WriteAllLines(GamesFile, all.ToArray());
        LoadGames();
    }

    void Open(object s, EventArgs e)
    {
        if (accounts.SelectedItems.Count == 0) { status.Text = "Click an account first."; return; }
        string url = "https://www.roblox.com/home";
        if (games.SelectedIndex > 0)
            url = "https://www.roblox.com/games/" + ReadGames()[games.SelectedIndex - 1].Split('\t')[0];
        string dir = Path.Combine(Root, accounts.SelectedItems[0].Text);
        try
        {
            Process.Start("msedge.exe", "--user-data-dir=\"" + dir + "\" --no-first-run " + url);
            status.Text = "Sign in if asked, then press Play.";
        }
        catch (Exception) { status.Text = "Could not start Microsoft Edge."; }
    }

    void Toggle(object s, EventArgs e)
    {
        if (held != null)
        {
            held.Dispose(); held = null;
            toggle.Text = "Start multi window"; toggle.BackColor = Card;
            return;
        }
        if (Process.GetProcessesByName("RobloxPlayerBeta").Length > 0)
        { status.Text = "Close Roblox first (check the tray)."; return; }
        held = new Mutex(true, "ROBLOX_singletonEvent");
        toggle.Text = "Multi window is ON"; toggle.BackColor = Color.SeaGreen;
    }

    [STAThread]
    static void Main()
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
        Application.EnableVisualStyles();
        Application.Run(new App());
    }
}
