using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

internal static partial class GameLibrary
{
    private static void AddTencentGames(List<GameBinding> games)
    {
        const string uninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (RegistryHive hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
        foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            using (var registry = RegistryKey.OpenBaseKey(hive, view))
            using (var entries = registry.OpenSubKey(uninstallKey))
            {
                if (entries == null) continue;
                foreach (string entry in entries.GetSubKeyNames())
                {
                    using (var item = entries.OpenSubKey(entry))
                    {
                        if (item == null) continue;
                        string title = item.GetValue("DisplayName") as string;
                        if (String.IsNullOrWhiteSpace(title) ||
                            title.EndsWith("助手", StringComparison.Ordinal) ||
                            title.EndsWith("精彩时刻", StringComparison.Ordinal)) continue;
                        string install = RegisteredInstallDirectory(item);
                        if (install == null) continue;

                        string launcher = Path.Combine(install, "WeGameLauncher", "launcher.exe");
                        if (!File.Exists(launcher)) continue;
                        string direct = Path.Combine(install, "Launcher", "Client.exe");
                        bool league = title.Equals("英雄联盟", StringComparison.OrdinalIgnoreCase) &&
                            File.Exists(Path.Combine(install, "LeagueClient", "LeagueClient.exe")) && File.Exists(direct);
                        if (league) launcher = direct;
                        if (seen.Add(launcher))
                            games.Add(new GameBinding { Name = title, Kind = league ? "tencent" : "wegame", Target = launcher });
                    }
                }
            }
        }
    }

    private static string RegisteredInstallDirectory(RegistryKey entry)
    {
        try
        {
            string location = (entry.GetValue("InstallLocation") as string ?? "").Trim().Trim('"');
            if (IsLocalPath(location) && Directory.Exists(location)) return location;

            string command = entry.GetValue("UninstallString") as string ?? "";
            var match = Regex.Match(command, @"\A\s*(?:""([^""]+\.exe)""|([^""]+?\.exe)(?=\s|\z))",
                RegexOptions.IgnoreCase);
            if (!match.Success) return null;
            string uninstaller = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
            // The uninstall entry identifies the install folder. It is never executed.
            return IsLocalPath(uninstaller) && File.Exists(uninstaller) ? Path.GetDirectoryName(uninstaller) : null;
        }
        catch (ArgumentException) { return null; }
    }
}
