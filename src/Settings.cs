using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Win32;

internal sealed class GameBinding
{
    public string Uid { get; set; }
    public string Name { get; set; }
    public string Kind { get; set; }
    public string Target { get; set; }
    public string ArtworkPath { get; set; }
    public string Source
    {
        get
        {
            switch (Kind)
            {
                case "steam": return "Steam";
                case "epic": return "Epic Games";
                case "tencent": return "腾讯游戏 · 独立登录";
                case "wegame": return "WeGame";
                default: return "快捷方式";
            }
        }
    }
}

internal sealed class Settings
{
    internal static readonly string DataPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameCardLauncher");
    private static readonly string FilePath = Path.Combine(DataPath, "bindings.xml");
    public List<GameBinding> Bindings = new List<GameBinding>();
    public string Port = "";

    public static Settings Load()
    {
        var settings = new Settings();
        if (!File.Exists(FilePath)) return settings;
        XElement root = XElement.Load(FilePath);
        if (root.Name != "gameCards") throw new InvalidDataException("绑定文件格式不正确。");
        settings.Port = (string)root.Attribute("port") ?? "";
        foreach (XElement item in root.Elements("binding"))
        {
            var card = new GameBinding { Uid = (string)item.Attribute("uid"), Name = (string)item.Attribute("name"),
                Kind = (string)item.Attribute("kind"), Target = (string)item.Attribute("target") };
            if (!String.IsNullOrEmpty(card.Uid) && !String.IsNullOrEmpty(card.Name) && !String.IsNullOrEmpty(card.Target))
                settings.Bindings.Add(card);
        }
        return settings;
    }

    public void Save()
    {
        Directory.CreateDirectory(DataPath);
        string staged = FilePath + ".tmp";
        new XElement("gameCards", new XAttribute("port", Port),
            Bindings.Select(b => new XElement("binding", new XAttribute("uid", b.Uid),
                new XAttribute("name", b.Name), new XAttribute("kind", b.Kind), new XAttribute("target", b.Target)))).Save(staged);
        if (File.Exists(FilePath)) File.Replace(staged, FilePath, null);
        else File.Move(staged, FilePath);
    }

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool AutoStart
    {
        get
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                return key != null && key.GetValue("GameCardLauncher") != null;
        }
        set
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (value) key.SetValue("GameCardLauncher", "\"" + System.Windows.Forms.Application.ExecutablePath + "\" --tray");
                else key.DeleteValue("GameCardLauncher", false);
            }
        }
    }

    public static void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(DataPath);
            string log = Path.Combine(DataPath, "activity.log");
            if (File.Exists(log) && new FileInfo(log).Length > 128 * 1024)
                File.WriteAllText(log, "");
            File.AppendAllText(log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + message + Environment.NewLine);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

internal static partial class GameLibrary
{
    private static string SteamPath(string name)
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
            return key == null ? "" : Convert.ToString(key.GetValue(name));
    }

    public static List<GameBinding> InstalledSteamGames()
    {
        var games = new Dictionary<string, GameBinding>();
        var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string steam = SteamPath("SteamPath");
        if (String.IsNullOrWhiteSpace(steam)) return new List<GameBinding>();
        string mainApps = Path.Combine(steam, "steamapps");
        libraries.Add(mainApps);
        try
        {
            string index = Path.Combine(mainApps, "libraryfolders.vdf");
            if (File.Exists(index))
                foreach (Match match in Regex.Matches(File.ReadAllText(index), "^\\s*\"path\"\\s+\"([^\"]+)\"", RegexOptions.Multiline))
                    libraries.Add(Path.Combine(match.Groups[1].Value.Replace(@"\\", @"\"), "steamapps"));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        foreach (string library in libraries)
        {
            try
            {
                if (!Directory.Exists(library)) continue;
                foreach (string file in Directory.GetFiles(library, "appmanifest_*.acf"))
                {
                    try
                    {
                        string text = File.ReadAllText(file);
                        string id = Regex.Match(text, "^\\s*\"appid\"\\s+\"([0-9]+)\"", RegexOptions.Multiline).Groups[1].Value;
                        string name = Regex.Match(text, "^\\s*\"name\"\\s+\"([^\"]+)\"", RegexOptions.Multiline).Groups[1].Value;
                        if (id.Length > 0 && id != "228980" && name.Length > 0)
                        {
                            string cache = Path.Combine(steam, "appcache", "librarycache");
                            games[id] = new GameBinding { Name = name, Kind = "steam", Target = id,
                                ArtworkPath = SteamArtwork(cache, id) };
                        }
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return games.Values.OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private static string SteamArtwork(string cache, string id)
    {
        string entry = Path.Combine(cache, id);
        return LocalFiles(entry, "library_capsule_schinese.jpg", true).FirstOrDefault()
            ?? LocalFiles(entry, "library_600x900.jpg", true).FirstOrDefault()
            ?? LocalFiles(entry, "library_capsule.jpg", true).FirstOrDefault()
            ?? new[] { Path.Combine(cache, id + "_library_600x900.jpg"), Path.Combine(entry, "header.jpg"),
                Path.Combine(cache, id + "_header.jpg") }
            .FirstOrDefault(File.Exists)
            ?? LocalFiles(entry, "library_header*.jpg", true).FirstOrDefault()
            ?? LocalFiles(entry, "header.jpg", true).FirstOrDefault();
    }

    public static void Launch(GameBinding game)
    {
        if (game.Kind == "steam")
        {
            uint appId;
            if (!UInt32.TryParse(game.Target, out appId) || appId == 0) throw new InvalidOperationException("Steam AppID 无效。");
            string executable = SteamPath("SteamExe");
            if (File.Exists(executable))
                Process.Start(new ProcessStartInfo(executable, "-applaunch " + appId) { UseShellExecute = true });
            else
                Process.Start(new ProcessStartInfo("steam://rungameid/" + appId) { UseShellExecute = true });
            return;
        }
        if (game.Kind == "epic")
        {
            string[] ids = game.Target.Split(':');
            if (ids.Length != 3 || ids.Any(id => !Regex.IsMatch(id, @"\A[A-Za-z0-9_-]+\z")))
                throw new InvalidOperationException("Epic Games 游戏标识无效。");
            string uri = "com.epicgames.launcher://apps/" + String.Join("%3A", ids) + "?action=launch&silent=true";
            Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
            return;
        }
        if (game.Kind != "shortcut" && game.Kind != "tencent" && game.Kind != "wegame")
            throw new InvalidOperationException("此启动类型无法识别。");
        string extension = Path.GetExtension(game.Target).ToLowerInvariant();
        if (!File.Exists(game.Target)) throw new FileNotFoundException("启动文件已移动或删除，请重新选择。");
        if (extension != ".lnk" && extension != ".url" && extension != ".exe")
            throw new InvalidOperationException("请选择游戏快捷方式或启动程序。");
        Process.Start(new ProcessStartInfo(game.Target) {
            UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(game.Target)
        });
    }
}
