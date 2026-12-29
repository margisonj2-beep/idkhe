using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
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
    static readonly Color Back = Color.FromArgb(9, 9, 11), Card = Color.FromArgb(20, 20, 23),
        Line = Color.FromArgb(38, 38, 43), Grey = Color.FromArgb(138, 138, 147),
        Lime = Color.FromArgb(163, 230, 53), Ink = Color.FromArgb(12, 20, 2);

    Mutex held;
    Label status = new Label();
    Dictionary<string, Image> faces = new Dictionary<string, Image>();
    List<KeyValuePair<Rectangle, Action>> hits = new List<KeyValuePair<Rectangle, Action>>();
    Dictionary<string, Image> icons = new Dictionary<string, Image>();
    string acc = "";
    int game = 0, accTop = 0, gameTop = 0, fps = 60;
    bool low = false;

    App()
    {
        Text = "Multi Window Helper";
        ClientSize = new Size(1100, 680);
        BackColor = Back; DoubleBuffered = true;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        status.SetBounds(32, 650, 780, 24); status.ForeColor = Grey;
        status.Text = "Close Roblox, turn on multi window, then add your accounts. Unofficial tool.";
        Controls.Add(status);
        Directory.CreateDirectory(Root);
        foreach (string a in Accounts()) LoadFace(a);
        if (Accounts().Count > 0) acc = Accounts()[0];
        status.BackColor = Back;
    }

    List<string> Accounts()
    {
        List<string> l = new List<string>();
        foreach (string d in Directory.GetDirectories(Root)) l.Add(Path.GetFileName(d));
        return l;
    }

    List<string> ReadGames()
    {
        return File.Exists(GamesFile) ? new List<string>(File.ReadAllLines(GamesFile)) : new List<string>();
    }

    string GameName(int i) { return i == 0 ? "Roblox home" : ReadGames()[i - 1].Split('\t')[1]; }

    static GraphicsPath Round(Rectangle r, int radius)
    {
        int d = radius * 2;
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    void Box(Graphics g, Rectangle r, int radius, Color fill, Color edge)
    {
        using (GraphicsPath p = Round(r, radius))
        using (SolidBrush b = new SolidBrush(fill))
        using (Pen pen = new Pen(edge))
        { g.FillPath(b, p); g.DrawPath(pen, p); }
    }

    void Write(Graphics g, string t, Rectangle r, float size, Color c, bool bold, bool centre)
    {
        using (Font f = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular))
            TextRenderer.DrawText(g, t, f, r, c, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix | (centre ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
    }

    void Hit(Rectangle r, Action a) { hits.Add(new KeyValuePair<Rectangle, Action>(r, a)); }

    void Pill(Graphics g, Rectangle r, string t, Color fill, Color ink, float size, Action a)
    {
        Box(g, r, r.Height / 2, fill, fill);
        Write(g, t, r, size, ink, true, true);
        Hit(r, a);
    }

    void Face(Graphics g, string name, Rectangle r)
    {
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(r);
            Color[] colors = { Color.SteelBlue, Color.HotPink, Color.Goldenrod, Color.MediumSeaGreen, Color.MediumPurple };
            using (SolidBrush b = new SolidBrush(colors[name.Length % 5])) g.FillPath(b, p);
            if (faces.ContainsKey(name))
            {
                Region old = g.Clip; g.SetClip(p); g.DrawImage(faces[name], r); g.Clip = old;
            }
            else Write(g, name.Substring(0, 1).ToUpper(), r, r.Height / 3f, Color.White, true, true);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        hits.Clear();
        for (int w = 60; w > 4; w -= 14)
            using (Pen glow = new Pen(Color.FromArgb(22, Lime), w))
            {
                g.DrawBezier(glow, 0, 560, 60, 660, 180, 690, 300, 690);
                g.DrawBezier(glow, 760, 690, 840, 560, 1060, 640, 1110, 420);
                g.DrawLine(glow, 790, 70, 870, -10);
            }
        for (int i = 0; i < 4; i++)
            Box(g, new Rectangle(28 + (i % 2) * 17, 22 + (i / 2) * 17, 14, 14), 3, Lime, Lime);
        Write(g, "Multi", new Rectangle(68, 20, 80, 36), 17, Color.White, true, false);
        Write(g, "Window", new Rectangle(123, 20, 120, 36), 17, Lime, true, false);
        Box(g, new Rectangle(360, 20, 100, 36), 18, Color.FromArgb(26, 32, 16), Lime);
        Write(g, "\u2302  Home", new Rectangle(360, 20, 100, 36), 10, Color.White, true, true);
        Pill(g, new Rectangle(476, 20, 100, 36), "About", Back, Grey, 10, delegate
        { MessageBox.Show("MultiWindow is an unofficial tool, not made or supported by Roblox.", "About"); });
        Pill(g, new Rectangle(866, 20, 206, 36), held == null ? "Multi window: off" : "\u25CF  Multi window: on",
            Card, held == null ? Grey : Lime, 10, ToggleMulti);
        Write(g, "Who\u2019s", new Rectangle(28, 76, 200, 50), 27, Color.White, true, false);
        Write(g, "playing?", new Rectangle(140, 76, 260, 50), 27, Lime, true, false);
        Write(g, "Choose an account to get started!", new Rectangle(30, 126, 500, 24), 10, Grey, false, false);

        List<string> all = Accounts();
        for (int i = 0; i < 5 && accTop + i <= all.Count; i++)
        {
            Rectangle r = new Rectangle(32 + i * 154, 164, 142, 150);
            if (accTop + i == all.Count)
            {
                Box(g, r, 24, Back, Line);
                Write(g, "+ Add", r, 13, Grey, false, true);
                Hit(r, AddAccount);
                break;
            }
            string n = all[accTop + i];
            Box(g, r, 24, n == acc ? Color.FromArgb(26, 42, 12) : Card, n == acc ? Lime : Line);
            if (n == acc) { Glow(g, r, 24); Write(g, "\u2714", new Rectangle(r.Right - 34, r.Y + 8, 26, 24), 12, Lime, true, true); }
            Face(g, n, new Rectangle(r.X + 35, r.Y + 20, 72, 72));
            Write(g, n, new Rectangle(r.X + 6, r.Y + 100, 130, 24), 10, Color.White, true, true);
            Write(g, n == acc ? "Selected" : "Saved", new Rectangle(r.X + 6, r.Y + 122, 130, 20), 9, n == acc ? Lime : Grey, false, true);
            Hit(r, delegate { acc = n; });
        }

        Write(g, "\u2605  Favourites", new Rectangle(28, 340, 200, 30), 14, Color.White, true, false);
        Pill(g, new Rectangle(668, 340, 120, 30), "+ Add game", Back, Lime, 10, AddGame);
        int count = ReadGames().Count + 1;
        for (int i = 0; i < 4 && gameTop + i < count; i++)
        {
            int index = gameTop + i;
            Rectangle r = new Rectangle(32, 382 + i * 66, 758, 56);
            Box(g, r, 18, Card, index == game ? Lime : Line);
            if (index == game) Glow(g, r, 18);
            Write(g, "\u2605", new Rectangle(r.X + 14, r.Y, 36, 56), 15, index == game ? Lime : Grey, false, true);
            Rectangle pic = new Rectangle(r.X + 60, r.Y + 6, 44, 44);
            Image icon = Icon(index);
            if (icon != null) g.DrawImage(icon, pic); else Box(g, pic, 8, Line, Line);
            Write(g, GameName(index), new Rectangle(r.X + 118, r.Y + 6, 440, 24), 11, Color.White, true, false);
            Write(g, index == 0 ? "Your Roblox home page" : "Saved favourite", new Rectangle(r.X + 118, r.Y + 30, 440, 20), 9, Grey, false, false);
            Hit(r, delegate { game = index; });
            Pill(g, new Rectangle(r.Right - 120, r.Y + 11, 60, 34), "\u25B6", Color.FromArgb(26, 42, 12), Lime, 11,
                delegate { game = index; Play(); });
            if (index > 0)
                Pill(g, new Rectangle(r.Right - 50, r.Y + 11, 34, 34), "\u2715", Card, Grey, 9, delegate
                {
                    if (MessageBox.Show("Remove this game?", Text, MessageBoxButtons.YesNo) == DialogResult.Yes)
                    { game = index; RemoveGame(); }
                });
        }

        Box(g, new Rectangle(814, 80, 258, 586), 24, Card, Line);
        Write(g, "Ready to", new Rectangle(834, 94, 110, 30), 14, Color.White, true, false);
        Write(g, "launch", new Rectangle(910, 94, 110, 30), 14, Lime, true, false);
        if (acc != "")
        {
            Glow(g, new Rectangle(893, 138, 100, 100), 50);
            Face(g, acc, new Rectangle(893, 138, 100, 100));
            Write(g, acc, new Rectangle(824, 248, 238, 30), 14, Color.White, true, true);
            Pill(g, new Rectangle(883, 282, 120, 26), "Remove", Card, Grey, 9, RemoveAccount);
        }
        Row(g, 322, "Game", GameName(game), delegate { });
        Row(g, 366, "Max FPS (click)", fps.ToString(), delegate
        {
            int next = fps == 30 ? 60 : fps == 60 ? 120 : fps == 120 ? 240 : 30;
            if (SetFps(next)) { fps = next; low = false; }
        });
        Row(g, 410, "Low-power", "", delegate
        { if (SetFps(low ? fps : 15)) low = !low; });
        Box(g, new Rectangle(1000, 420, 48, 24), 12, low ? Lime : Line, Line);
        Box(g, new Rectangle(low ? 1026 : 1003, 423, 18, 18), 9, Color.White, Color.White);
        Row(g, 454, "Game info", "View \u203A", GameInfo);
        Row(g, 498, "Web settings", "Open \u203A", delegate { Browse("https://www.roblox.com/my/account"); });
        Write(g, "Opens in your browser first", new Rectangle(824, 564, 238, 24), 9, Grey, false, true);
        Glow(g, new Rectangle(834, 594, 218, 52), 26);
        Pill(g, new Rectangle(834, 594, 218, 52), "\u25B6  Play", Lime, Ink, 14, Play);
    }

    void Glow(Graphics g, Rectangle r, int radius)
    {
        for (int w = 12; w > 1; w -= 3)
            using (GraphicsPath p = Round(r, radius))
            using (Pen pen = new Pen(Color.FromArgb(34, Lime), w)) g.DrawPath(pen, p);
    }

    // Public game icon. No login is used.
    Image Icon(int index)
    {
        if (index == 0) return null;
        string place = ReadGames()[index - 1].Split('\t')[0];
        if (icons.ContainsKey(place)) return icons[place];
        icons[place] = null;
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                using (WebClient web = new WebClient())
                {
                    string json = web.DownloadString("https://thumbnails.roblox.com/v1/places/gameicons?placeIds="
                        + place + "&size=150x150&format=Png");
                    Image image = Image.FromStream(new MemoryStream(web.DownloadData(
                        Regex.Match(json, "\"imageUrl\":\"([^\"]+)\"").Groups[1].Value)));
                    BeginInvoke((MethodInvoker)delegate { icons[place] = image; Invalidate(); });
                }
            }
            catch (Exception) { }
        });
        return null;
    }

    void Row(Graphics g, int y, string key, string value, Action a)
    {
        using (Pen pen = new Pen(Line)) g.DrawLine(pen, 834, y, 1052, y);
        Write(g, key, new Rectangle(830, y + 6, 120, 32), 10, Grey, false, false);
        Write(g, value, new Rectangle(948, y + 6, 108, 32), 10, Color.White, false, false);
        Hit(new Rectangle(834, y, 218, 44), a);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        for (int i = hits.Count - 1; i >= 0; i--)
            if (hits[i].Key.Contains(e.Location)) { hits[i].Value(); Invalidate(); return; }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        int step = e.Delta > 0 ? -1 : 1;
        if (e.Y < 330) accTop = Math.Max(0, Math.Min(Accounts().Count - 4, accTop + step));
        else gameTop = Math.Max(0, Math.Min(ReadGames().Count - 3, gameTop + step));
        Invalidate();
    }

    string Ask(string title)
    {
        using (Form f = new Form())
        {
            f.Text = title; f.ClientSize = new Size(380, 90);
            f.StartPosition = FormStartPosition.CenterParent;
            TextBox t = new TextBox(); t.SetBounds(12, 14, 356, 27);
            Button ok = new Button(); ok.Text = "OK"; ok.SetBounds(278, 50, 90, 30);
            ok.DialogResult = DialogResult.OK; f.AcceptButton = ok;
            f.Controls.Add(t); f.Controls.Add(ok);
            return f.ShowDialog(this) == DialogResult.OK ? t.Text.Trim() : "";
        }
    }

    void AddAccount()
    {
        string n = Ask("Roblox username (not display name)");
        if (!Regex.IsMatch(n, "^[A-Za-z0-9_]{3,20}$")) return;
        Directory.CreateDirectory(Path.Combine(Root, n));
        acc = n; LoadFace(n);
    }

    void RemoveAccount()
    {
        if (MessageBox.Show("Delete this saved login?", Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        try { Directory.Delete(Path.Combine(Root, acc), true); acc = ""; accTop = 0; }
        catch (Exception) { status.Text = "Close that account's Edge window first."; }
    }

    void AddGame()
    {
        Match m = Regex.Match(Ask("Paste the game link or place ID"), "(?:games/|^)(\\d+)");
        if (!m.Success) return;
        string n = Ask("Name for this game").Replace("\t", " ");
        if (n != "") File.AppendAllText(GamesFile, m.Groups[1].Value + "\t" + n + Environment.NewLine);
    }

    void RemoveGame()
    {
        List<string> all = ReadGames();
        all.RemoveAt(game - 1);
        File.WriteAllLines(GamesFile, all.ToArray());
        game = 0; gameTop = 0;
    }

    void Browse(string url)
    {
        if (acc == "") { status.Text = "Add an account first."; return; }
        try
        {
            Process.Start("msedge.exe", "--user-data-dir=\"" + Path.Combine(Root, acc) + "\" --no-first-run " + url);
            status.Text = "Sign in if asked.";
        }
        catch (Exception) { status.Text = "Could not start Microsoft Edge."; }
    }

    void Play()
    {
        Browse(game == 0 ? "https://www.roblox.com/home"
            : "https://www.roblox.com/games/" + ReadGames()[game - 1].Split('\t')[0]);
    }

    void ToggleMulti()
    {
        if (held != null) { held.Dispose(); held = null; return; }
        if (Process.GetProcessesByName("RobloxPlayerBeta").Length > 0)
        { status.Text = "Close Roblox first (check the tray)."; return; }
        held = new Mutex(true, "ROBLOX_singletonEvent");
    }

    // Public profile picture. No login or cookie is used.
    void LoadFace(string name)
    {
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                using (WebClient web = new WebClient())
                {
                    web.Headers[HttpRequestHeader.ContentType] = "application/json";
                    string id = Num(web.UploadString("https://users.roblox.com/v1/usernames/users",
                        "{\"usernames\":[\"" + name + "\"]}"), "id");
                    string json = web.DownloadString("https://thumbnails.roblox.com/v1/users/avatar-headshot?userIds="
                        + id + "&size=150x150&format=Png");
                    Image face = Image.FromStream(new MemoryStream(web.DownloadData(
                        Regex.Match(json, "\"imageUrl\":\"([^\"]+)\"").Groups[1].Value)));
                    BeginInvoke((MethodInvoker)delegate { faces[name] = face; Invalidate(); });
                }
            }
            catch (Exception) { }
        });
    }

    // Changes Roblox's own frame rate setting. Applies to every window on this PC.
    bool SetFps(int value)
    {
        if (Process.GetProcessesByName("RobloxPlayerBeta").Length > 0)
        { status.Text = "Close all Roblox windows before changing FPS."; return false; }
        try
        {
            string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Roblox\\GlobalBasicSettings_13.xml");
            string xml = File.ReadAllText(file);
            Regex r = new Regex("(<int name=\"FramerateCap\">)-?\\d+(</int>)");
            if (!r.IsMatch(xml)) { status.Text = "Set Maximum Frame Rate once in Roblox's menu, then retry."; return false; }
            File.WriteAllText(file, r.Replace(xml, "${1}" + value + "${2}"));
            status.Text = "Max FPS set to " + value + "."; return true;
        }
        catch (Exception) { status.Text = "Could not change Roblox settings. Open Roblox once first."; }
        return false;
    }

    // Public data: game details and which of its badges the account has.
    void GameInfo()
    {
        if (acc == "" || game < 1)
        { status.Text = "Click an account and a saved game first."; return; }
        string name = acc;
        string place = ReadGames()[game - 1].Split('\t')[0];
        try
        {
            using (WebClient web = new WebClient())
            {
                web.Encoding = System.Text.Encoding.UTF8;
                string universe = Num(web.DownloadString("https://apis.roblox.com/universes/v1/places/" + place + "/universe"), "universeId");
                string game = web.DownloadString("https://games.roblox.com/v1/games?universeIds=" + universe);
                web.Headers[HttpRequestHeader.ContentType] = "application/json";
                string user = Num(web.UploadString("https://users.roblox.com/v1/usernames/users", "{\"usernames\":[\"" + name + "\"]}"), "id");
                string list = web.DownloadString("https://badges.roblox.com/v1/universes/" + universe + "/badges?limit=100");
                Dictionary<string, string> badges = new Dictionary<string, string>();
                foreach (Match m in Regex.Matches(list, "\\{\"id\":(\\d+),\"name\":\"((?:[^\"\\\\]|\\\\.)*)\""))
                    badges[m.Groups[1].Value] = Regex.Unescape(m.Groups[2].Value);
                List<string> owned = new List<string>();
                if (badges.Count > 0)
                {
                    string got = web.DownloadString("https://badges.roblox.com/v1/users/" + user + "/badges/awarded-dates?badgeIds="
                        + string.Join(",", new List<string>(badges.Keys).ToArray()));
                    foreach (Match m in Regex.Matches(got, "\"badgeId\":(\\d+)"))
                        if (badges.ContainsKey(m.Groups[1].Value)) owned.Add(badges[m.Groups[1].Value]);
                }
                MessageBox.Show("Playing now: " + Num(game, "playing") + "\n" + name + " has " + owned.Count + " of "
                    + badges.Count + " badges checked:\n\n" + string.Join("\n", owned.ToArray()), "Game info");
            }
        }
        catch (Exception) { status.Text = "Could not load game info. Try again shortly."; }
    }

    static string Num(string json, string key)
    {
        return Regex.Match(json, "\"" + key + "\":(\\d+)").Groups[1].Value;
    }

    [STAThread]
    static void Main()
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
        Application.EnableVisualStyles();
        Application.Run(new App());
    }
}
