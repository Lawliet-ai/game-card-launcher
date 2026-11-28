using System;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        Text = existing == null ? "选择游戏" : "修改卡片绑定";
        Font = new Font("Microsoft YaHei UI", 10);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        ShowIcon = false;
        ClientSize = new Size(872, 574);
        BackColor = Appearance.Canvas;
        ForeColor = Appearance.Ink;
        AutoScaleMode = AutoScaleMode.Dpi;
        HandleCreated += delegate { Appearance.DarkCaption(this); };

        var title = LabelAt(Text, 24, 19);
        title.Font = new Font(Font.FontFamily, 23, FontStyle.Bold);
        Appearance.StyleTab(discovered, "游戏陈列台", new Rectangle(24, 67, 110, 34));
        Appearance.StyleTab(windowsShortcuts, "Windows 快捷方式", new Rectangle(140, 67, 156, 34));
        Appearance.StyleTab(shortcut, "手动添加", new Rectangle(302, 67, 90, 34));
        Controls.AddRange(new Control[] { title, discovered, windowsShortcuts, shortcut });
        discovered.CheckedChanged += delegate { galleryPanel.Visible = discovered.Checked; if (discovered.Checked) UpdateSelection(); };
        windowsShortcuts.CheckedChanged += delegate { linksPanel.Visible = windowsShortcuts.Checked; if (windowsShortcuts.Checked) UpdateSelection(); };
        shortcut.CheckedChanged += delegate { shortcutPanel.Visible = shortcut.Checked; if (shortcut.Checked) UpdateSelection(); };
        var bounds = new Rectangle(24, 114, 824, 394);
        galleryPanel.Bounds = linksPanel.Bounds = shortcutPanel.Bounds = bounds;
        galleryPanel.Anchor = linksPanel.Anchor = shortcutPanel.Anchor =
            AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        Controls.AddRange(new Control[] { galleryPanel, linksPanel, shortcutPanel });

        ConfigureGallery(galleryPanel, games);
        ConfigureGallery(linksPanel, links);
        var current = PopulateGallery(existing);
        if (games.Controls.Count == 0)
            games.Controls.Add(MutedLabel("暂未发现 Steam 或 Epic Games 游戏。可查看「Windows 快捷方式」。", 0, 0));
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

        var divider = new Panel { BackColor = Appearance.Line, Bounds = new Rectangle(24, 516, 824, 1),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
        selection.Bounds = new Rectangle(24, 525, 570, 34);
        selection.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        selection.AutoEllipsis = true;
        selection.TextAlign = ContentAlignment.MiddleLeft;
        save.Text = "保存绑定";
        save.Bounds = new Rectangle(726, 524, 122, 38);
        save.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        Appearance.StyleButton(save, true);
        var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(624, 524, 90, 38),
            Anchor = AnchorStyles.Right | AnchorStyles.Bottom };
        Appearance.StyleButton(cancel);
        save.Click += delegate { SaveBinding(); };
        Controls.AddRange(new Control[] { divider, selection, cancel, save });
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
        Appearance.DarkScrollbars(view);
        view.Padding = new Padding(1, 0, 12, 5);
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
        if (existing != null && (existing.Kind == "steam" || existing.Kind == "epic") &&
            !installed.Any(game => game.Kind == existing.Kind && game.Target == existing.Target))
            installed.Insert(0, existing);
        games.SuspendLayout();
        links.SuspendLayout();
        foreach (var source in installed.GroupBy(game => game.Source))
        {
            bool isShortcut = source.Key == "快捷方式";
            var view = isShortcut ? links : games;
            if (!isShortcut)
            {
                var group = new Label { Text = source.Key, Size = new Size(184, 30),
                    Font = new Font(Font, FontStyle.Bold), Margin = new Padding(0, 0, 0, 3),
                    TextAlign = ContentAlignment.MiddleLeft };
                view.Controls.Add(group);
            }
            foreach (GameBinding game in source)
            {
                bool matches = existing != null && game.Kind == existing.Kind &&
                    String.Equals(game.Target, existing.Target, StringComparison.OrdinalIgnoreCase);
                var selected = matches ? existing : game;
                var tile = new GameTile(selected, RenderArtwork(game));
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
        selection.Text = manual ? "" : selected == null ? "请选择一个游戏" : "已选   " + selected.Game.Name;
        selection.ForeColor = selected == null ? Appearance.Muted : Appearance.Ink;
    }

    private static Bitmap RenderArtwork(GameBinding game)
    {
        var tile = new Bitmap(344, 188);
        using (Graphics canvas = Graphics.FromImage(tile))
        {
            canvas.Clear(Appearance.Surface);
            canvas.InterpolationMode = InterpolationMode.HighQualityBicubic;
            var path = game.ArtworkPath;
            try
            {
                if (File.Exists(path))
                {
                    if (String.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        using (Icon icon = Icon.ExtractAssociatedIcon(path))
                            if (icon != null)
                            {
                                canvas.DrawIcon(icon, new Rectangle((tile.Width - 72) / 2, (tile.Height - 72) / 2, 72, 72));
                                return tile;
                            }
                    }
                    else
                    {
                        using (Image cover = Image.FromFile(path))
                        {
                            double scale = Math.Min((double)tile.Width / cover.Width, (double)tile.Height / cover.Height);
                            int width = (int)Math.Ceiling(cover.Width * scale);
                            int height = (int)Math.Ceiling(cover.Height * scale);
                            canvas.Clear(Appearance.Surface);
                            canvas.DrawImage(cover, (tile.Width - width) / 2, (tile.Height - height) / 2, width, height);
                        }
                        return tile;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            catch (OutOfMemoryException) { } // GDI+ also uses this for unreadable image files.
            canvas.SmoothingMode = SmoothingMode.AntiAlias;
            Appearance.DrawCartridge(canvas, new Rectangle((tile.Width - 54) / 2, (tile.Height - 68) / 2, 54, 68), Appearance.Muted);
        }
        return tile;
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
            Game = new GameBinding { Name = selected.Name, Kind = selected.Kind, Target = selected.Target };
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

internal sealed class GameTile : Button
{
    private readonly Bitmap cover;
    private bool selected;
    private bool hovered;
    public GameBinding Game { get; private set; }

    public GameTile(GameBinding game, Bitmap cover)
    {
        Game = game;
        this.cover = cover;
        Text = game.Name;
        AccessibleDescription = game.Source;
        Size = new Size(184, 148);
        Margin = new Padding(0, 0, 11, 12);
        Appearance.StyleButton(this);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.StandardDoubleClick, true);
        MouseEnter += delegate { hovered = true; Invalidate(); };
        MouseLeave += delegate { hovered = false; Invalidate(); };
        GotFocus += delegate { Invalidate(); };
        LostFocus += delegate { Invalidate(); };
    }

    public void SetSelected(bool value)
    {
        selected = value;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var canvas = e.Graphics;
        canvas.Clear(Appearance.Canvas);
        canvas.SmoothingMode = SmoothingMode.AntiAlias;
        canvas.InterpolationMode = InterpolationMode.HighQualityBicubic;
        int inset = Math.Max(4, Width * 4 / 184);
        var bounds = new Rectangle(1, 1, Width - 3, Height - 3);
        var picture = new Rectangle(inset, inset, Width - 2 * inset, Height * 103 / 148);
        using (var shape = Appearance.Rounded(bounds, inset + 4))
        using (var fill = new SolidBrush(selected ? Appearance.Highlight : Appearance.Surface))
        using (var stroke = new Pen(selected || hovered ? Appearance.Accent : Appearance.Line, selected ? 2 : 1))
        {
            canvas.FillPath(fill, shape);
            canvas.DrawPath(stroke, shape);
        }
        var state = canvas.Save();
        using (var clip = Appearance.Rounded(picture, inset - 2))
            canvas.SetClip(clip);
        double scale = Math.Max((double)picture.Width / cover.Width, (double)picture.Height / cover.Height);
        int width = (int)Math.Ceiling(cover.Width * scale);
        int height = (int)Math.Ceiling(cover.Height * scale);
        canvas.DrawImage(cover, picture.Left + (picture.Width - width) / 2, picture.Top + (picture.Height - height) / 2, width, height);
        canvas.Restore(state);

        var text = new Rectangle(inset + 8, picture.Bottom + 3, picture.Width - 16, Height - picture.Bottom - 7);
        TextRenderer.DrawText(canvas, Game.Name, Font, text, Appearance.Ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if (selected)
        {
            int markSize = Height * 22 / 148;
            var mark = new Rectangle(picture.Right - markSize - 5, picture.Top + 5, markSize, markSize);
            using (var badge = new SolidBrush(Appearance.Accent))
            using (var pen = new Pen(Appearance.Canvas, Math.Max(2, markSize / 10f)))
            {
                canvas.FillEllipse(badge, mark);
                canvas.DrawLines(pen, new[] { new Point(mark.Left + markSize / 4, mark.Top + markSize / 2),
                    new Point(mark.Left + markSize * 4 / 9, mark.Top + markSize * 7 / 10),
                    new Point(mark.Left + markSize * 3 / 4, mark.Top + markSize / 3) });
            }
        }
        if (Focused && ShowFocusCues)
        {
            bounds.Inflate(-4, -4);
            ControlPaint.DrawFocusRectangle(canvas, bounds, Appearance.Ink, Appearance.Canvas);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) cover.Dispose();
        base.Dispose(disposing);
    }
}
