using System;
using System.Drawing;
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
    private readonly Label cardCount = new Label();
    private readonly Label cardName = new Label();
    private readonly Label cardDetails = new Label();
    private readonly ConsoleButton ports = new ConsoleButton();
    private readonly ContextMenuStrip portMenu = Appearance.CreateMenu();
    private readonly Label readerStatus = new Label();
    private readonly Label notice = new Label();
    private readonly ConsoleButton bind = new ConsoleButton();
    private readonly ConsoleButton edit = new ConsoleButton();
    private readonly ConsoleButton remove = new ConsoleButton();
    private readonly ConsoleButton test = new ConsoleButton();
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
        ClientSize = new Size(998, 584);
        MinimumSize = new Size(740, 535);
        AutoScaleMode = AutoScaleMode.Dpi;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Margin = Padding.Empty };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
        Controls.Add(root);

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Appearance.Surface, ColumnCount = 3,
            RowCount = 1, Margin = Padding.Empty, Padding = new Padding(30, 0, 30, 0) };
        Appearance.DrawSeam(header, bottom: true);
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 254));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 122));
        header.Controls.Add(new Label { Text = "▣  游戏卡带助手", ForeColor = Appearance.Accent,
            Font = new Font(Font.FontFamily, 11, FontStyle.Bold), Dock = DockStyle.Fill, Margin = Padding.Empty,
            TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        readerStatus.Text = "正在检测读写器";
        readerStatus.Dock = DockStyle.Fill;
        readerStatus.TextAlign = ContentAlignment.MiddleRight;
        readerStatus.AutoEllipsis = true;
        readerStatus.ForeColor = Appearance.Muted;
        readerStatus.Margin = new Padding(0, 0, 13, 0);
        header.Controls.Add(readerStatus, 1, 0);
        ConfigureButton(bind, "＋ 绑定新卡", 122, delegate { ToggleBind(); }, true);
        bind.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        bind.Margin = Padding.Empty;
        header.Controls.Add(bind, 2, 0);
        root.Controls.Add(header, 0, 0);

        var shelfHeading = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty,
            Padding = new Padding(34, 4, 34, 0) };
        shelfHeading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shelfHeading.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        shelfHeading.Controls.Add(new Label { Text = "我的卡带", Font = new Font(Font.FontFamily, 25, FontStyle.Bold),
            ForeColor = Appearance.Accent, Dock = DockStyle.Fill, Margin = Padding.Empty, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        cardCount.Dock = DockStyle.Fill;
        cardCount.TextAlign = ContentAlignment.MiddleRight;
        cardCount.ForeColor = Appearance.Muted;
        shelfHeading.Controls.Add(cardCount, 1, 0);
        root.Controls.Add(shelfHeading, 0, 1);

        cartridges.Dock = DockStyle.Fill;
        cartridges.AutoScroll = true;
        cartridges.Margin = new Padding(30, 0, 30, 0);
        cartridges.Resize += delegate { CenterCartridges(); };
        empty.Text = "还没有卡带。点「绑定新卡」添加第一张。";
        empty.Dock = DockStyle.Fill;
        empty.TextAlign = ContentAlignment.MiddleCenter;
        empty.ForeColor = Appearance.Muted;
        var listing = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        listing.Controls.AddRange(new Control[] { cartridges, empty });
        root.Controls.Add(listing, 0, 2);

        var controls = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Appearance.Surface, ColumnCount = 2, RowCount = 1,
            Padding = new Padding(34, 0, 30, 0), Margin = Padding.Empty };
        Appearance.DrawSeam(controls);
        controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        controls.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        controls.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var summary = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty,
            Padding = new Padding(0, 9, 8, 7) };
        summary.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
        summary.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cardName.Dock = DockStyle.Fill;
        cardName.Font = cardTitle;
        cardName.AutoEllipsis = true;
        cardName.Margin = Padding.Empty;
        cardName.TextAlign = ContentAlignment.MiddleLeft;
        cardDetails.Dock = DockStyle.Fill;
        cardDetails.ForeColor = Appearance.Muted;
        cardDetails.AutoEllipsis = true;
        cardDetails.Margin = Padding.Empty;
        cardDetails.TextAlign = ContentAlignment.MiddleLeft;
        summary.Controls.Add(cardName, 0, 0);
        summary.Controls.Add(cardDetails, 0, 1);
        controls.Controls.Add(summary, 0, 0);

        var actions = new FlowLayoutPanel { Anchor = AnchorStyles.Left | AnchorStyles.Right, AutoSize = true,
            Margin = Padding.Empty, WrapContents = false };
        ConfigureButton(test, "测试启动", 104, delegate { var game = Find(SelectedUid()); if (game != null) Launch(game, "手动测试"); }, true);
        ConfigureButton(edit, "修改绑定", 91, delegate { EditBinding(SelectedUid()); });
        ConfigureButton(remove, "解除绑定", 91, delegate { RemoveBinding(); });
        test.Margin = Padding.Empty;
        actions.Controls.AddRange(new Control[] { remove, edit, test });
        controls.Controls.Add(actions, 1, 0);
        root.Controls.Add(controls, 0, 3);

        notice.Dock = DockStyle.Fill;
        notice.TextAlign = ContentAlignment.MiddleLeft;
        notice.AutoEllipsis = true;
        notice.ForeColor = Appearance.Muted;
        notice.Margin = new Padding(34, 0, 30, 0);
        root.Controls.Add(notice, 0, 4);

        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(33, 0, 0, 0), Margin = Padding.Empty };
        footer.Controls.Add(new Label { Text = "串口", AutoSize = true, Margin = new Padding(0, 7, 10, 0), ForeColor = Appearance.Muted });
        ports.Size = new Size(145, 29);
        ports.Margin = Padding.Empty;
        ports.Click += delegate
        {
            RebuildPorts();
            portMenu.Show(ports, new Point(0, ports.Height + 4));
        };
        footer.Controls.Add(ports);
        var auto = new ConsoleToggle { Text = "登录 Windows 后自动启动", Size = new Size(240, 29),
            Checked = Settings.AutoStart, Margin = new Padding(20, 0, 0, 0) };
        auto.CheckedChanged += delegate
        {
            try { Settings.AutoStart = auto.Checked; }
            catch (Exception ex) { ShowError(ex.Message); }
        };
        footer.Controls.Add(auto);
        root.Controls.Add(footer, 0, 5);

        var menu = Appearance.CreateMenu();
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
                bind.Text = "＋ 绑定新卡";
                Hide();
            }
        };
        FormClosed += delegate { activate.Stop(); if (reader != null) reader.Dispose(); tray.Visible = false; tray.Dispose(); menu.Dispose(); };
        HandleCreated += delegate
        {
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

    private static void ConfigureButton(ConsoleButton button, string label, int width, EventHandler handler, bool primary = false)
    {
        button.Text = label;
        button.Size = new Size(width, 38);
        button.Margin = new Padding(0, 0, 8, 0);
        button.Primary = primary;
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
        readerStatus.Text = connected ? "●  读写器已连接" : text;
        readerStatus.AccessibleDescription = text;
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
        int index = 0;
        var tilts = new[] { -3f, -2f, 3f };
        foreach (GameBinding binding in settings.Bindings.OrderBy(b => b.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var tile = new GameTile(binding, GameLibrary.CoverFor(binding), tilt: tilts[index++ % tilts.Length]);
            tile.Click += delegate { SelectCard(tile); };
            tile.DoubleClick += delegate { EditBinding(tile.Game.Uid); };
            cartridges.Controls.Add(tile);
            if (binding.Uid == select || (String.IsNullOrEmpty(select) && index == 1)) SelectCard(tile);
        }
        cartridges.ResumeLayout();
        CenterCartridges();
        bool hasBindings = cartridges.Controls.Count > 0;
        empty.Visible = !hasBindings;
        cartridges.Visible = hasBindings;
        cardCount.Text = "已绑定 " + cartridges.Controls.Count + " 张";
        UpdateActions();
    }

    private void CenterCartridges()
    {
        if (cartridges.Controls.Count == 0) return;
        var tile = cartridges.Controls[0];
        int width = tile.Width + tile.Margin.Horizontal;
        int available = Math.Max(width, cartridges.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
        int columns = Math.Min(cartridges.Controls.Count, available / width);
        var padding = new Padding(Math.Max(0, (available - columns * width) / 2), 8, 0, 0);
        if (cartridges.Padding != padding) cartridges.Padding = padding;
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
        cardName.Text = selectedCard == null ? "" : selectedCard.Game.Name;
        cardDetails.Text = selectedCard == null ? "" : selectedCard.Game.Source + "   /   卡号 " + selectedCard.Game.Uid;
    }

    private void ToggleBind()
    {
        awaitingCard = !awaitingCard;
        bind.Text = awaitingCard ? "取消绑卡" : "＋ 绑定新卡";
        ShowNotice(awaitingCard ? "请拿开感应区上的卡片，再碰一下要绑定的那张卡。" : "已取消绑卡。");
    }

    private void OnCard(string uid)
    {
        if (editing) return;
        Settings.Log("收到一次碰卡");
        if (awaitingCard)
        {
            awaitingCard = false;
            bind.Text = "＋ 绑定新卡";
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
        bind.Text = "＋ 绑定新卡";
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
            if (game.Kind == "wegame") message += "（如停在 WeGame，请在游戏库点击启动）";
            if (game.Kind == "tencent") message += "（独立登录）";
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
