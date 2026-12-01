using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

internal sealed class BindDialog : Form
{
    private readonly RadioButton discovered = new RadioButton();
    private readonly RadioButton windowsShortcuts = new RadioButton();
    private readonly RadioButton shortcut = new RadioButton();
    private readonly FlowLayoutPanel games = new FlowLayoutPanel();
    private readonly FlowLayoutPanel links = new FlowLayoutPanel();
    private readonly TextBox shortcutPath = new TextBox();
    private readonly TextBox shortcutName = new TextBox();
    private readonly Panel galleryPanel = new Panel();
    private readonly Panel linksPanel = new Panel();
    private readonly Panel shortcutPanel = new Panel();
    private readonly Label selection = new Label();
    private readonly Button save = new Button();
    private readonly ToolTip names = new ToolTip();
    private GameTile gameChoice;
    private GameTile linkChoice;
    public GameBinding Game { get; private set; }

    public BindDialog(GameBinding existing)
    {
        Text = existing == null ? "游戏陈列台" : "修改卡片绑定";
        Font = new Font("Microsoft YaHei UI", 10);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        ShowIcon = false;
        ClientSize = new Size(1000, 606);
        BackColor = Appearance.Canvas;
        ForeColor = Appearance.Ink;
        AutoScaleMode = AutoScaleMode.Dpi;

        var heading = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = Appearance.Accent };
        var title = LabelAt("挑一张封面", 28, 20);
        title.Font = new Font(Font.FontFamily, 23, FontStyle.Bold);
        title.ForeColor = Appearance.OnAccent;
        heading.Width = ClientSize.Width;
        Appearance.StyleTab(discovered, "已安装", new Rectangle(648, 27, 76, 33));
        Appearance.StyleTab(windowsShortcuts, "Windows 快捷方式", new Rectangle(732, 27, 148, 33));
        Appearance.StyleTab(shortcut, "手动添加", new Rectangle(888, 27, 84, 33));
        discovered.Anchor = windowsShortcuts.Anchor = shortcut.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        heading.Controls.AddRange(new Control[] { title, discovered, windowsShortcuts, shortcut });
        Controls.Add(heading);
        discovered.CheckedChanged += delegate { galleryPanel.Visible = discovered.Checked; if (discovered.Checked) UpdateSelection(); };
        windowsShortcuts.CheckedChanged += delegate { linksPanel.Visible = windowsShortcuts.Checked; if (windowsShortcuts.Checked) UpdateSelection(); };
        shortcut.CheckedChanged += delegate { shortcutPanel.Visible = shortcut.Checked; if (shortcut.Checked) UpdateSelection(); };
        var bounds = new Rectangle(26, 101, 948, 439);
        galleryPanel.Bounds = linksPanel.Bounds = shortcutPanel.Bounds = bounds;
        galleryPanel.Anchor = linksPanel.Anchor = shortcutPanel.Anchor =
            AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        Controls.AddRange(new Control[] { galleryPanel, linksPanel, shortcutPanel });

        ConfigureGallery(galleryPanel, games);
        ConfigureGallery(linksPanel, links);
        var current = PopulateGallery(existing);
        if (games.Controls.Count == 0)
            games.Controls.Add(MutedLabel("暂未发现已安装的游戏。可查看「Windows 快捷方式」。", 0, 0));
        linksPanel.Controls.Add(MutedLabel(links.Controls.Count == 0 ? "没有可用的快捷方式。可以切到「手动添加」。" :
            "此处列出桌面和开始菜单的快捷方式。", 0, 3));
        links.Top = 30;
        links.Height -= 30;

        var help = MutedLabel("选择一个双击后能启动游戏的快捷方式或程序。", 0, 5);
        shortcutPanel.Controls.Add(help);
        shortcutPanel.Controls.Add(LabelAt("游戏名称", 0, 61));
        shortcutName.SetBounds(0, 89, 498, 28);
        shortcutName.BorderStyle = BorderStyle.FixedSingle;
        shortcutName.BackColor = Appearance.Surface;
        shortcutName.ForeColor = Appearance.Ink;
        shortcutName.TextChanged += delegate { if (shortcut.Checked) UpdateSelection(); };
        shortcutPanel.Controls.Add(shortcutName);
        shortcutPanel.Controls.Add(LabelAt("快捷方式或启动程序", 0, 145));
        shortcutPath.SetBounds(0, 173, 498, 28);
        shortcutPath.BorderStyle = BorderStyle.FixedSingle;
        shortcutPath.ReadOnly = true;
        shortcutPath.BackColor = Appearance.Surface;
        shortcutPath.ForeColor = Appearance.Ink;
        shortcutPath.TextChanged += delegate { if (shortcut.Checked) UpdateSelection(); };
        var browse = new Button { Text = "选择文件…", Bounds = new Rectangle(510, 168, 112, 36) };
        Appearance.StyleButton(browse);
        browse.Click += delegate { Browse(); };
        shortcutPanel.Controls.AddRange(new Control[] { shortcutPath, browse });

        var divider = new Panel { BackColor = Appearance.Line, Dock = DockStyle.Bottom, Height = 1 };
        var footer = new Panel { BackColor = Appearance.Surface, Dock = DockStyle.Bottom, Height = 62, Width = ClientSize.Width };
        selection.Bounds = new Rectangle(26, 12, 640, 36);
        selection.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        selection.AutoEllipsis = true;
        selection.TextAlign = ContentAlignment.MiddleLeft;
        save.Text = "保存绑定";
        save.Bounds = new Rectangle(850, 11, 124, 38);
        save.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        Appearance.StyleButton(save, true);
        var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(750, 11, 90, 38),
            Anchor = AnchorStyles.Right | AnchorStyles.Bottom };
        Appearance.StyleButton(cancel);
        save.Click += delegate { SaveBinding(); };
        footer.Controls.AddRange(new Control[] { selection, cancel, save });
        Controls.AddRange(new Control[] { divider, footer });
        AcceptButton = save;
        CancelButton = cancel;

        if (existing != null && existing.Kind == "shortcut")
        {
            shortcutName.Text = existing.Name;
            shortcutPath.Text = existing.Target;
        }
        galleryPanel.Visible = linksPanel.Visible = shortcutPanel.Visible = false;
        if (existing != null && existing.Kind == "shortcut" && current == null)
            shortcut.Checked = true;
        else if ((current != null && current.Parent == links) || (!games.Controls.OfType<GameTile>().Any() && links.Controls.Count > 0))
            windowsShortcuts.Checked = true;
        else
            discovered.Checked = true;
        Shown += delegate
        {
            var available = Screen.FromControl(this).WorkingArea;
            if (Height > available.Height || Width > available.Width)
            {
                Size = new Size(Math.Min(Width, available.Width), Math.Min(Height, available.Height));
                Location = new Point(available.Left + (available.Width - Width) / 2, available.Top + (available.Height - Height) / 2);
            }
            if (shortcut.Checked) return;
            if (current != null) ((FlowLayoutPanel)current.Parent).ScrollControlIntoView(current);
        };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) names.Dispose();
        base.Dispose(disposing);
    }

    private static Label LabelAt(string text, int x, int y)
    {
        return new Label { Text = text, AutoSize = true, Location = new Point(x, y) };
    }

    private static Label MutedLabel(string text, int x, int y)
    {
        var label = LabelAt(text, x, y);
        label.ForeColor = Appearance.Muted;
        return label;
    }

    private static void ConfigureGallery(Panel panel, FlowLayoutPanel view)
    {
        view.Bounds = new Rectangle(Point.Empty, panel.Size);
        view.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        view.AutoScroll = true;
        view.Padding = new Padding(0, 0, 7, 5);
        view.SizeChanged += delegate { SizeGroupHeadings(view); };
        panel.Controls.Add(view);
    }

    private static void SizeGroupHeadings(FlowLayoutPanel view)
    {
        int width = Math.Max(160, view.ClientSize.Width - view.Padding.Horizontal -
            SystemInformation.VerticalScrollBarWidth - 4);
        foreach (var heading in view.Controls.OfType<Label>())
            if (!heading.AutoSize) heading.Width = width;
    }

    private GameTile PopulateGallery(GameBinding existing)
    {
        GameTile current = null;
        var installed = GameLibrary.DiscoverGames();
        if (existing != null && existing.Kind != "shortcut" &&
            !installed.Any(game => game.Kind == existing.Kind &&
                String.Equals(game.Target, existing.Target, StringComparison.OrdinalIgnoreCase)))
            installed.Insert(0, existing);
        games.SuspendLayout();
        links.SuspendLayout();
        foreach (var source in installed.GroupBy(game =>
            game.Kind == "tencent" || game.Kind == "wegame" ? "腾讯游戏 / WeGame" : game.Source))
        {
            bool isShortcut = source.Key == "快捷方式";
            var view = isShortcut ? links : games;
            if (!isShortcut)
            {
                var group = new Label { Text = source.Key, Size = new Size(184, 30),
                    Font = new Font(Font, FontStyle.Bold), ForeColor = Appearance.Muted, Margin = new Padding(5, 0, 0, 3),
                    TextAlign = ContentAlignment.MiddleLeft };
                view.Controls.Add(group);
            }
            foreach (GameBinding game in source)
            {
                bool matches = existing != null && game.Kind == existing.Kind &&
                    String.Equals(game.Target, existing.Target, StringComparison.OrdinalIgnoreCase);
                var selected = matches ? existing : game;
                var tile = new GameTile(selected, GameLibrary.CoverFor(game));
                names.SetToolTip(tile, selected.Name);
                tile.Click += delegate { SelectTile(tile, isShortcut); };
                tile.DoubleClick += delegate { SelectTile(tile, isShortcut); SaveBinding(); };
                view.Controls.Add(tile);
                if (matches)
                {
                    current = tile;
                    SelectTile(tile, isShortcut);
                }
            }
        }
        SizeGroupHeadings(games);
        games.ResumeLayout();
        links.ResumeLayout();
        return current;
    }

    private void SelectTile(GameTile tile, bool isShortcut)
    {
        var before = isShortcut ? linkChoice : gameChoice;
        if (before != null) before.SetSelected(false);
        if (isShortcut) linkChoice = tile;
        else gameChoice = tile;
        tile.SetSelected(true);
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        var selected = discovered.Checked ? gameChoice : linkChoice;
        bool manual = shortcut.Checked;
        save.Enabled = manual ? !String.IsNullOrWhiteSpace(shortcutName.Text) && shortcutPath.Text.Length > 0 : selected != null;
        selection.Text = manual ? "" : selected == null ? "请选择一个游戏" :
            "已选   " + selected.Game.Name + "  ·  " + selected.Game.Source;
        selection.ForeColor = selected == null ? Appearance.Muted : Appearance.Ink;
    }

    private void Browse()
    {
        using (var picker = new OpenFileDialog { Title = "选择游戏快捷方式或启动程序",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Filter = "游戏快捷方式与启动程序 (*.lnk;*.url;*.exe)|*.lnk;*.url;*.exe",
            DereferenceLinks = false, CheckFileExists = true })
        {
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            shortcutPath.Text = picker.FileName;
            if (String.IsNullOrWhiteSpace(shortcutName.Text))
                shortcutName.Text = Path.GetFileNameWithoutExtension(picker.FileName);
        }
    }

    private void SaveBinding()
    {
        if (!shortcut.Checked)
        {
            var choice = discovered.Checked ? gameChoice : linkChoice;
            if (choice == null) return;
            var selected = choice.Game;
            Game = new GameBinding { Name = selected.Name, Kind = selected.Kind, Target = selected.Target,
                ArtworkPath = selected.ArtworkPath };
        }
        else
        {
            string name = shortcutName.Text.Trim();
            string target = shortcutPath.Text;
            if (name.Length == 0 || !File.Exists(target))
            {
                MessageBox.Show(this, "请输入游戏名称并选择一个存在的快捷方式。", Text);
                return;
            }
            Game = new GameBinding { Name = name, Kind = "shortcut", Target = target };
        }
        DialogResult = DialogResult.OK;
    }
}
