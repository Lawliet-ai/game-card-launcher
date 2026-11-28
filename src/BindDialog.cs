using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

internal sealed class BindDialog : Form
{
    private readonly RadioButton steam = new RadioButton();
    private readonly RadioButton shortcut = new RadioButton();
    private readonly TextBox filter = new TextBox();
    private readonly ListBox games = new ListBox();
    private readonly TextBox shortcutPath = new TextBox();
    private readonly TextBox shortcutName = new TextBox();
    private readonly Panel steamPanel = new Panel();
    private readonly Panel shortcutPanel = new Panel();
    private readonly List<GameBinding> installed;
    public GameBinding Game { get; private set; }

    public BindDialog(GameBinding existing)
    {
        installed = GameLibrary.InstalledSteamGames();
        Text = existing == null ? "选择这张卡的游戏" : "修改卡片绑定";
        Font = new Font("Microsoft YaHei UI", 10);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        ClientSize = new Size(570, 420);
        AutoScaleMode = AutoScaleMode.Dpi;

        steam.Text = "Steam 游戏";
        steam.AutoSize = true;
        steam.Location = new Point(20, 17);
        shortcut.Text = "WeGame / 其他快捷方式";
        shortcut.AutoSize = true;
        shortcut.Location = new Point(165, 17);
        Controls.AddRange(new Control[] { steam, shortcut });
        steam.CheckedChanged += delegate { steamPanel.Visible = steam.Checked; shortcutPanel.Visible = shortcut.Checked; };
        shortcut.CheckedChanged += delegate { steamPanel.Visible = steam.Checked; shortcutPanel.Visible = shortcut.Checked; };
        var bounds = new Rectangle(20, 51, 530, 304);
        steamPanel.Bounds = shortcutPanel.Bounds = bounds;
        Controls.AddRange(new Control[] { steamPanel, shortcutPanel });

        steamPanel.Controls.Add(LabelAt("搜索已安装的 Steam 游戏", 0, 1));
        filter.SetBounds(0, 29, 530, 28);
        filter.TextChanged += delegate { FilterGames(null); };
        steamPanel.Controls.Add(filter);
        games.SetBounds(0, 65, 530, 200);
        games.DisplayMember = "Name";
        games.DoubleClick += delegate { if (games.SelectedItem != null) SaveBinding(); };
        steamPanel.Controls.Add(games);
        steamPanel.Controls.Add(LabelAt(installed.Count == 0 ? "没找到已安装的 Steam 游戏。也可以用快捷方式绑定。" : "选择游戏后点击「保存绑定」。", 0, 275));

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

        var save = new Button { Text = "保存绑定", Bounds = new Rectangle(325, 370, 108, 34) };
        var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(442, 370, 108, 34) };
        save.Click += delegate { SaveBinding(); };
        Controls.AddRange(new Control[] { save, cancel });
        AcceptButton = save;
        CancelButton = cancel;

        if (existing != null && existing.Kind == "shortcut")
        {
            shortcutName.Text = existing.Name;
            shortcutPath.Text = existing.Target;
            shortcut.Checked = true;
        }
        else
        {
            steam.Checked = true;
            FilterGames(existing == null ? null : existing.Target);
        }
    }

    private static Label LabelAt(string text, int x, int y)
    {
        return new Label { Text = text, AutoSize = true, Location = new Point(x, y) };
    }

    private void FilterGames(string preferredId)
    {
        var selected = games.SelectedItem as GameBinding;
        if (preferredId == null && selected != null) preferredId = selected.Target;
        games.BeginUpdate();
        games.Items.Clear();
        foreach (GameBinding game in installed.Where(g => g.Name.IndexOf(filter.Text.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0))
        {
            games.Items.Add(game);
            if (game.Target == preferredId) games.SelectedItem = game;
        }
        games.EndUpdate();
        if (games.SelectedIndex < 0 && games.Items.Count == 1) games.SelectedIndex = 0;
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
        if (steam.Checked)
        {
            var selected = games.SelectedItem as GameBinding;
            if (selected == null) { MessageBox.Show(this, "请选择一个 Steam 游戏。", Text); return; }
            Game = new GameBinding { Name = selected.Name, Kind = "steam", Target = selected.Target };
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
