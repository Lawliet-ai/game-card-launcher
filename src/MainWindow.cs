using System;
using System.Drawing;
using System.IO;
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
    private readonly ListView table = new ListView();
    private readonly ComboBox ports = new ComboBox();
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
    private bool selectingPort;
    private bool awaitingCard;
    private bool editing;

    public MainWindow(Settings settings, bool hidden, EventWaitHandle show)
    {
        this.settings = settings;
        startHidden = hidden;
        Text = "游戏卡带助手";
        Icon = SystemIcons.Application;
        Font = new Font("Microsoft YaHei UI", 10);
        BackColor = Color.FromArgb(241, 244, 248);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(900, 570);
        MinimumSize = new Size(790, 510);
        AutoScaleMode = AutoScaleMode.Dpi;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(22) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 136));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(22, 38, 68), Margin = new Padding(0,0,0,16) };
        header.Controls.Add(new Label { Text = "游戏卡带助手", Font = new Font(Font.FontFamily, 24, FontStyle.Bold), ForeColor = Color.White,
            Location = new Point(20, 15), AutoSize = true });
        readerStatus.Text = "正在检测读写器";
        readerStatus.Location = new Point(24, 76);
        readerStatus.ForeColor = Color.FromArgb(212, 229, 252);
        readerStatus.AutoSize = true;
        header.Controls.Add(readerStatus);
        root.Controls.Add(header, 0, 0);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, ColumnCount = 1, RowCount = 3, Padding = new Padding(16), Margin = Padding.Empty };
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 51));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.Controls.Add(body, 0, 1);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, WrapContents = false };
        ConfigureButton(bind, "绑定新卡", 118, delegate { ToggleBind(); }, true);
        ConfigureButton(edit, "修改绑定", 110, delegate { EditBinding(SelectedUid()); });
        ConfigureButton(test, "测试启动", 110, delegate { var game = Find(SelectedUid()); if (game != null) Launch(game, "手动测试"); });
        ConfigureButton(remove, "解除绑定", 110, delegate { RemoveBinding(); });
        actions.Controls.AddRange(new Control[] { bind, edit, test, remove });
        body.Controls.Add(actions, 0, 0);

        table.Dock = DockStyle.Fill;
        table.View = View.Details;
        table.FullRowSelect = true;
        table.MultiSelect = false;
        table.HideSelection = false;
        table.Columns.Add("游戏", 300);
        table.Columns.Add("启动方式", 150);
        table.Columns.Add("卡号", 175);
        table.SelectedIndexChanged += delegate { UpdateActions(); };
        table.DoubleClick += delegate { EditBinding(SelectedUid()); };
        body.Controls.Add(table, 0, 1);
        notice.Dock = DockStyle.Fill;
        notice.TextAlign = ContentAlignment.MiddleLeft;
        notice.ForeColor = Color.FromArgb(35, 61, 99);
        body.Controls.Add(notice, 0, 2);

        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0,8,0,0) };
        footer.Controls.Add(new Label { Text = "读写器", AutoSize = true, Margin = new Padding(0,6,10,0) });
        ports.DropDownStyle = ComboBoxStyle.DropDownList;
        ports.Width = 155;
        ports.DropDown += delegate { RefreshPorts(); };
        ports.SelectedIndexChanged += delegate
        {
            if (selectingPort || ports.SelectedIndex < 0) return;
            string port = ports.SelectedIndex == 0 ? "" : Convert.ToString(ports.SelectedItem);
            if (Persist(delegate { settings.Port = port; }) && reader != null) reader.SelectPort(port);
            RefreshPorts();
        };
        footer.Controls.Add(ports);
        var auto = new CheckBox { Text = "登录 Windows 后自动启动", AutoSize = true, Checked = Settings.AutoStart, Margin = new Padding(20,5,0,0) };
        auto.CheckedChanged += delegate
        {
            try { Settings.AutoStart = auto.Checked; }
            catch (Exception ex) { ShowError(ex.Message); }
        };
        footer.Controls.Add(auto);
        root.Controls.Add(footer, 0, 2);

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
            if (reader != null) return;
            reader = new NfcReader(settings.Port, text => Dispatch(delegate { SetReaderStatus(text); }), uid => Dispatch(delegate { OnCard(uid); }));
            activate.Interval = 300;
            activate.Tick += delegate { if (show.WaitOne(0)) ShowWindow(); };
            activate.Start();
        };

        RefreshPorts();
        RefreshBindings(null);
        ShowNotice(settings.Bindings.Count == 0 ? "点击「绑定新卡」，再将卡片碰一下读写器。" : "碰一下已绑定的卡片即可启动游戏。");
    }

    protected override void SetVisibleCore(bool visible)
    {
        if (visible && startHidden) { startHidden = false; if (!IsHandleCreated) CreateHandle(); visible = false; }
        base.SetVisibleCore(visible);
    }

    private static void ConfigureButton(Button button, string label, int width, EventHandler handler, bool primary = false)
    {
        button.Text = label;
        button.Size = new Size(width, 36);
        button.Margin = new Padding(0,0,9,0);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Color.FromArgb(211, 220, 232);
        button.BackColor = primary ? Color.FromArgb(35, 82, 169) : Color.FromArgb(244, 247, 251);
        button.ForeColor = primary ? Color.White : Color.FromArgb(32, 49, 80);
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
        if (readerStatus.Text == text) return;
        readerStatus.Text = text;
        Settings.Log(text);
    }

    private void RefreshPorts()
    {
        selectingPort = true;
        ports.Items.Clear();
        ports.Items.Add("自动选择");
        string[] connected = SerialPort.GetPortNames();
        ports.Items.AddRange(connected);
        if (settings.Port.Length > 0 && !ports.Items.Contains(settings.Port)) ports.Items.Add(settings.Port);
        ports.SelectedIndex = settings.Port.Length == 0 ? 0 : ports.Items.IndexOf(settings.Port);
        selectingPort = false;
    }

    private GameBinding Find(string uid) { return settings.Bindings.FirstOrDefault(b => b.Uid == uid); }
    private string SelectedUid() { return table.SelectedItems.Count == 0 ? null : table.SelectedItems[0].Tag as string; }

    private void RefreshBindings(string select)
    {
        table.BeginUpdate();
        table.Items.Clear();
        foreach (GameBinding binding in settings.Bindings.OrderBy(b => b.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var row = new ListViewItem(new[] { binding.Name, binding.Kind == "steam" ? "Steam" : "快捷方式", binding.Uid }) { Tag = binding.Uid };
            table.Items.Add(row);
            if (binding.Uid == select) row.Selected = true;
        }
        table.EndUpdate();
        UpdateActions();
    }

    private void UpdateActions() { edit.Enabled = test.Enabled = remove.Enabled = SelectedUid() != null; }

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
