using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

internal static partial class GameLibrary
{
    public static List<GameBinding> DiscoverGames()
    {
        var games = InstalledSteamGames();
        AddEpicGames(games);
        AddTencentGames(games);
        AddWindowsShortcuts(games);
        return games.OrderBy(game => game.Kind == "tencent" || game.Kind == "wegame" ? 0 : game.Kind == "shortcut" ? 2 : 1)
            .ThenBy(game => game.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public static string CoverFor(GameBinding game)
    {
        if (game.Kind == "shortcut" || game.Kind == "tencent" || game.Kind == "wegame")
            return CoverBeside(game.Target) ?? game.ArtworkPath ?? ShortcutCover(game.Target);
        if (File.Exists(game.ArtworkPath)) return game.ArtworkPath;
        if (game.Kind == "steam" && Regex.IsMatch(game.Target ?? "", @"\A[0-9]+\z"))
        {
            string steam = SteamPath("SteamPath");
            if (IsLocalPath(steam)) return SteamArtwork(Path.Combine(steam, "appcache", "librarycache"), game.Target);
        }
        if (game.Kind == "epic")
        {
            var installed = new List<GameBinding>();
            AddEpicGames(installed);
            var match = installed.FirstOrDefault(entry => String.Equals(entry.Target, game.Target, StringComparison.OrdinalIgnoreCase));
            return match == null ? null : match.ArtworkPath;
        }
        return null;
    }

    private static string CoverBeside(string path)
    {
        if (!IsLocalPath(path)) return null;
        try
        {
            return new[] { ".jpg", ".png", ".jpeg" }.Select(extension => Path.ChangeExtension(path, extension))
                .FirstOrDefault(File.Exists);
        }
        catch (ArgumentException) { return null; }
    }

    private static string ShortcutCover(string path)
    {
        if (!IsLocalPath(path) || !File.Exists(path)) return null;
        string extension = Path.GetExtension(path);
        if (extension.Equals(".exe", StringComparison.OrdinalIgnoreCase)) return path;
        if (!extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase)) return null;
        Type shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null) return null;
        object shell = null;
        try
        {
            shell = Activator.CreateInstance(shellType);
            string artwork;
            ShortcutExecutable(shell, path, out artwork);
            return CoverBeside(artwork) ?? artwork;
        }
        catch (COMException) { return null; }
        finally { if (shell != null) Marshal.ReleaseComObject(shell); }
    }

    private static void AddEpicGames(List<GameBinding> games)
    {
        if (!HasProtocol("com.epicgames.launcher")) return;
        string manifests = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Epic", "EpicGamesLauncher", "Data", "Manifests");
        var serializer = new JavaScriptSerializer();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string file in LocalFiles(manifests, "*.item", false))
        {
            try
            {
                var item = serializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(file));
                if (item == null || !Object.Equals(EpicValue(item, "bIsExecutable"), true) ||
                    Object.Equals(EpicValue(item, "bIsIncompleteInstall"), true)) continue;
                string name = EpicValue(item, "DisplayName") as string;
                string install = EpicValue(item, "InstallLocation") as string;
                string exe = EpicValue(item, "LaunchExecutable") as string;
                var ids = new[] { EpicValue(item, "CatalogNamespace") as string,
                    EpicValue(item, "CatalogItemId") as string, EpicValue(item, "AppName") as string };
                if (String.IsNullOrWhiteSpace(name) || !IsLocalPath(install) || String.IsNullOrEmpty(exe) ||
                    Path.IsPathRooted(exe) || !File.Exists(Path.Combine(install, exe)) ||
                    ids.Any(id => String.IsNullOrEmpty(id) || !Regex.IsMatch(id, @"\A[A-Za-z0-9_-]+\z"))) continue;
                string target = String.Join(":", ids);
                if (seen.Add(target))
                {
                    string launchPath = Path.Combine(install, exe);
                    games.Add(new GameBinding { Name = name, Kind = "epic", Target = target,
                        ArtworkPath = CoverBeside(launchPath) ?? launchPath });
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
        }
    }

    private static object EpicValue(Dictionary<string, object> item, string key)
    {
        object value;
        return item.TryGetValue(key, out value) ? value : null;
    }

    private static void AddWindowsShortcuts(List<GameBinding> games)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var epicIds = new HashSet<string>(games.Where(game => game.Kind == "epic").Select(game => game.Target),
            StringComparer.OrdinalIgnoreCase);
        Type shellType = Type.GetTypeFromProgID("WScript.Shell");
        dynamic shell = null;
        try { if (shellType != null) shell = Activator.CreateInstance(shellType); }
        catch (COMException) { }
        try
        {
            foreach (var folder in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory,
                Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms })
            {
                bool startMenu = folder == Environment.SpecialFolder.Programs || folder == Environment.SpecialFolder.CommonPrograms;
                foreach (string path in LocalFiles(Environment.GetFolderPath(folder), "*", startMenu))
                {
                    string name = Path.GetFileNameWithoutExtension(path);
                    string extension = Path.GetExtension(path);
                    if (Regex.IsMatch(name, @"卸载|\b(?:uninstall|uninstaller)\b", RegexOptions.IgnoreCase)) continue;

                    string entry = null;
                    string artwork = null;
                    if (extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) && shell != null)
                        entry = ShortcutExecutable(shell, path, out artwork);
                    else if (extension.Equals(".url", StringComparison.OrdinalIgnoreCase))
                        entry = GameUrl(path, epicIds);
                    if (entry != null && seen.Add(entry))
                        games.Add(new GameBinding { Name = name, Kind = "shortcut", Target = path, ArtworkPath = artwork });
                }
            }
        }
        finally { if (shell != null) Marshal.ReleaseComObject(shell); }
    }

    private static string ShortcutExecutable(object shellObject, string path, out string artwork)
    {
        artwork = null;
        dynamic shell = shellObject;
        dynamic shortcut = null;
        try
        {
            shortcut = shell.CreateShortcut(path);
            string target = shortcut.TargetPath;
            if (!IsLocalPath(target) || !String.Equals(Path.GetExtension(target), ".exe", StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(target)) return null;
            string executable = Path.GetFileNameWithoutExtension(target);
            string arguments = shortcut.Arguments;
            if (executable.StartsWith("unins", StringComparison.OrdinalIgnoreCase) ||
                (String.IsNullOrWhiteSpace(arguments) && Regex.IsMatch(executable,
                    @"\A(?:steam|wegame|EpicGamesLauncher|LauncherPatcher)\z", RegexOptions.IgnoreCase))) return null;
            artwork = target;
            return target + "\n" + arguments + "\n" + (string)shortcut.WorkingDirectory;
        }
        catch (COMException) { return null; }
        finally { if (shortcut != null) Marshal.ReleaseComObject(shortcut); }
    }

    private static string GameUrl(string path, HashSet<string> epicIds)
    {
        try
        {
            string line = File.ReadLines(path).FirstOrDefault(text => text.StartsWith("URL=", StringComparison.OrdinalIgnoreCase));
            if (line == null) return null;
            string url = line.Substring(4).Trim();
            if (Regex.IsMatch(url, @"\Awegame://action=StartFor&game_id=[0-9]+(?:&|\z)", RegexOptions.IgnoreCase) &&
                HasProtocol("wegame")) return url;
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return null;
            if (uri.Scheme == "com.epicgames.launcher" && uri.Host == "apps" &&
                Regex.IsMatch(uri.Query, @"(?:[?&])action=launch(?:&|\z)", RegexOptions.IgnoreCase) &&
                HasProtocol(uri.Scheme) && !epicIds.Contains(Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'))))
                return url;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return null;
    }

    private static bool HasProtocol(string scheme)
    {
        using (var key = Registry.ClassesRoot.OpenSubKey(scheme))
            return key != null && key.GetValue("URL Protocol") != null;
    }

    private static bool IsLocalPath(string path)
    {
        return !String.IsNullOrEmpty(path) && Regex.IsMatch(path, @"\A[A-Za-z]:[\\/]");
    }

    private static IEnumerable<string> LocalFiles(string directory, string pattern, bool recurse)
    {
        if (!IsLocalPath(directory)) yield break;
        var pending = new Stack<string>();
        pending.Push(directory);
        while (pending.Count != 0)
        {
            string current = pending.Pop();
            string[] files;
            try
            {
                files = Directory.GetFiles(current, pattern);
                if (recurse)
                    foreach (var child in new DirectoryInfo(current).GetDirectories())
                        if ((child.Attributes & FileAttributes.ReparsePoint) == 0) pending.Push(child.FullName);
            }
            catch (IOException) { continue; }
            catch (UnauthorizedAccessException) { continue; }
            foreach (string file in files) yield return file;
        }
    }
}
