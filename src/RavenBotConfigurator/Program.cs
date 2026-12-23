using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RavenBotConfigurator
{
    public static class GameLocator
    {
        public const string RavenfieldExe = "ravenfield.exe";
        public const string SteamAppId = "636480";

        public static bool IsValidGameDir(string dir)
        {
            try { return !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, RavenfieldExe)); }
            catch { return false; }
        }

        static string SettingsFile
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RavenBotConfigurator");
                return Path.Combine(dir, "settings.ini");
            }
        }

        public static string LoadSavedGameDir()
        {
            try
            {
                if (!File.Exists(SettingsFile)) return null;
                foreach (string raw in File.ReadAllLines(SettingsFile))
                {
                    string line = raw.Trim();
                    int eq = line.IndexOf('=');
                    if (eq > 0 && line.Substring(0, eq).Trim().Equals("GameDir", StringComparison.OrdinalIgnoreCase))
                        return line.Substring(eq + 1).Trim();
                }
            }
            catch { }
            return null;
        }

        public static void SaveGameDir(string dir)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));
                File.WriteAllText(SettingsFile, "GameDir=" + dir + Environment.NewLine, new UTF8Encoding(false));
            }
            catch { }
        }

        public static string FindGameDir()
        {
            string saved = LoadSavedGameDir();
            if (IsValidGameDir(saved)) return saved;

            List<string> steamRoots = new List<string>();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (k != null)
                    {
                        string p = k.GetValue("SteamPath") as string;
                        if (!string.IsNullOrEmpty(p)) steamRoots.Add(p.Replace('/', '\\'));
                    }
                }
            }
            catch { }
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (k != null)
                    {
                        string p = k.GetValue("SteamExe") as string;
                        if (!string.IsNullOrEmpty(p))
                        {
                            string d = Path.GetDirectoryName(p.Replace('/', '\\'));
                            if (!string.IsNullOrEmpty(d)) steamRoots.Add(d);
                        }
                    }
                }
            }
            catch { }
            steamRoots.Add(@"C:\Program Files (x86)\Steam");
            steamRoots.Add(@"C:\Program Files\Steam");

            foreach (string root in steamRoots)
            {
                string dir = Path.Combine(root, @"steamapps\common\Ravenfield");
                if (IsValidGameDir(dir)) return dir;
                try
                {
                    string vdf = Path.Combine(root, @"steamapps\libraryfolders.vdf");
                    if (File.Exists(vdf))
                    {
                        string text = File.ReadAllText(vdf);
                        foreach (Match m in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
                        {
                            string lib = m.Groups[1].Value.Replace("\\\\", "\\");
                            dir = Path.Combine(lib, @"steamapps\common\Ravenfield");
                            if (IsValidGameDir(dir)) return dir;
                        }
                    }
                }
                catch { }
            }

            try
            {
                foreach (DriveInfo drv in DriveInfo.GetDrives())
                {
                    if (!drv.IsReady || drv.DriveType != DriveType.Fixed) continue;
                    string[] candidates = new string[]
                    {
                        Path.Combine(drv.RootDirectory.FullName, @"SteamLibrary\steamapps\common\Ravenfield"),
                        Path.Combine(drv.RootDirectory.FullName, @"Program Files (x86)\Steam\steamapps\common\Ravenfield"),
                        Path.Combine(drv.RootDirectory.FullName, @"Program Files\Steam\steamapps\common\Ravenfield"),
                        Path.Combine(drv.RootDirectory.FullName, @"Steam\steamapps\common\Ravenfield"),
                        Path.Combine(drv.RootDirectory.FullName, @"Games\Steam\steamapps\common\Ravenfield"),
                        Path.Combine(drv.RootDirectory.FullName, @"SteamApps\common\Ravenfield")
                    };
                    foreach (string c in candidates)
                        if (IsValidGameDir(c)) return c;
                }
            }
            catch { }

            return null;
        }
    }

    public static class PluginInstaller
    {
        public const string ResourceName = "RavenBot.Plugin.dll";
        public const string PluginFileName = "RavenBot.dll";

        public static byte[] GetEmbeddedPluginBytes()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            {
                if (s == null) throw new InvalidOperationException("Embedded plugin resource not found: " + ResourceName);
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        public static Version GetEmbeddedVersion()
        {
            try { return Assembly.Load(GetEmbeddedPluginBytes()).GetName().Version; }
            catch { return new Version(2, 5, 0, 0); }
        }

        public static string PluginDir(string gameDir) { return Path.Combine(gameDir, @"BepInEx\plugins\RavenBot"); }
        public static string PluginPath(string gameDir) { return Path.Combine(PluginDir(gameDir), PluginFileName); }
        public static string LegacyPluginPath(string gameDir) { return Path.Combine(gameDir, @"BepInEx\plugins\RavenBot.dll"); }
        public static string ConfigPath(string gameDir) { return Path.Combine(gameDir, @"BepInEx\config\RavenBot.ini"); }
        public static string WeaponsListPath(string gameDir) { return Path.Combine(gameDir, @"BepInEx\config\RavenBotWeapons.txt"); }

        public static bool HasBepInEx(string gameDir)
        {
            try { return File.Exists(Path.Combine(gameDir, @"BepInEx\core\BepInEx.dll")) || Directory.Exists(Path.Combine(gameDir, "BepInEx")); }
            catch { return false; }
        }

        public static Version GetInstalledVersion(string gameDir)
        {
            try
            {
                string p = PluginPath(gameDir);
                if (File.Exists(p)) return AssemblyName.GetAssemblyName(p).Version;
            }
            catch { }
            return null;
        }

        /// <summary>Install (or update) the plugin. Returns true when a file was written.</summary>
        public static bool Install(string gameDir, bool force)
        {
            if (!GameLocator.IsValidGameDir(gameDir)) throw new InvalidOperationException("游戏目录无效：未找到 ravenfield.exe。");
            if (!HasBepInEx(gameDir)) throw new InvalidOperationException("游戏目录中未找到 BepInEx。请先安装 BepInEx 5（或使用包含 BepInEx 的整合包）。");
            string dir = PluginDir(gameDir);
            Directory.CreateDirectory(dir);
            string target = PluginPath(gameDir);
            byte[] bytes = GetEmbeddedPluginBytes();
            Version embedded = Assembly.Load(bytes).GetName().Version;
            Version installed = GetInstalledVersion(gameDir);
            bool changed = false;
            if (force || installed == null || installed != embedded || !File.Exists(target))
            {
                File.WriteAllBytes(target, bytes);
                changed = true;
            }
            // Clean up legacy single-file install so the plugin is never loaded twice.
            try { if (File.Exists(LegacyPluginPath(gameDir))) File.Delete(LegacyPluginPath(gameDir)); } catch { }
            return changed;
        }

        public static bool Uninstall(string gameDir)
        {
            bool removed = false;
            try
            {
                string dir = PluginDir(gameDir);
                if (Directory.Exists(dir)) { Directory.Delete(dir, true); removed = true; }
            }
            catch { }
            try
            {
                string legacy = LegacyPluginPath(gameDir);
                if (File.Exists(legacy)) { File.Delete(legacy); removed = true; }
            }
            catch { }
            return removed;
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length > 0)
            {
                string cmd = args[0].ToLowerInvariant();
                if (cmd == "--install")
                {
                    try
                    {
                        string dir = args.Length > 1 ? args[1] : GameLocator.FindGameDir();
                        if (dir == null) return 2;
                        PluginInstaller.Install(dir, true);
                        string cfg = PluginInstaller.ConfigPath(dir);
                        if (!File.Exists(cfg))
                        {
                            Directory.CreateDirectory(Path.GetDirectoryName(cfg));
                            File.WriteAllText(cfg, new BotConfig().Serialize(), new UTF8Encoding(false));
                        }
                        GameLocator.SaveGameDir(dir);
                        return 0;
                    }
                    catch { return 3; }
                }
                if (cmd == "--uninstall")
                {
                    try
                    {
                        string dir = args.Length > 1 ? args[1] : GameLocator.FindGameDir();
                        if (dir == null) return 2;
                        PluginInstaller.Uninstall(dir);
                        return 0;
                    }
                    catch { return 3; }
                }
                if (cmd == "--uitest")
                {
                    MainForm f = new MainForm();
                    Timer t = new Timer();
                    t.Interval = 1800;
                    t.Tick += delegate { t.Stop(); f.Close(); };
                    t.Start();
                    Application.Run(f);
                    return 0;
                }
            }

            Application.Run(new MainForm());
            return 0;
        }
    }
}
