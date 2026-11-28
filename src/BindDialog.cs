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
    private readonly ListView games = new ListView();
    private readonly ListView links = new ListView();
    private readonly ImageList artwork = new ImageList();
    private readonly TextBox shortcutPath = new TextBox();
    private readonly TextBox shortcutName = new TextBox();
    private readonly Panel galleryPanel = new Panel();
    private readonly Panel linksPanel = new Panel();
    private readonly Panel shortcutPanel = new Panel();
    public GameBinding Game { get; private set; }

    public BindDialog(GameBinding existing)
    {
        Text = existing == null ? "选择这张卡的游戏" : "修改卡片绑定";
        Font = new Font("Microsoft YaHei UI", 10);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        ClientSize = new Size(690, 505);
        BackColor = Color.FromArgb(246, 248, 252);
        AutoScaleMode = AutoScaleMode.Dpi;

        discovered.Text = "游戏陈列台";
        discovered.AutoSize = true;
        discovered.Location = new Point(20, 17);
        windowsShortcuts.Text = "Windows 快捷方式";
        windowsShortcuts.AutoSize = true;
        windowsShortcuts.Location = new Point(165, 17);
        shortcut.Text = "手动添加";
        shortcut.AutoSize = true;
        shortcut.Location = new Point(345, 17);
        Controls.AddRange(new Control[] { discovered, windowsShortcuts, shortcut });
        discovered.CheckedChanged += delegate { galleryPanel.Visible = discovered.Checked; };
        windowsShortcuts.CheckedChanged += delegate { linksPanel.Visible = windowsShortcuts.Checked; };
        shortcut.CheckedChanged += delegate { shortcutPanel.Visible = shortcut.Checked; };
        var bounds = new Rectangle(20, 51, 650, 390);
        galleryPanel.Bounds = linksPanel.Bounds = shortcutPanel.Bounds = bounds;
        Controls.AddRange(new Control[] { galleryPanel, linksPanel, shortcutPanel });

        artwork.ColorDepth = ColorDepth.Depth32Bit;
        artwork.ImageSize = new Size(130, 76);
        // Create the native list before adding disposable bitmaps.
        GC.KeepAlive(artwork.Handle);
        ConfigureGallery(galleryPanel, games);
        ConfigureGallery(linksPanel, links);
        var current = PopulateGallery(existing);
        string guide = games.Items.Count == 0 ? "暂未发现 Steam 或 Epic Games 游戏。可查看「Windows 快捷方式」。" :
            "点选游戏，再保存绑定。";
        galleryPanel.Controls.Add(LabelAt(guide, 0, 1));
        linksPanel.Controls.Add(LabelAt(links.Items.Count == 0 ? "没有可用的快捷方式。可以切到「手动添加」。" :
            "从桌面和开始菜单发现的快捷方式。请选择能启动游戏的那一项。", 0, 1));

        var help = LabelAt("选择游戏在桌面或开始菜单里的快捷方式。\r\n如果双击这个快捷方式能开游戏，碰卡也会走同一个入口。", 0, 1);
        shortcutPanel.Controls.Add(help);
        shortcutPanel.Controls.Add(LabelAt("游戏名称", 0, 74));
        shortcutName.SetBounds(0, 101, 530, 28);
        shortcutPanel.Controls.Add(shortcutName);
        shortcutPanel.Controls.Add(LabelAt("游戏快捷方式或启动程序", 0, 150));
        shortcutPath.SetBounds(0, 177, 420, 28);
        shortcutPath.ReadOnly = true;
        var browse = new Button { Text = "选择文件…", Bounds = new Rectangle(429, 174, 100, 34) };
        browse.Click += delegate { Browse(); };
        shortcutPanel.Controls.AddRange(new Control[] { shortcutPath, browse });

        var save = new Button { Text = "保存绑定", Bounds = new Rectangle(445, 451, 108, 34) };
        var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(562, 451, 108, 34) };
        save.Click += delegate { SaveBinding(); };
        Controls.AddRange(new Control[] { save, cancel });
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
        else if ((current != null && current.ListView == links) || (games.Items.Count == 0 && links.Items.Count > 0))
            windowsShortcuts.Checked = true;
        else
            discovered.Checked = true;
        Shown += delegate
        {
            if (shortcut.Checked) return;
            (discovered.Checked ? games : links).Select();
            if (current != null) current.EnsureVisible();
        };
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) artwork.Dispose();
    }

    private static Label LabelAt(string text, int x, int y)
    {
        return new Label { Text = text, AutoSize = true, Location = new Point(x, y) };
    }

    private void ConfigureGallery(Panel panel, ListView view)
    {
        view.SetBounds(0, 34, 650, 354);
        view.View = View.LargeIcon;
        view.MultiSelect = false;
        view.HideSelection = false;
        view.ShowItemToolTips = true;
        view.UseCompatibleStateImageBehavior = false;
        view.LargeImageList = artwork;
        view.DoubleClick += delegate { if (view.SelectedItems.Count == 1) SaveBinding(); };
        panel.Controls.Add(view);
    }

    private ListViewItem PopulateGallery(GameBinding existing)
    {
        ListViewItem current = null;
        var installed = GameLibrary.DiscoverGames();
        if (existing != null && (existing.Kind == "steam" || existing.Kind == "epic") &&
            !installed.Any(game => game.Kind == existing.Kind && game.Target == existing.Target))
            installed.Insert(0, existing);
        games.BeginUpdate();
        links.BeginUpdate();
        foreach (var source in installed.GroupBy(game => game.Source))
        {
            bool isShortcut = source.Key == "快捷方式";
            var view = isShortcut ? links : games;
            var group = new ListViewGroup(source.Key);
            if (!isShortcut) view.Groups.Add(group);
            foreach (GameBinding game in source)
            {
                bool matches = existing != null && game.Kind == existing.Kind &&
                    String.Equals(game.Target, existing.Target, StringComparison.OrdinalIgnoreCase);
                var selected = matches ? existing : game;
                using (var tile = RenderArtwork(game)) artwork.Images.Add(tile);
                var item = new ListViewItem(selected.Name, artwork.Images.Count - 1)
                    { Tag = selected, ToolTipText = selected.Name + " · " + selected.Source };
                if (!isShortcut) item.Group = group;
                view.Items.Add(item);
                if (matches) current = item;
            }
        }
        if (current != null) current.Selected = true;
        games.EndUpdate();
        links.EndUpdate();
        return current;
    }

    private Bitmap RenderArtwork(GameBinding game)
    {
        var tile = new Bitmap(artwork.ImageSize.Width, artwork.ImageSize.Height);
        using (Graphics canvas = Graphics.FromImage(tile))
        {
            canvas.Clear(Color.FromArgb(232, 238, 249));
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
                                canvas.DrawIcon(icon, new Rectangle((tile.Width - 36) / 2, (tile.Height - 36) / 2, 36, 36));
                                return tile;
                            }
                    }
                    else
                    {
                        using (Image cover = Image.FromFile(path))
                        {
                            double scale = Math.Max((double)tile.Width / cover.Width, (double)tile.Height / cover.Height);
                            int width = (int)Math.Ceiling(cover.Width * scale);
                            int height = (int)Math.Ceiling(cover.Height * scale);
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
            canvas.DrawIcon(SystemIcons.Application, new Rectangle((tile.Width - 32) / 2, (tile.Height - 32) / 2, 32, 32));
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
            var view = discovered.Checked ? games : links;
            if (view.SelectedItems.Count == 0) { MessageBox.Show(this, "请选择要绑定的游戏或快捷方式。", Text); return; }
            var selected = (GameBinding)view.SelectedItems[0].Tag;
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
