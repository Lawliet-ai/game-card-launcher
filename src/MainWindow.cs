using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO.Ports;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        bool background = args.Contains("--tray");
        bool first;
        using (var mutex = new Mutex(true, @"Local\GameCardLauncher.Instance", out first))
        using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\GameCardLauncher.Show"))
        {
            if (!first) { if (!background) show.Set(); return; }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                using (var window = new MainWindow(Settings.Load(), background, show))
                    Application.Run(window);
            }
            catch (Exception ex)
            {
                Settings.Log("Startup failed: " + ex.Message);
                if (!background) MessageBox.Show(ex.Message, "游戏卡带助手", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

internal sealed class MainWindow : Form
{
    private readonly Settings settings;
    private readonly NotifyIcon tray;
    private readonly Icon appIcon;
    private readonly Font cardTitle;
    private readonly FlowLayoutPanel cartridges = new FlowLayoutPanel();
    private GameTile selectedCard;
    private readonly Label empty = new Label();
    private readonly Label cardDetails = new Label();
    private readonly Button ports = new Button();
    private readonly ContextMenuStrip portMenu = new ContextMenuStrip();
    private readonly Label readerStatus = new Label();
    private readonly Label notice = new Label();
    private readonly Button bind = new Button();
    private readonly Button edit = new Button();
    private readonly Button remove = new Button();
    private readonly Button test = new Button();
    private readonly System.Windows.Forms.Timer activate = new System.Windows.Forms.Timer();
    private NfcReader reader;
    private bool startHidden;
    private bool closing;
    private bool awaitingCard;
    private bool editing;
    private string lastReaderStatus;

    public MainWindow(Settings settings, bool hidden, EventWaitHandle show)
    {
        this.settings = settings;
        startHidden = hidden;
        Text = "游戏卡带助手";
        appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Icon = appIcon ?? SystemIcons.Application;
        Font = new Font("Microsoft YaHei UI", 10);
        cardTitle = new Font(Font.FontFamily, 14, FontStyle.Bold);
        BackColor = Appearance.Canvas;
        ForeColor = Appearance.Ink;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(986, 570);
        MinimumSize = new Size(830, 515);
        AutoScaleMode = AutoScaleMode.Dpi;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(30, 12, 30, 10) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        Controls.Add(root);

        root.Controls.Add(new Label { Text = "我的卡带", Font = new Font(Font.FontFamily, 26, FontStyle.Bold),
            Dock = DockStyle.Fill, Margin = Padding.Empty, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);

        var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 314));
        root.Controls.Add(split, 0, 1);

        var shelf = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0, 0, 16, 0) };
        shelf.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shelf.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        shelf.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        cartridges.Dock = DockStyle.Fill;
        cartridges.AutoScroll = true;
        cartridges.Margin = Padding.Empty;
        Appearance.DarkScrollbars(cartridges);
        cartridges.Resize += delegate { SizeSingleCard(); };
        empty.Text = "这里还没有卡带";
        empty.Dock = DockStyle.Fill;
        empty.TextAlign = ContentAlignment.MiddleCenter;
        empty.ForeColor = Appearance.Muted;
        var listing = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        listing.Controls.AddRange(new Control[] { cartridges, empty });
        shelf.Controls.Add(listing, 0, 0);
        cardDetails.Dock = DockStyle.Fill;
        cardDetails.ForeColor = Appearance.Muted;
        cardDetails.AutoEllipsis = true;
        shelf.Controls.Add(cardDetails, 0, 1);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, WrapContents = false };
        ConfigureButton(test, "测试启动", 100, delegate { var game = Find(SelectedUid()); if (game != null) Launch(game, "手动测试"); });
        ConfigureButton(edit, "修改绑定", 100, delegate { EditBinding(SelectedUid()); });
        ConfigureButton(remove, "解除绑定", 100, delegate { RemoveBinding(); });
        actions.Controls.AddRange(new Control[] { test, edit, remove });
        shelf.Controls.Add(actions, 0, 2);
        split.Controls.Add(shelf, 0, 0);

        var readerPane = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty,
            BackColor = Appearance.Surface, Padding = new Padding(20, 14, 20, 20) };
        readerPane.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        readerPane.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        readerPane.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        readerPane.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        var illustration = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        illustration.Paint += PaintReader;
        readerPane.Controls.Add(illustration, 0, 0);
        readerPane.Controls.Add(new Label { Text = "NFC 读写器", Font = new Font(Font.FontFamily, 15, FontStyle.Bold),
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty }, 0, 1);
        readerStatus.Text = "正在检测读写器";
        readerStatus.Dock = DockStyle.Fill;
        readerStatus.TextAlign = ContentAlignment.TopLeft;
        readerStatus.AutoEllipsis = true;
        readerStatus.ForeColor = Appearance.Muted;
        readerStatus.Margin = new Padding(0, 4, 0, 0);
        readerPane.Controls.Add(readerStatus, 0, 2);
        ConfigureButton(bind, "绑定新卡", 118, delegate { ToggleBind(); }, true);
        bind.Dock = DockStyle.Fill;
        bind.Margin = Padding.Empty;
        readerPane.Controls.Add(bind, 0, 3);
        split.Controls.Add(readerPane, 1, 0);

        notice.Dock = DockStyle.Fill;
        notice.TextAlign = ContentAlignment.MiddleLeft;
        notice.AutoEllipsis = true;
        notice.ForeColor = Appearance.Muted;
        root.Controls.Add(notice, 0, 2);

        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, 6, 0, 0), Margin = Padding.Empty };
        footer.Controls.Add(new Label { Text = "串口", AutoSize = true, Margin = new Padding(0, 7, 10, 0), ForeColor = Appearance.Muted });
        ports.Size = new Size(145, 29);
        ports.Margin = Padding.Empty;
        Appearance.StyleButton(ports);
        portMenu.BackColor = Appearance.Surface;
        portMenu.ForeColor = Appearance.Ink;
        ports.Click += delegate
        {
            RebuildPorts();
            portMenu.Show(ports, new Point(0, ports.Height + 4));
        };
        footer.Controls.Add(ports);
        var auto = new CheckBox { Text = "登录 Windows 后自动启动", AutoSize = true, Checked = Settings.AutoStart, Margin = new Padding(20,5,0,0) };
        auto.CheckedChanged += delegate
        {
            try { Settings.AutoStart = auto.Checked; }
            catch (Exception ex) { ShowError(ex.Message); }
        };
        footer.Controls.Add(auto);
        root.Controls.Add(footer, 0, 3);

        var menu = new ContextMenuStrip();
        menu.Items.Add("打开游戏卡带助手", null, delegate { ShowWindow(); });
        menu.Items.Add("绑定新卡", null, delegate { ShowWindow(); if (!awaitingCard) ToggleBind(); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, delegate { closing = true; Close(); });
        tray = new NotifyIcon { Text = "游戏卡带助手", Icon = Icon, ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += delegate { ShowWindow(); };
        FormClosing += delegate(object sender, FormClosingEventArgs e)
        {
            if (!closing && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                awaitingCard = false;
                bind.Text = "绑定新卡";
                Hide();
            }
        };
        FormClosed += delegate { activate.Stop(); if (reader != null) reader.Dispose(); tray.Visible = false; tray.Dispose(); menu.Dispose(); };
        HandleCreated += delegate
        {
            Appearance.DarkCaption(this);
            if (reader != null) return;
            reader = new NfcReader(settings.Port, text => Dispatch(delegate { SetReaderStatus(text); }), uid => Dispatch(delegate { OnCard(uid); }));
            activate.Interval = 300;
            activate.Tick += delegate { if (show.WaitOne(0)) ShowWindow(); };
            activate.Start();
        };

        UpdatePortLabel();
        RefreshBindings(null);
        ShowNotice(settings.Bindings.Count == 0 ? "点击「绑定新卡」，再将卡片碰一下读写器。" : "碰一下已绑定的卡片即可启动游戏。");
    }

    protected override void SetVisibleCore(bool visible)
    {
        if (visible && startHidden) { startHidden = false; if (!IsHandleCreated) CreateHandle(); visible = false; }
        base.SetVisibleCore(visible);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            portMenu.Dispose();
            cardTitle.Dispose();
            if (appIcon != null) appIcon.Dispose();
        }
    }

    private static void PaintReader(object sender, PaintEventArgs e)
    {
        var panel = (Control)sender;
        var canvas = e.Graphics;
        canvas.SmoothingMode = SmoothingMode.AntiAlias;
        int size = Math.Min(panel.Width, panel.Height);
        int centerX = panel.Width / 2;
        int centerY = panel.Height / 2;
        using (var grid = new Pen(Appearance.Line))
        {
            for (int step = 1; step <= 3; step++)
            {
                int radius = size * step / 7;
                canvas.DrawEllipse(grid, centerX - radius, centerY - radius, 2 * radius, 2 * radius);
            }
        }
        int width = Math.Max(14, size * 34 / 100);
        int height = Math.Max(14, size * 39 / 100);
        Appearance.DrawCartridge(canvas, new Rectangle(centerX - width / 2, centerY - height / 2, width, height), Appearance.Accent);
    }

    private static Bitmap CartridgeArtwork()
    {
        var tile = new Bitmap(360, 212);
        using (var canvas = Graphics.FromImage(tile))
        using (var fill = new LinearGradientBrush(new Rectangle(0, 0, tile.Width, tile.Height),
            Color.FromArgb(27, 39, 37), Color.FromArgb(13, 24, 30), 35f))
        using (var rule = new Pen(Color.FromArgb(43, 64, 61)))
        {
            canvas.SmoothingMode = SmoothingMode.AntiAlias;
            canvas.FillRectangle(fill, 0, 0, tile.Width, tile.Height);
            for (int offset = -tile.Height; offset < tile.Width; offset += 28)
                canvas.DrawLine(rule, offset, tile.Height, offset + tile.Height, 0);
            Appearance.DrawCartridge(canvas, new Rectangle(138, 55, 84, 102), Appearance.Accent);
        }
        return tile;
    }

    private static void ConfigureButton(Button button, string label, int width, EventHandler handler, bool primary = false)
    {
        button.Text = label;
        button.Size = new Size(width, 38);
        button.Margin = new Padding(0, 0, 8, 0);
        Appearance.StyleButton(button, primary);
        button.Click += handler;
    }

    private void Dispatch(Action action)
    {
        try { BeginInvoke(action); }
        catch (InvalidOperationException) { }
    }

    private void ShowWindow()
    {
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }

    private void SetReaderStatus(string text)
    {
        if (lastReaderStatus == text) return;
        lastReaderStatus = text;
        bool connected = text.StartsWith("读写器已连接", StringComparison.Ordinal);
        readerStatus.Text = connected ? text.Replace("读写器已连接  ·  ", "●  已连接\r\n") : text;
        readerStatus.ForeColor = connected ? Appearance.Online : Appearance.Offline;
        Settings.Log(text);
    }

    private void UpdatePortLabel()
    {
        ports.Text = (settings.Port.Length == 0 ? "自动选择" : settings.Port) + "   ▾";
    }

    private void RebuildPorts()
    {
        var previous = portMenu.Items.Cast<ToolStripItem>().ToArray();
        portMenu.Items.Clear();
        foreach (var old in previous) old.Dispose();
        var ports = new[] { "" }.Concat(SerialPort.GetPortNames()).Concat(new[] { settings.Port }).Distinct();
        foreach (string port in ports)
        {
            var item = new ToolStripMenuItem(port.Length == 0 ? "自动选择" : port) { Checked = settings.Port == port };
            item.Click += delegate
            {
                if (Persist(delegate { settings.Port = port; }) && reader != null) reader.SelectPort(port);
                UpdatePortLabel();
            };
            portMenu.Items.Add(item);
        }
    }

    private GameBinding Find(string uid) { return settings.Bindings.FirstOrDefault(b => b.Uid == uid); }
    private string SelectedUid() { return selectedCard == null ? null : selectedCard.Game.Uid; }

    private void RefreshBindings(string select)
    {
        cartridges.SuspendLayout();
        selectedCard = null;
        foreach (var tile in cartridges.Controls.OfType<GameTile>().ToArray()) tile.Dispose();
        foreach (GameBinding binding in settings.Bindings.OrderBy(b => b.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var tile = new GameTile(binding, CartridgeArtwork()) { Size = new Size(248, 198), Font = cardTitle };
            tile.Click += delegate { SelectCard(tile); };
            tile.DoubleClick += delegate { EditBinding(tile.Game.Uid); };
            cartridges.Controls.Add(tile);
            if (binding.Uid == select || settings.Bindings.Count == 1) SelectCard(tile);
        }
        cartridges.ResumeLayout();
        SizeSingleCard();
        bool hasBindings = cartridges.Controls.Count > 0;
        empty.Visible = !hasBindings;
        cartridges.Visible = hasBindings;
        UpdateActions();
    }

    private void SizeSingleCard()
    {
        if (cartridges.Controls.Count != 1) return;
        var tile = cartridges.Controls[0];
        var size = new Size(Math.Min(500, Math.Max(248, cartridges.ClientSize.Width - 28)),
            Math.Min(298, Math.Max(198, cartridges.ClientSize.Height - 14)));
        if (tile.Size != size) tile.Size = size;
    }

    private void SelectCard(GameTile tile)
    {
        if (selectedCard != null) selectedCard.SetSelected(false);
        selectedCard = tile;
        selectedCard.SetSelected(true);
        UpdateActions();
    }

    private void UpdateActions()
    {
        edit.Enabled = test.Enabled = remove.Enabled = selectedCard != null;
        cardDetails.Text = selectedCard == null ? "" : selectedCard.Game.Source + "   /   卡号 " + selectedCard.Game.Uid;
    }

    private void ToggleBind()
    {
        awaitingCard = !awaitingCard;
        bind.Text = awaitingCard ? "取消绑卡" : "绑定新卡";
        ShowNotice(awaitingCard ? "请拿开感应区上的卡片，再碰一下要绑定的那张卡。" : "已取消绑卡。");
    }

    private void OnCard(string uid)
    {
        if (editing) return;
        Settings.Log("收到一次碰卡");
        if (awaitingCard)
        {
            awaitingCard = false;
            bind.Text = "绑定新卡";
            EditBinding(uid);
            return;
        }
        GameBinding target = Find(uid);
        if (target != null) Launch(target, "碰卡");
        else ShowNotice("读到一张未绑定的卡。点击「绑定新卡」后再碰一次。");
    }

    private void EditBinding(string uid)
    {
        if (String.IsNullOrEmpty(uid) || editing) return;
        awaitingCard = false;
        bind.Text = "绑定新卡";
        editing = true;
        try
        {
            using (var dialog = new BindDialog(Find(uid)))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) { ShowNotice("已取消编辑。"); return; }
                GameBinding game = dialog.Game;
                game.Uid = uid;
                if (Persist(delegate { settings.Bindings.RemoveAll(b => b.Uid == uid); settings.Bindings.Add(game); }))
                {
                    RefreshBindings(uid);
                    ShowNotice("已绑定 " + game.Name + "。拿开卡片，再碰一下即可启动。");
                }
            }
        }
        finally { editing = false; }
    }

    private bool Persist(Action mutate)
    {
        var before = settings.Bindings.ToList();
        string port = settings.Port;
        try { mutate(); settings.Save(); return true; }
        catch (Exception ex)
        {
            settings.Bindings = before;
            settings.Port = port;
            ShowError(ex.Message);
            return false;
        }
    }

    private void RemoveBinding()
    {
        GameBinding game = Find(SelectedUid());
        if (game == null) return;
        if (MessageBox.Show(this, "解除这张卡与「" + game.Name + "」的绑定？", Text,
            MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        if (Persist(delegate { settings.Bindings.Remove(game); }))
        {
            RefreshBindings(null);
            ShowNotice("已解除绑定。");
        }
    }

    private void Launch(GameBinding game, string trigger)
    {
        try
        {
            GameLibrary.Launch(game);
            string message = trigger + "启动请求已发送 · " + game.Name;
            ShowNotice(message);
            Settings.Log(message);
            if (!Visible) tray.ShowBalloonTip(2200, Text, message, ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            Settings.Log("启动失败 · " + game.Name + " · " + ex.Message);
            ShowError(game.Name + "启动失败。 " + ex.Message);
        }
    }

    private void ShowError(string message)
    {
        ShowNotice(message);
        if (!Visible) tray.ShowBalloonTip(3500, Text, message, ToolTipIcon.Warning);
    }

    private void ShowNotice(string message) { notice.Text = message; }
}
