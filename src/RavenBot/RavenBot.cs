using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace RavenBot
{
    public enum BotSide
    {
        Enemy,
        Ally,
        Both,
        RedOnly,
        BlueOnly
    }

    public enum BotSkill
    {
        Beginner,
        Normal,
        Veteran,
        Elite
    }

    /// <summary>
    /// Plain INI-style configuration shared between the plugin and the external
    /// WinForms configurator (RavenBot.ini inside BepInEx\config).
    /// </summary>
    public class BotConfig
    {
        public bool Enabled = true;
        public BotSide Side = BotSide.Enemy;
        public int BotCount = 8;
        public int SquadSize = 4;
        public bool Respawn = true;
        public float RespawnDelay = 5f;
        public BotSkill Skill = BotSkill.Normal;
        public float ReactionMin = 0.35f;
        public float ReactionMax = 0.75f;
        public float Accuracy = 0.65f;
        public float HeadshotRate = 0.15f;
        public float EngageRange = 180f;
        public float MoveSpeed = 1f;
        public float Health = 100f;
        public float DamageMult = 1f;
        public float HealthRegenPerSecond = 0f;
        public int AmmoRegenPerSecond = 0;
        public float PlayerHealthRegenPerSecond = 0f;
        public int PlayerAmmoRegenPerSecond = 0;
        public float PlayerMoveSpeed = 1f;
        public string PlayerHealth = "100";
        public bool AlwaysCharge = false;
        public bool IgnoreFOV = false;
        public bool CanSprint = true;
        public bool ShowKillMessage = true;
        public bool NoTicketDrain = true;
        public string WeaponPrimary = "";
        public string WeaponSecondary = "";
        public string WeaponGear1 = "";
        public string WeaponGear2 = "";
        public string WeaponGear3 = "";
        public string CustomNames = "";
        public string NamePrefix = "";
        public string SkinName = "";
        public bool ShowOverlay = true;
        public KeyCode ToggleKey = KeyCode.F8;
        public KeyCode ReloadKey = KeyCode.F9;

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public const int PlayerHealthMaxDigits = 90;
        public static readonly string PlayerHealthMax = new string('9', PlayerHealthMaxDigits);

        public static BotConfig Load(string path)
        {
            BotConfig c = new BotConfig();
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string rawLine = lines[i];
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == ';' || line[0] == '[') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1).Trim();
                if (key.Equals("nameprefix", StringComparison.OrdinalIgnoreCase))
                {
                    // Preserve the literal prefix, including intentional leading/trailing spaces.
                    int rawEq = rawLine.IndexOf('=');
                    if (rawEq >= 0) val = rawLine.Substring(rawEq + 1);
                }
                c.Apply(key, val);
            }
            c.Sanitize();
            return c;
        }

        void Apply(string key, string val)
        {
            switch (key.ToLowerInvariant())
            {
                case "enabled": Enabled = ParseBool(val, Enabled); break;
                case "side":
                {
                    string sideVal = val.Trim();
                    if (sideVal.Equals("red", StringComparison.OrdinalIgnoreCase) || sideVal == "\u7EA2\u65B9" || sideVal == "\u4EC5\u7EA2\u65B9") sideVal = "RedOnly";
                    else if (sideVal.Equals("blue", StringComparison.OrdinalIgnoreCase) || sideVal == "\u84DD\u65B9" || sideVal == "\u4EC5\u84DD\u65B9") sideVal = "BlueOnly";
                    Side = ParseEnum<BotSide>(sideVal, Side);
                    break;
                }
                case "botcount": BotCount = ParseInt(val, BotCount); break;
                case "squadsize": SquadSize = ParseInt(val, SquadSize); break;
                case "respawn": Respawn = ParseBool(val, Respawn); break;
                case "respawndelay": RespawnDelay = ParseFloat(val, RespawnDelay); break;
                case "skill": Skill = ParseEnum<BotSkill>(val, Skill); break;
                case "reactionmin": ReactionMin = ParseFloat(val, ReactionMin); break;
                case "reactionmax": ReactionMax = ParseFloat(val, ReactionMax); break;
                case "accuracy": Accuracy = ParseFloat(val, Accuracy); break;
                case "headshotrate": HeadshotRate = ParseFloat(val, HeadshotRate); break;
                case "engagerange": EngageRange = ParseFloat(val, EngageRange); break;
                case "movespeed": MoveSpeed = ParseFloat(val, MoveSpeed); break;
                case "health": Health = ParseFloat(val, Health); break;
                case "damagemult": DamageMult = ParseFloat(val, DamageMult); break;
                case "healthregenpersecond": HealthRegenPerSecond = ParseFloat(val, HealthRegenPerSecond); break;
                case "ammoregenpersecond": AmmoRegenPerSecond = ParseInt(val, AmmoRegenPerSecond); break;
                case "playerhealthregenpersecond": PlayerHealthRegenPerSecond = ParseFloat(val, PlayerHealthRegenPerSecond); break;
                case "playerammoregenpersecond": PlayerAmmoRegenPerSecond = ParseInt(val, PlayerAmmoRegenPerSecond); break;
                case "playermovespeed": PlayerMoveSpeed = ParseFloat(val, PlayerMoveSpeed); break;
                case "playerhealth": PlayerHealth = NormalizePlayerHealth(val, PlayerHealth); break;
                case "alwayscharge": AlwaysCharge = ParseBool(val, AlwaysCharge); break;
                case "ignorefov": IgnoreFOV = ParseBool(val, IgnoreFOV); break;
                case "cansprint": CanSprint = ParseBool(val, CanSprint); break;
                case "showkillmessage": ShowKillMessage = ParseBool(val, ShowKillMessage); break;
                case "noticketdrain": NoTicketDrain = ParseBool(val, NoTicketDrain); break;
                case "weaponprimary": WeaponPrimary = val; break;
                case "weaponsecondary": WeaponSecondary = val; break;
                case "weapongear1": WeaponGear1 = val; break;
                case "weapongear2": WeaponGear2 = val; break;
                case "weapongear3": WeaponGear3 = val; break;
                case "customnames": CustomNames = val; break;
                case "nameprefix": NamePrefix = val; break;
                case "skinname": SkinName = val; break;
                case "showoverlay": ShowOverlay = ParseBool(val, ShowOverlay); break;
                case "togglekey": ToggleKey = ParseKey(val, ToggleKey); break;
                case "reloadkey": ReloadKey = ParseKey(val, ReloadKey); break;
            }
        }

        static float FixFloat(float v, float fallback)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return fallback;
            return v;
        }

        public static string NormalizeWeaponValue(string s)
        {
            if (s == null) return "";
            s = s.Trim();
            if (s.Length == 0) return "";
            if (s.Equals("random", StringComparison.OrdinalIgnoreCase) || s == "\u968F\u673A") return "";
            if (s.Equals("none", StringComparison.OrdinalIgnoreCase) || s == "\u65E0") return "none";
            return s;
        }

        public static string NormalizeSkinName(string s)
        {
            if (s == null) return "";
            s = s.Trim();
            if (s.Length == 0) return "";
            if (s.Equals("default", StringComparison.OrdinalIgnoreCase) || s == "\u9ED8\u8BA4" || s == "\u9ED8\u8BA4\uFF08\u6309\u9635\u8425\uFF09" || s == "\u9ED8\u8BA4(\u6309\u9635\u8425)") return "";
            return s;
        }

        public void Sanitize()
        {
            BotCount = Mathf.Clamp(BotCount, 1, 200);
            SquadSize = Mathf.Clamp(SquadSize, 1, 6);
            RespawnDelay = Mathf.Clamp(FixFloat(RespawnDelay, 5f), 0f, 60f);
            ReactionMin = Mathf.Clamp(FixFloat(ReactionMin, 0.35f), 0f, 5f);
            ReactionMax = Mathf.Clamp(FixFloat(ReactionMax, 0.75f), 0f, 5f);
            if (ReactionMin > ReactionMax)
            {
                float t = ReactionMin;
                ReactionMin = ReactionMax;
                ReactionMax = t;
            }
            Accuracy = Mathf.Clamp01(FixFloat(Accuracy, 0.65f));
            HeadshotRate = Mathf.Clamp01(FixFloat(HeadshotRate, 0.15f));
            EngageRange = Mathf.Clamp(FixFloat(EngageRange, 180f), 10f, 1000f);
            MoveSpeed = Mathf.Clamp(FixFloat(MoveSpeed, 1f), 0.2f, 3f);
            Health = Mathf.Clamp(FixFloat(Health, 100f), 10f, 2000f);
            DamageMult = Mathf.Clamp(FixFloat(DamageMult, 1f), 0.1f, 5f);
            HealthRegenPerSecond = Mathf.Clamp(FixFloat(HealthRegenPerSecond, 0f), 0f, 2000f);
            AmmoRegenPerSecond = Mathf.Clamp(AmmoRegenPerSecond, 0, 9999);
            PlayerHealthRegenPerSecond = Mathf.Clamp(FixFloat(PlayerHealthRegenPerSecond, 0f), 0f, 2000f);
            PlayerAmmoRegenPerSecond = Mathf.Clamp(PlayerAmmoRegenPerSecond, 0, 9999);
            PlayerMoveSpeed = Mathf.Clamp(FixFloat(PlayerMoveSpeed, 1f), 0.2f, 3.0f);
            PlayerHealth = NormalizePlayerHealth(PlayerHealth, "100");
            WeaponPrimary = NormalizeWeaponValue(WeaponPrimary);
            WeaponSecondary = NormalizeWeaponValue(WeaponSecondary);
            WeaponGear1 = NormalizeWeaponValue(WeaponGear1);
            WeaponGear2 = NormalizeWeaponValue(WeaponGear2);
            WeaponGear3 = NormalizeWeaponValue(WeaponGear3);
            SkinName = NormalizeSkinName(SkinName);
            if (CustomNames == null) CustomNames = "";
            if (NamePrefix == null) NamePrefix = "";
            NamePrefix = NamePrefix.Replace("\r", " ").Replace("\n", " ").Replace("\0", "");
            if (NamePrefix.Length > 64) NamePrefix = NamePrefix.Substring(0, 64);
        }

        public static string Serialize(BotConfig c)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# RavenBot v2 configuration. The plugin reloads this file automatically when saved.");
            sb.AppendLine("# Weapon slots: empty = random/vanilla AI choice, none = no weapon, otherwise exact weapon name.");
            sb.AppendLine("Enabled=" + (c.Enabled ? "1" : "0"));
            sb.AppendLine("Side=" + c.Side);
            sb.AppendLine("BotCount=" + c.BotCount.ToString(Inv));
            sb.AppendLine("SquadSize=" + c.SquadSize.ToString(Inv));
            sb.AppendLine("Respawn=" + (c.Respawn ? "1" : "0"));
            sb.AppendLine("RespawnDelay=" + c.RespawnDelay.ToString("0.###", Inv));
            sb.AppendLine("Skill=" + c.Skill);
            sb.AppendLine("ReactionMin=" + c.ReactionMin.ToString("0.###", Inv));
            sb.AppendLine("ReactionMax=" + c.ReactionMax.ToString("0.###", Inv));
            sb.AppendLine("Accuracy=" + c.Accuracy.ToString("0.####", Inv));
            sb.AppendLine("HeadshotRate=" + c.HeadshotRate.ToString("0.####", Inv));
            sb.AppendLine("EngageRange=" + c.EngageRange.ToString("0.###", Inv));
            sb.AppendLine("MoveSpeed=" + c.MoveSpeed.ToString("0.###", Inv));
            sb.AppendLine("Health=" + c.Health.ToString("0.###", Inv));
            sb.AppendLine("DamageMult=" + c.DamageMult.ToString("0.###", Inv));
            sb.AppendLine("HealthRegenPerSecond=" + c.HealthRegenPerSecond.ToString("0.###", Inv));
            sb.AppendLine("AmmoRegenPerSecond=" + c.AmmoRegenPerSecond.ToString(Inv));
            sb.AppendLine("PlayerHealthRegenPerSecond=" + c.PlayerHealthRegenPerSecond.ToString("0.###", Inv));
            sb.AppendLine("PlayerAmmoRegenPerSecond=" + c.PlayerAmmoRegenPerSecond.ToString(Inv));
            sb.AppendLine("PlayerMoveSpeed=" + c.PlayerMoveSpeed.ToString("0.###", Inv));
            sb.AppendLine("PlayerHealth=" + (c.PlayerHealth ?? "100"));
            sb.AppendLine("AlwaysCharge=" + (c.AlwaysCharge ? "1" : "0"));
            sb.AppendLine("IgnoreFOV=" + (c.IgnoreFOV ? "1" : "0"));
            sb.AppendLine("CanSprint=" + (c.CanSprint ? "1" : "0"));
            sb.AppendLine("ShowKillMessage=" + (c.ShowKillMessage ? "1" : "0"));
            sb.AppendLine("NoTicketDrain=" + (c.NoTicketDrain ? "1" : "0"));
            sb.AppendLine("WeaponPrimary=" + (c.WeaponPrimary ?? ""));
            sb.AppendLine("WeaponSecondary=" + (c.WeaponSecondary ?? ""));
            sb.AppendLine("WeaponGear1=" + (c.WeaponGear1 ?? ""));
            sb.AppendLine("WeaponGear2=" + (c.WeaponGear2 ?? ""));
            sb.AppendLine("WeaponGear3=" + (c.WeaponGear3 ?? ""));
            sb.AppendLine("CustomNames=" + (c.CustomNames ?? ""));
            sb.AppendLine("NamePrefix=" + (c.NamePrefix ?? ""));
            sb.AppendLine("SkinName=" + (c.SkinName ?? ""));
            sb.AppendLine("ShowOverlay=" + (c.ShowOverlay ? "1" : "0"));
            sb.AppendLine("ToggleKey=" + c.ToggleKey);
            sb.AppendLine("ReloadKey=" + c.ReloadKey);
            return sb.ToString();
        }

        static bool ParseBool(string s, bool fallback)
        {
            if (s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase) || s.Equals("yes", StringComparison.OrdinalIgnoreCase) || s.Equals("on", StringComparison.OrdinalIgnoreCase)) return true;
            if (s == "0" || s.Equals("false", StringComparison.OrdinalIgnoreCase) || s.Equals("no", StringComparison.OrdinalIgnoreCase) || s.Equals("off", StringComparison.OrdinalIgnoreCase)) return false;
            return fallback;
        }

        static float ParseFloat(string s, float fallback)
        {
            float v;
            if (float.TryParse(s, NumberStyles.Float, Inv, out v)) return v;
            return fallback;
        }

        static int ParseInt(string s, int fallback)
        {
            int v;
            if (int.TryParse(s, NumberStyles.Integer, Inv, out v)) return v;
            return fallback;
        }

        static string NormalizePlayerHealth(string s, string fallback)
        {
            if (s == null) return fallback;
            s = s.Trim();
            if (s.Length == 0) return fallback;
            int start = 0;
            if (s[0] == '-') return "1";
            if (s[0] == '+')
            {
                start = 1;
                if (s.Length == 1) return fallback;
            }
            for (int i = start; i < s.Length; i++)
            {
                if (s[i] < '0' || s[i] > '9') return fallback;
            }
            int first = start;
            while (first < s.Length - 1 && s[first] == '0') first++;
            string digits = s.Substring(first);
            if (digits.Length == 1 && digits[0] == '0') return "1";
            if (digits.Length > PlayerHealthMaxDigits) return PlayerHealthMax;
            return digits;
        }

        static T ParseEnum<T>(string s, T fallback) where T : struct
        {
            try
            {
                if (Enum.IsDefined(typeof(T), s)) return (T)Enum.Parse(typeof(T), s, true);
            }
            catch { }
            return fallback;
        }

        static KeyCode ParseKey(string s, KeyCode fallback)
        {
            try
            {
                KeyCode k = (KeyCode)Enum.Parse(typeof(KeyCode), s, true);
                if (Enum.IsDefined(typeof(KeyCode), k)) return k;
            }
            catch { }
            return fallback;
        }
    }

    public class BotState
    {
        public Actor actor;
        public AiActorController ai;
        public int team;
        public int seed;
        public Actor engageTarget;
        public float acquireTime;
        public float reactionTime;
        public bool aimAtHead;
        public bool respawnScheduled;
        public float respawnAt;
        public string appliedSkin;
        public string baseName;
        public string appliedName;
    }

    [BepInPlugin(Guid, "RavenBot", Version)]
    [DefaultExecutionOrder(30000)]
    public class RavenBotPlugin : BaseUnityPlugin
    {
        public const string Guid = "com.machenike.ravenbot";
        public const string Version = "2.5.0";
        public static RavenBotPlugin Instance;

        BotConfig cfg = new BotConfig();
        string configPath;
        string weaponExportPath;
        DateTime lastWriteUtc = DateTime.MinValue;
        float nextConfigPoll;
        bool fileEnabled = true;
        bool runtimeEnabled = true;

        readonly Dictionary<Actor, BotState> bots = new Dictionary<Actor, BotState>();
        readonly Dictionary<AiActorController, BotState> botsByAi = new Dictionary<AiActorController, BotState>();
        readonly HashSet<Actor> retiredActors = new HashSet<Actor>();

        bool tracking;
        ActorManager activeAm;
        int matchPlayerTeam;
        float liveSince = -1f;
        float nextSquadActionTime;
        float nextRuntimeApplyTime;
        float regenTimer;
        float nextRegenErrorLog;
        Actor playerSpeedActor;
        float playerSpeedBase = 1f;
        float playerSpeedOutput = 1f;
        bool playerSpeedTracked;
        Actor playerHealthActor;
        float playerHealthBase = 100f;
        float playerHealthOutput = 100f;
        bool playerHealthTracked;
        int nextSeed;
        int nameCursor;
        List<string> namePool = new List<string>();
        readonly HashSet<string> warnedWeapons = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> warnedSkins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        float nextWeaponExportTime;
        bool forceWeaponExport;
        float nextExportErrorLog;

        Harmony harmony;
        MethodInfo dropTargetMethod;
        bool dropTargetWarned;
        float nextErrorLogTime;

        GUIStyle overlayStyle;

        void LogInfo(string msg) { try { Logger.LogInfo("RavenBot: " + msg); } catch { } }
        void LogWarning(string msg) { try { Logger.LogWarning("RavenBot: " + msg); } catch { } }

        void Awake()
        {
            Instance = this;
            try
            {
                configPath = Path.Combine(Paths.ConfigPath, "RavenBot.ini");
                weaponExportPath = Path.Combine(Paths.ConfigPath, "RavenBotWeapons.txt");
                Directory.CreateDirectory(Paths.ConfigPath);
                if (!File.Exists(configPath))
                {
                    File.WriteAllText(configPath, BotConfig.Serialize(cfg), new UTF8Encoding(false));
                }
                BotConfig fresh = BotConfig.Load(configPath);
                cfg = fresh;
                fileEnabled = fresh.Enabled;
                runtimeEnabled = fresh.Enabled;
                lastWriteUtc = GetWriteTime();
            }
            catch (Exception e)
            {
                Logger.LogWarning("RavenBot: failed to load config: " + e.Message);
                runtimeEnabled = cfg.Enabled;
                fileEnabled = cfg.Enabled;
            }
            RebuildNamePool();
            CacheReflection();
            SetupPatches();
            Logger.LogInfo("RavenBot v" + Version + " loaded. Config: " + configPath);
        }

        void CacheReflection()
        {
            try
            {
                dropTargetMethod = typeof(AiActorController).GetMethod("DropTarget",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            }
            catch (Exception e)
            {
                LogWarning("DropTarget reflection lookup failed: " + e.Message);
            }
            if (dropTargetMethod == null) LogWarning("DropTarget reflection lookup returned null");
        }

        void SetupPatches()
        {
            harmony = new Harmony(Guid);
            int ok = 0;
            if (Patch(typeof(Actor), "IsReadyToSpawn", Type.EmptyTypes, null, "IsReadyPostfix")) ok++;
            if (Patch(typeof(AiActorController), "SetTarget", new Type[] { typeof(Actor) }, null, "SetTargetPostfix")) ok++;
            if (Patch(typeof(AiActorController), "DropTarget", Type.EmptyTypes, null, "DropTargetPostfix")) ok++;
            if (Patch(typeof(AiActorController), "GetTargetAcquiredPosition", Type.EmptyTypes, null, "GetTargetPosPostfix")) ok++;
            if (Patch(typeof(AiActorController), "WantsToFire", Type.EmptyTypes, null, "WantsToFirePostfix")) ok++;
            if (Patch(typeof(Actor), "Damage", new Type[] { typeof(DamageInfo) }, "DamagePrefix", null)) ok++;
            if (Patch(typeof(BattleMode), "ActorDied", new Type[] { typeof(Actor), typeof(Vector3), typeof(bool) }, "ActorDiedPrefix", null)) ok++;
            LogInfo("patches installed: " + ok + "/7");
        }

        bool Patch(Type type, string name, Type[] args, string prefixName, string postfixName)
        {
            try
            {
                BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                MethodInfo target = type.GetMethod(name, flags, null, args, null);
                if (target == null)
                {
                    LogWarning("patch target not found: " + type.Name + "." + name);
                    return false;
                }
                HarmonyMethod prefix = null;
                HarmonyMethod postfix = null;
                if (prefixName != null)
                {
                    MethodInfo pm = typeof(BotPatches).GetMethod(prefixName, BindingFlags.Static | BindingFlags.Public);
                    if (pm == null) { LogWarning("prefix method missing: " + prefixName); return false; }
                    prefix = new HarmonyMethod(pm);
                }
                if (postfixName != null)
                {
                    MethodInfo pm = typeof(BotPatches).GetMethod(postfixName, BindingFlags.Static | BindingFlags.Public);
                    if (pm == null) { LogWarning("postfix method missing: " + postfixName); return false; }
                    postfix = new HarmonyMethod(pm);
                }
                harmony.Patch(target, prefix, postfix, null, null, null);
                LogInfo("patched " + type.Name + "." + name);
                return true;
            }
            catch (Exception e)
            {
                LogWarning("patch failed " + type.Name + "." + name + ": " + e.Message);
                return false;
            }
        }

        void OnDestroy()
        {
            RestorePlayerMoveSpeed();
            RestorePlayerHealth();
            Instance = null;
            if (harmony != null)
            {
                try { harmony.UnpatchSelf(); } catch { }
                harmony = null;
            }
        }

        void Update()
        {
            try
            {
                CheckHotkeys();
                PollConfig();
                TickWeaponExport();
                TickMatch();
                EnforceEngagementRange();
            }
            catch (Exception e)
            {
                if (Time.unscaledTime >= nextErrorLogTime)
                {
                    nextErrorLogTime = Time.unscaledTime + 2f;
                    LogWarning("update error: " + e.Message);
                }
            }
        }

        DateTime GetWriteTime()
        {
            try
            {
                if (File.Exists(configPath)) return File.GetLastWriteTimeUtc(configPath);
            }
            catch { }
            return DateTime.MinValue;
        }

        void CheckHotkeys()
        {
            if (Input.GetKeyDown(cfg.ToggleKey))
            {
                runtimeEnabled = !runtimeEnabled;
                LogInfo("runtime " + (runtimeEnabled ? "enabled" : "disabled") + " (" + cfg.ToggleKey + ")");
                if (!runtimeEnabled)
                {
                    liveSince = -1f;
                    RestorePlayerMoveSpeed();
                    RestorePlayerHealth();
                    if (tracking && bots.Count > 0) DespawnAllBots();
                }
            }
            if (Input.GetKeyDown(cfg.ReloadKey))
            {
                if (ReloadConfig(true)) lastWriteUtc = GetWriteTime();
            }
        }

        void PollConfig()
        {
            if (Time.unscaledTime < nextConfigPoll) return;
            nextConfigPoll = Time.unscaledTime + 0.4f;
            DateTime w = GetWriteTime();
            if (w != DateTime.MinValue && w != lastWriteUtc)
            {
                if (ReloadConfig(false))
                {
                    lastWriteUtc = w;
                    LogInfo("config hot-reloaded");
                }
            }
        }

        bool ReloadConfig(bool manual)
        {
            BotConfig fresh;
            try
            {
                if (!File.Exists(configPath))
                {
                    File.WriteAllText(configPath, BotConfig.Serialize(new BotConfig()), new UTF8Encoding(false));
                }
                fresh = BotConfig.Load(configPath);
            }
            catch (Exception e)
            {
                LogWarning("config load failed: " + e.Message);
                return false;
            }
            bool enableChanged = fresh.Enabled != fileEnabled;
            cfg = fresh;
            fileEnabled = fresh.Enabled;
            if (manual || enableChanged) runtimeEnabled = fresh.Enabled;
            if (!runtimeEnabled)
            {
                liveSince = -1f;
                RestorePlayerMoveSpeed();
                RestorePlayerHealth();
            }
            warnedWeapons.Clear();
            warnedSkins.Clear();
            RebuildNamePool();
            if (manual)
            {
                LogInfo("config reloaded via " + cfg.ReloadKey + " (runtime " + (runtimeEnabled ? "ON" : "OFF") + ")");
            }
            else if (enableChanged)
            {
                LogInfo("config Enabled changed to " + (fileEnabled ? "1" : "0") + " (runtime " + (runtimeEnabled ? "ON" : "OFF") + ")");
            }
            return true;
        }

        void RebuildNamePool()
        {
            namePool = new List<string>();
            nameCursor = 0;
            if (cfg == null || string.IsNullOrEmpty(cfg.CustomNames)) return;
            string[] parts = cfg.CustomNames.Split(new char[] { ',', '\uFF0C', ';', '\uFF1B' });
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < parts.Length; i++)
            {
                string s = parts[i].Trim();
                if (s.Length == 0) continue;
                if (seen.Add(s)) namePool.Add(s);
            }
        }

        static List<string> SortDedup(List<string> names)
        {
            names.Sort(StringComparer.OrdinalIgnoreCase);
            List<string> unique = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < names.Count; i++)
            {
                if (seen.Add(names[i])) unique.Add(names[i]);
            }
            return unique;
        }

        void TickWeaponExport()
        {
            if (Time.unscaledTime < nextWeaponExportTime) return;
            int count = 0;
            try
            {
                if (WeaponManager.instance != null && WeaponManager.instance.allWeapons != null)
                {
                    count = WeaponManager.instance.allWeapons.Count;
                }
            }
            catch { }
            if (count == 0)
            {
                if (forceWeaponExport)
                {
                    TryWriteWeaponExport();
                    forceWeaponExport = false;
                }
                nextWeaponExportTime = Time.unscaledTime + 0.5f;
                return;
            }
            TryWriteWeaponExport();
            forceWeaponExport = false;
            nextWeaponExportTime = Time.unscaledTime + 2f;
        }

        void TryWriteWeaponExport()
        {
            try
            {
                string content = BuildWeaponExport();
                if (WriteFileIfChanged(weaponExportPath, content))
                {
                    LogInfo("weapon/skin list exported: " + weaponExportPath);
                }
            }
            catch (Exception e)
            {
                if (Time.unscaledTime >= nextExportErrorLog)
                {
                    nextExportErrorLog = Time.unscaledTime + 10f;
                    LogWarning("weapon export failed: " + e.Message);
                }
            }
        }

        bool WriteFileIfChanged(string path, string content)
        {
            if (File.Exists(path))
            {
                string old = File.ReadAllText(path, Encoding.UTF8);
                if (old == content) return false;
            }
            File.WriteAllText(path, content, new UTF8Encoding(false));
            return true;
        }

        string BuildWeaponExport()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# RavenBot weapon and skin list (auto-generated by the plugin, do not edit)");
            sb.AppendLine("# One item name per line under each section. Used by the RavenBot settings program.");
            List<WeaponManager.WeaponEntry> all = null;
            try
            {
                if (WeaponManager.instance != null) all = WeaponManager.instance.allWeapons;
            }
            catch { }
            AppendWeaponSection(sb, "Primary", all, WeaponManager.WeaponSlot.Primary);
            AppendWeaponSection(sb, "Secondary", all, WeaponManager.WeaponSlot.Secondary);
            AppendWeaponSection(sb, "Gear", all, WeaponManager.WeaponSlot.Gear);
            AppendWeaponSection(sb, "LargeGear", all, WeaponManager.WeaponSlot.LargeGear);
            sb.AppendLine();
            sb.AppendLine("[Skins]");
            List<string> skins = new List<string>();
            try
            {
                if (ModManager.instance != null && ModManager.instance.actorSkins != null)
                {
                    List<ActorSkin> list = ModManager.instance.actorSkins;
                    for (int i = 0; i < list.Count; i++)
                    {
                        ActorSkin s = list[i];
                        if (s == null) continue;
                        string n = s.name;
                        if (string.IsNullOrEmpty(n)) continue;
                        n = n.Trim();
                        if (n.Length > 0) skins.Add(n);
                    }
                }
            }
            catch { }
            skins = SortDedup(skins);
            for (int i = 0; i < skins.Count; i++) sb.AppendLine(skins[i]);
            return sb.ToString();
        }

        void AppendWeaponSection(StringBuilder sb, string section, List<WeaponManager.WeaponEntry> all, WeaponManager.WeaponSlot slot)
        {
            sb.AppendLine();
            sb.AppendLine("[" + section + "]");
            List<string> names = new List<string>();
            if (all != null)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    WeaponManager.WeaponEntry w = all[i];
                    if (w == null) continue;
                    if (w.slot != slot) continue;
                    if (!w.usableByAi || w.hidden || w.prefab == null) continue;
                    string n = w.name;
                    if (string.IsNullOrEmpty(n)) continue;
                    n = n.Trim();
                    if (n.Length > 0) names.Add(n);
                }
            }
            names = SortDedup(names);
            for (int i = 0; i < names.Count; i++) sb.AppendLine(names[i]);
        }

        void StartTracking()
        {
            tracking = true;
            activeAm = ActorManager.instance;
            matchPlayerTeam = 2;
            try { matchPlayerTeam = GameManager.PlayerTeam(); } catch { }
            liveSince = -1f;
            nextSquadActionTime = 0f;
            nextRuntimeApplyTime = 0f;
            regenTimer = 0f;
            nextRegenErrorLog = 0f;
            bots.Clear();
            botsByAi.Clear();
            retiredActors.Clear();
            forceWeaponExport = true;
            LogInfo("match started: playerTeam=" + matchPlayerTeam + ", side=" + cfg.Side + ", botCount=" + cfg.BotCount);
        }

        void StopTracking(string reason)
        {
            tracking = false;
            activeAm = null;
            liveSince = -1f;
            nextSquadActionTime = 0f;
            regenTimer = 0f;
            bots.Clear();
            botsByAi.Clear();
            retiredActors.Clear();
            LogInfo("match ended (" + reason + "); tracking cleared");
        }

        void TickMatch()
        {
            bool present = GameManager.instance != null
                && GameManager.instance.ingame
                && GameModeBase.activeGameMode != null
                && ActorManager.instance != null
                && ActorManager.instance.isInitialized;
            if (!present)
            {
                if (tracking) StopTracking("not present");
                return;
            }
            if (!tracking || activeAm != ActorManager.instance)
            {
                if (tracking) StopTracking("ActorManager changed");
                StartTracking();
            }

            float now = Time.time;
            if (!runtimeEnabled)
            {
                liveSince = -1f;
                regenTimer = 0f;
                RestorePlayerMoveSpeed();
                RestorePlayerHealth();
                if (bots.Count > 0) DespawnAllBots();
                return;
            }
            if (GameManager.gameOver) return;
            bool spectating = false;
            try { spectating = GameManager.IsSpectating(); } catch { }
            bool playerRelative = cfg.Side == BotSide.Enemy || cfg.Side == BotSide.Ally;
            if (playerRelative && (matchPlayerTeam != 0 && matchPlayerTeam != 1)) return;
            if (Time.timeScale < 0.01f) return;
            if (GameManager.gameplayIsFrozen) return;
            try
            {
                if (IngameMenuUi.instance != null && IngameMenuUi.IsOpen()) return;
            }
            catch { }
            if (ActorManager.instance.player == null || LocalPlayer.actor == null)
            {
                if (!spectating) return;
            }

            if (liveSince < 0f)
            {
                liveSince = now;
                nextSquadActionTime = now + 0.75f;
                nextRuntimeApplyTime = now + 0.5f;
                regenTimer = 0f;
                LogInfo("gameplay live; bots will start spawning after 0.75s");
            }

            List<int> activeTeams = GetActiveTeams();
            TrimBots(activeTeams);
            UpdateRespawnSchedules(now);
            ApplyPlayerHealth();
            TickRegen(Time.deltaTime);
            ApplyPlayerMoveSpeed();

            if (now >= nextRuntimeApplyTime)
            {
                nextRuntimeApplyTime = now + 0.5f;
                List<BotState> snapshot = new List<BotState>(bots.Values);
                for (int i = 0; i < snapshot.Count; i++)
                {
                    BotState st = snapshot[i];
                    if (st.actor == null || st.actor.dead) continue;
                    ApplyRuntimeConfig(st);
                    ApplySkinIfNeeded(st, false);
                }
            }

            if (now < nextSquadActionTime) return;
            bool acted = TrySpawnPhase(now, activeTeams);
            nextSquadActionTime = now + (acted ? 0.38f : 0.25f);
        }

        void EnforceEngagementRange()
        {
            if (!tracking || !runtimeEnabled || bots.Count == 0) return;
            float limit = cfg.EngageRange * 1.1f + 1.5f;
            List<BotState> snapshot = new List<BotState>(bots.Values);
            for (int i = 0; i < snapshot.Count; i++)
            {
                BotState st = snapshot[i];
                if (st.actor == null || st.actor.dead || st.ai == null) continue;
                Actor t = st.ai.target;
                if (t == null) continue;
                float dist;
                try { dist = Vector3.Distance(st.actor.Position(), t.Position()); }
                catch { continue; }
                if (dist <= limit) continue;
                try
                {
                    if (dropTargetMethod != null) dropTargetMethod.Invoke(st.ai, null);
                }
                catch (Exception e)
                {
                    if (!dropTargetWarned)
                    {
                        dropTargetWarned = true;
                        LogWarning("DropTarget invoke failed: " + e.Message);
                    }
                }
            }
        }

        List<int> GetActiveTeams()
        {
            List<int> teams = new List<int>();
            if (cfg.Side == BotSide.RedOnly)
            {
                teams.Add(1);
                return teams;
            }
            if (cfg.Side == BotSide.BlueOnly)
            {
                teams.Add(0);
                return teams;
            }
            if (matchPlayerTeam != 0 && matchPlayerTeam != 1)
            {
                if (cfg.Side == BotSide.Both)
                {
                    teams.Add(0);
                    teams.Add(1);
                }
                return teams;
            }
            int enemy = 1 - matchPlayerTeam;
            if (cfg.Side == BotSide.Enemy)
            {
                teams.Add(enemy);
            }
            else if (cfg.Side == BotSide.Ally)
            {
                teams.Add(matchPlayerTeam);
            }
            else
            {
                teams.Add(matchPlayerTeam);
                teams.Add(enemy);
            }
            return teams;
        }

        List<BotState> BotsOnTeam(int team)
        {
            List<BotState> list = new List<BotState>();
            foreach (BotState st in bots.Values)
            {
                if (st.team == team) list.Add(st);
            }
            return list;
        }

        void TrimBots(List<int> activeTeams)
        {
            for (int team = 0; team < 2; team++)
            {
                int desired = 0;
                for (int i = 0; i < activeTeams.Count; i++)
                {
                    if (activeTeams[i] == team) desired = cfg.BotCount;
                }
                List<BotState> list = BotsOnTeam(team);
                int excess = list.Count - desired;
                if (excess <= 0) continue;
                list.Sort(delegate(BotState a, BotState b)
                {
                    bool ad = a.actor == null || a.actor.dead;
                    bool bd = b.actor == null || b.actor.dead;
                    if (ad != bd) return ad ? -1 : 1;
                    return a.seed.CompareTo(b.seed);
                });
                LogInfo("trimming " + excess + " bot(s) on team " + team + " (desired " + desired + ")");
                for (int i = 0; i < excess && i < list.Count; i++) RetireBot(list[i]);
            }
        }

        void UpdateRespawnSchedules(float now)
        {
            List<BotState> snapshot = new List<BotState>(bots.Values);
            for (int i = 0; i < snapshot.Count; i++)
            {
                BotState st = snapshot[i];
                if (st.actor == null) continue;
                if (st.actor.dead)
                {
                    ClearEngagement(st);
                    if (cfg.Respawn)
                    {
                        if (!st.respawnScheduled)
                        {
                            st.respawnScheduled = true;
                            st.respawnAt = now + cfg.RespawnDelay;
                        }
                    }
                    else
                    {
                        st.respawnScheduled = false;
                        st.respawnAt = 0f;
                    }
                }
                else if (st.respawnScheduled)
                {
                    st.respawnScheduled = false;
                    st.respawnAt = 0f;
                }
            }
        }

        void TickRegen(float deltaTime)
        {
            if (cfg == null ||
                (cfg.HealthRegenPerSecond <= 0f && cfg.AmmoRegenPerSecond <= 0 &&
                 cfg.PlayerHealthRegenPerSecond <= 0f && cfg.PlayerAmmoRegenPerSecond <= 0))
            {
                regenTimer = 0f;
                return;
            }
            if (deltaTime <= 0f) return;
            regenTimer += deltaTime;
            int pulses = 0;
            while (regenTimer >= 1f && pulses < 60)
            {
                regenTimer -= 1f;
                pulses++;
            }
            if (regenTimer > 1f) regenTimer = 0f;
            for (int i = 0; i < pulses; i++) ApplyRegenPulse();
        }

        void ApplyRegenPulse()
        {
            if (cfg == null) return;
            bool healBots = cfg.HealthRegenPerSecond > 0f;
            bool replenishBotAmmo = cfg.AmmoRegenPerSecond > 0;
            if (healBots || replenishBotAmmo)
            {
                List<BotState> snapshot = new List<BotState>(bots.Values);
                for (int i = 0; i < snapshot.Count; i++)
                {
                    BotState st = snapshot[i];
                    if (st.actor == null || st.actor.dead) continue;
                    try
                    {
                        if (healBots) ApplyHealthRegen(st.actor, cfg.HealthRegenPerSecond);
                        if (replenishBotAmmo) RegenActorAmmo(st.actor, cfg.AmmoRegenPerSecond);
                    }
                    catch (Exception e)
                    {
                        if (Time.unscaledTime >= nextRegenErrorLog)
                        {
                            nextRegenErrorLog = Time.unscaledTime + 5f;
                            LogWarning("regen error: " + e.Message);
                        }
                    }
                }
            }
            if (cfg.PlayerHealthRegenPerSecond > 0f || cfg.PlayerAmmoRegenPerSecond > 0)
            {
                ApplyPlayerRegenPulse();
            }
        }

        void ApplyHealthRegen(Actor actor, float amount)
        {
            if (actor == null || actor.dead || amount <= 0f) return;
            float max = actor.maxHealth;
            if (max > 0f && actor.health < max)
            {
                float next = actor.health + amount;
                if (next < actor.health || next > max) next = max;
                actor.health = next;
            }
        }

        Actor GetPlayerActor()
        {
            Actor player = null;
            try
            {
                if (ActorManager.instance != null) player = ActorManager.instance.player;
            }
            catch { }
            try
            {
                if (player == null) player = LocalPlayer.actor;
            }
            catch { }
            return player;
        }

        void ApplyPlayerRegenPulse()
        {
            Actor player = GetPlayerActor();
            if (player == null || player.dead) return;
            try
            {
                if (cfg.PlayerHealthRegenPerSecond > 0f)
                {
                    ApplyHealthRegen(player, cfg.PlayerHealthRegenPerSecond);
                }
                if (cfg.PlayerAmmoRegenPerSecond > 0)
                {
                    RegenActorAmmo(player, cfg.PlayerAmmoRegenPerSecond);
                }
            }
            catch (Exception e)
            {
                if (Time.unscaledTime >= nextRegenErrorLog)
                {
                    nextRegenErrorLog = Time.unscaledTime + 5f;
                    LogWarning("player regen error: " + e.Message);
                }
            }
        }

        float GetPlayerHealthTarget(float nativeMax)
        {
            double configured;
            if (!double.TryParse(cfg.PlayerHealth, NumberStyles.Float, CultureInfo.InvariantCulture, out configured) ||
                double.IsNaN(configured) || double.IsInfinity(configured))
            {
                configured = 100.0;
            }
            if (configured < 1.0) configured = 1.0;
            double factor = configured / 100.0;
            double target = (double)nativeMax * factor;
            if (double.IsNaN(target) || target <= 1.0) return 1f;
            if (target >= (double)float.MaxValue) return float.MaxValue;
            return (float)target;
        }

        void ApplyPlayerHealth()
        {
            if (cfg == null) return;
            Actor player = GetPlayerActor();
            if (player == null || player.dead) return;
            try
            {
                if (playerHealthTracked && !ReferenceEquals(player, playerHealthActor))
                {
                    playerHealthTracked = false;
                    playerHealthActor = null;
                }
                if (!playerHealthTracked)
                {
                    playerHealthActor = player;
                    playerHealthBase = player.maxHealth;
                    playerHealthOutput = playerHealthBase;
                    playerHealthTracked = true;
                }
                float current = player.maxHealth;
                if (Mathf.Abs(current - playerHealthOutput) > 0.001f)
                {
                    // Another game system changed the native max health; treat it as the new base.
                    playerHealthBase = current;
                }
                float desired = GetPlayerHealthTarget(playerHealthBase);
                if (Mathf.Abs(current - desired) > 0.001f)
                {
                    float ratio = current > 0.001f ? player.health / current : 1f;
                    if (ratio < 0f) ratio = 0f;
                    player.maxHealth = desired;
                    if (!player.dead)
                    {
                        float nextHealth = ratio * desired;
                        if (float.IsNaN(nextHealth) || nextHealth < 1f) nextHealth = 1f;
                        if (nextHealth > desired) nextHealth = desired;
                        player.health = nextHealth;
                    }
                }
                playerHealthOutput = desired;
            }
            catch (Exception e)
            {
                if (Time.unscaledTime >= nextRegenErrorLog)
                {
                    nextRegenErrorLog = Time.unscaledTime + 5f;
                    LogWarning("player health error: " + e.Message);
                }
            }
        }

        void RestorePlayerHealth()
        {
            if (!playerHealthTracked) return;
            Actor player = playerHealthActor;
            playerHealthActor = null;
            playerHealthTracked = false;
            if (player == null) return;
            try
            {
                float current = player.maxHealth;
                if (Mathf.Abs(current - playerHealthOutput) <= 0.001f)
                {
                    float nativeMax = playerHealthBase > 0.001f ? playerHealthBase : 100f;
                    float ratio = current > 0.001f ? player.health / current : 1f;
                    player.maxHealth = nativeMax;
                    if (!player.dead)
                    {
                        float nextHealth = ratio * nativeMax;
                        if (float.IsNaN(nextHealth) || nextHealth < 1f) nextHealth = 1f;
                        if (nextHealth > nativeMax) nextHealth = nativeMax;
                        player.health = nextHealth;
                    }
                }
            }
            catch { }
        }

        void ApplyPlayerMoveSpeed()
        {
            if (cfg == null) return;
            Actor player = GetPlayerActor();
            if (player == null || player.dead) return;
            try
            {
                if (playerSpeedTracked && !ReferenceEquals(player, playerSpeedActor))
                {
                    playerSpeedTracked = false;
                    playerSpeedActor = null;
                }
                if (!playerSpeedTracked)
                {
                    playerSpeedActor = player;
                    playerSpeedBase = player.speedMultiplier;
                    playerSpeedOutput = playerSpeedBase;
                    playerSpeedTracked = true;
                }
                float current = player.speedMultiplier;
                if (Mathf.Abs(current - playerSpeedOutput) > 0.0001f)
                {
                    // The game (for example Katana rage) wrote a new native speed multiplier.
                    playerSpeedBase = current;
                }
                float desired = playerSpeedBase * cfg.PlayerMoveSpeed;
                if (Mathf.Abs(current - desired) > 0.0001f) player.speedMultiplier = desired;
                playerSpeedOutput = desired;
            }
            catch (Exception e)
            {
                if (Time.unscaledTime >= nextRegenErrorLog)
                {
                    nextRegenErrorLog = Time.unscaledTime + 5f;
                    LogWarning("player speed error: " + e.Message);
                }
            }
        }

        void RestorePlayerMoveSpeed()
        {
            if (!playerSpeedTracked) return;
            Actor player = playerSpeedActor;
            playerSpeedActor = null;
            playerSpeedTracked = false;
            if (player == null) return;
            try
            {
                float current = player.speedMultiplier;
                if (Mathf.Abs(current - playerSpeedOutput) <= 0.0001f)
                {
                    player.speedMultiplier = playerSpeedBase;
                }
            }
            catch { }
        }

        void RegenActorAmmo(Actor actor, int amount)
        {
            if (actor == null || amount <= 0) return;
            Weapon[] weapons = actor.weapons;
            if (weapons == null) return;
            HashSet<Weapon> visited = new HashSet<Weapon>();
            for (int i = 0; i < weapons.Length; i++) AddReserveAmmo(weapons[i], amount, visited);
        }

        void AddReserveAmmo(Weapon weapon, int amount, HashSet<Weapon> visited)
        {
            if (weapon == null || visited.Contains(weapon)) return;
            visited.Add(weapon);
            try
            {
                if (weapon.configuration != null)
                {
                    int max = weapon.configuration.spareAmmo;
                    int current = weapon.spareAmmo;
                    if (max > 0 && current < max)
                    {
                        int next = current + amount;
                        if (next < current || next > max) next = max;
                        weapon.spareAmmo = next;
                        weapon.OnAmmoChanged();
                    }
                }
            }
            catch (Exception e)
            {
                if (Time.unscaledTime >= nextRegenErrorLog)
                {
                    nextRegenErrorLog = Time.unscaledTime + 5f;
                    LogWarning("ammo regen error: " + e.Message);
                }
            }
            try
            {
                List<Weapon> alternatives = weapon.alternativeWeapons;
                if (alternatives != null)
                {
                    for (int i = 0; i < alternatives.Count; i++)
                    {
                        AddReserveAmmo(alternatives[i], amount, visited);
                    }
                }
            }
            catch (Exception e)
            {
                if (Time.unscaledTime >= nextRegenErrorLog)
                {
                    nextRegenErrorLog = Time.unscaledTime + 5f;
                    LogWarning("ammo regen (subweapon) error: " + e.Message);
                }
            }
        }

        void RetireBot(BotState st)
        {
            if (st == null) return;
            Actor actor = st.actor;
            AiActorController ai = st.ai;
            if (!ReferenceEquals(actor, null)) bots.Remove(actor);
            if (!ReferenceEquals(ai, null)) botsByAi.Remove(ai);
            if (!ReferenceEquals(actor, null)) retiredActors.Add(actor);
            if (!ReferenceEquals(actor, null) && actor != null && !actor.dead)
            {
                try { actor.KillSilently(); }
                catch (Exception e) { LogWarning("retire KillSilently failed: " + e.Message); }
            }
        }

        void DespawnAllBots()
        {
            List<BotState> list = new List<BotState>(bots.Values);
            bots.Clear();
            botsByAi.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                BotState st = list[i];
                Actor actor = st.actor;
                if (ReferenceEquals(actor, null)) continue;
                retiredActors.Add(actor);
                if (actor != null && !actor.dead)
                {
                    try { actor.KillSilently(); }
                    catch (Exception e) { LogWarning("despawn KillSilently failed: " + e.Message); }
                }
            }
            LogInfo("despawned " + list.Count + " bot(s)");
        }

        bool TrySpawnPhase(float now, List<int> activeTeams)
        {
            for (int i = 0; i < activeTeams.Count; i++)
            {
                if (TryRespawnSquad(activeTeams[i], now)) return true;
            }
            for (int i = 0; i < activeTeams.Count; i++)
            {
                if (TrySpawnNewSquad(activeTeams[i], now)) return true;
            }
            return false;
        }

        bool TryRespawnSquad(int team, float now)
        {
            List<BotState> ready = new List<BotState>();
            foreach (BotState st in bots.Values)
            {
                if (st.team != team) continue;
                if (st.actor == null || !st.actor.dead) continue;
                if (!st.respawnScheduled || st.respawnAt > now) continue;
                ready.Add(st);
                if (ready.Count >= cfg.SquadSize) break;
            }
            if (ready.Count == 0) return false;
            ready.Sort(delegate(BotState a, BotState b)
            {
                int c = a.respawnAt.CompareTo(b.respawnAt);
                if (c != 0) return c;
                return a.seed.CompareTo(b.seed);
            });
            SpawnPoint sp;
            Order order;
            if (!ResolveSpawnAndOrder(team, now, out sp, out order)) return false;
            return SpawnSquad(team, ready, sp, order, now, true);
        }

        bool TrySpawnNewSquad(int team, float now)
        {
            int count = BotsOnTeam(team).Count;
            int desired = cfg.BotCount;
            if (count >= desired) return false;
            int toSpawn = Mathf.Min(cfg.SquadSize, desired - count);
            if (toSpawn <= 0) return false;
            SpawnPoint sp;
            Order order;
            if (!ResolveSpawnAndOrder(team, now, out sp, out order)) return false;
            List<BotState> created = new List<BotState>();
            for (int i = 0; i < toSpawn; i++)
            {
                BotState st = CreateNewBot(team);
                if (st != null) created.Add(st);
            }
            if (created.Count == 0) return false;
            return SpawnSquad(team, created, sp, order, now, false);
        }

        bool ResolveSpawnAndOrder(int team, float now, out SpawnPoint sp, out Order order)
        {
            sp = null;
            order = null;
            try
            {
                if (!ActorManager.TeamHasAnySpawnPoint(team)) return false;
            }
            catch { return false; }
            try
            {
                if (OrderManager.instance != null)
                {
                    Order top = OrderManager.GetHighestPriorityOrder(team);
                    if (top != null && top.source != null)
                    {
                        sp = top.source;
                        order = top;
                        return true;
                    }
                }
            }
            catch { }
            if (liveSince >= 0f && now - liveSince < 1.5f) return false;
            try
            {
                Actor player = ActorManager.instance.player;
                if (player != null) sp = ActorManager.ClosestSpawnPointOwnedBy(player.Position(), team);
            }
            catch { sp = null; }
            if (sp == null)
            {
                try { sp = ActorManager.RandomSpawnPointForTeam(team); }
                catch { sp = null; }
            }
            if (sp == null) return false;
            SpawnPoint enemySp = null;
            try { enemySp = ActorManager.RandomEnemySpawnPoint(team); }
            catch { enemySp = null; }
            if (enemySp == null) enemySp = sp;
            try
            {
                order = new Order(Order.OrderType.Attack, sp, enemySp, true);
            }
            catch (Exception e)
            {
                LogWarning("synthetic order creation failed: " + e.Message);
                return false;
            }
            return order != null;
        }

        BotState CreateNewBot(int team)
        {
            Actor actor = null;
            try { actor = ActorManager.instance.CreateAIActor(team); }
            catch (Exception e) { LogWarning("CreateAIActor failed: " + e.Message); return null; }
            if (actor == null)
            {
                LogWarning("CreateAIActor returned null");
                return null;
            }
            AiActorController ai = actor.controller as AiActorController;
            if (ai == null)
            {
                LogWarning("CreateAIActor actor has no AiActorController; discarding");
                retiredActors.Add(actor);
                try { if (!actor.dead) actor.KillSilently(); } catch { }
                return null;
            }
            BotState st = new BotState();
            st.actor = actor;
            st.ai = ai;
            st.team = team;
            st.seed = nextSeed++;
            st.appliedSkin = null;
            st.baseName = actor.name ?? "";
            st.appliedName = null;
            bots[actor] = st;
            botsByAi[ai] = st;
            if (namePool.Count > 0)
            {
                string n = namePool[nameCursor % namePool.Count];
                nameCursor = (nameCursor + 1) % namePool.Count;
                st.baseName = n;
            }
            ApplyBotName(st);
            try { actor.maxHealth = Mathf.Clamp(cfg.Health, 10f, 2000f); }
            catch { }
            return st;
        }

        bool SpawnSquad(int team, List<BotState> batch, SpawnPoint sp, Order order, float now, bool respawning)
        {
            if (batch == null || batch.Count == 0) return false;
            Vector3 pos;
            try { pos = sp.GetSpawnPosition(); }
            catch (Exception e) { LogWarning("GetSpawnPosition failed: " + e.Message); return false; }
            List<ActorController> members = new List<ActorController>();
            for (int i = 0; i < batch.Count; i++)
            {
                BotState st = batch[i];
                bool ok = respawning ? RespawnBot(st, pos, now) : SpawnNewBot(st, pos, now);
                if (!ok) continue;
                if (st.actor != null && st.actor.controller != null) members.Add(st.actor.controller);
            }
            if (members.Count == 0) return false;
            try
            {
                Squad squad = new Squad(members, sp, order, null, 0.3f);
                squad.SetRandomFormation();
                GameModeBase mode = GameModeBase.activeGameMode;
                if (mode != null) mode.OnSquadSpawned(squad);
            }
            catch (Exception e)
            {
                LogWarning("squad setup error: " + e.Message);
            }
            LogInfo((respawning ? "respawned" : "spawned") + " squad: team=" + team + " size=" + members.Count
                + " spawn=" + SafeSpawnName(sp) + " order=" + (order != null ? order.type.ToString() : "none"));
            return true;
        }

        string SafeSpawnName(SpawnPoint sp)
        {
            try
            {
                if (sp == null) return "?";
                if (!string.IsNullOrEmpty(sp.shortName)) return sp.shortName;
                return sp.name;
            }
            catch { return "?"; }
        }

        bool SpawnNewBot(BotState st, Vector3 pos, float now)
        {
            if (st == null || st.actor == null || st.ai == null) return false;
            ClearEngagement(st);
            st.respawnScheduled = false;
            st.respawnAt = 0f;
            st.appliedSkin = null;
            st.appliedName = null;
            bool spawned = false;
            try
            {
                st.actor.maxHealth = cfg.Health;
                WeaponManager.LoadoutSet forced = BuildLoadout(st.ai, st.team);
                st.actor.SpawnAt(pos, Quaternion.identity, forced);
                spawned = !st.actor.dead;
            }
            catch (Exception e)
            {
                LogWarning("new bot SpawnAt failed: " + e.Message);
                spawned = false;
            }
            if (!spawned)
            {
                RetireBot(st);
                return false;
            }
            try { ApplyRuntimeConfig(st); }
            catch (Exception e) { LogWarning("ApplyRuntimeConfig (new) failed: " + e.Message); }
            try { ApplySkinIfNeeded(st, true); }
            catch (Exception e) { LogWarning("ApplySkin (new) failed: " + e.Message); }
            return true;
        }

        bool RespawnBot(BotState st, Vector3 pos, float now)
        {
            if (st == null || st.actor == null || st.ai == null) return false;
            ClearEngagement(st);
            st.appliedSkin = null;
            st.appliedName = null;
            bool spawned = false;
            try
            {
                st.actor.maxHealth = cfg.Health;
                WeaponManager.LoadoutSet forced = BuildLoadout(st.ai, st.team);
                st.actor.SpawnAt(pos, Quaternion.identity, forced);
                spawned = !st.actor.dead;
            }
            catch (Exception e)
            {
                LogWarning("respawn SpawnAt failed: " + e.Message);
                spawned = false;
            }
            if (!spawned)
            {
                st.respawnScheduled = true;
                st.respawnAt = now + 1.5f;
                return false;
            }
            st.respawnScheduled = false;
            st.respawnAt = 0f;
            try { ApplyRuntimeConfig(st); }
            catch (Exception e) { LogWarning("ApplyRuntimeConfig (respawn) failed: " + e.Message); }
            try { ApplySkinIfNeeded(st, true); }
            catch (Exception e) { LogWarning("ApplySkin (respawn) failed: " + e.Message); }
            return true;
        }

        WeaponManager.LoadoutSet BuildLoadout(AiActorController ai, int team)
        {
            bool anyOverride = !string.IsNullOrEmpty(cfg.WeaponPrimary)
                || !string.IsNullOrEmpty(cfg.WeaponSecondary)
                || !string.IsNullOrEmpty(cfg.WeaponGear1)
                || !string.IsNullOrEmpty(cfg.WeaponGear2)
                || !string.IsNullOrEmpty(cfg.WeaponGear3);
            if (!anyOverride) return null;
            WeaponManager.LoadoutSet set = null;
            try
            {
                if (ai.loadoutStrategy == null)
                {
                    ai.loadoutStrategy = new AiActorController.LoadoutPickStrategy(
                        WeaponManager.WeaponEntry.LoadoutType.Normal,
                        WeaponManager.WeaponEntry.Distance.Any);
                }
                set = ai.GetLoadout();
            }
            catch (Exception e)
            {
                LogWarning("GetLoadout failed: " + e.Message);
            }
            if (set == null) set = new WeaponManager.LoadoutSet();
            set.primary = ResolveWeaponSlot(set.primary, cfg.WeaponPrimary, "Primary");
            set.secondary = ResolveWeaponSlot(set.secondary, cfg.WeaponSecondary, "Secondary");
            set.gear1 = ResolveWeaponSlot(set.gear1, cfg.WeaponGear1, "Gear1");
            set.gear2 = ResolveWeaponSlot(set.gear2, cfg.WeaponGear2, "Gear2");
            set.gear3 = ResolveWeaponSlot(set.gear3, cfg.WeaponGear3, "Gear3");
            return set;
        }

        WeaponManager.WeaponEntry ResolveWeaponSlot(WeaponManager.WeaponEntry baseEntry, string value, string slotLabel)
        {
            if (string.IsNullOrEmpty(value)) return baseEntry;
            if (value.Equals("none", StringComparison.OrdinalIgnoreCase)) return null;
            WeaponManager.WeaponEntry found = FindWeapon(value);
            if (found != null) return found;
            if (warnedWeapons.Add(value))
            {
                LogWarning("weapon not found for " + slotLabel + ": " + value + " (keeping vanilla choice)");
            }
            return baseEntry;
        }

        WeaponManager.WeaponEntry FindWeapon(string name)
        {
            WeaponManager.WeaponEntry fallback = null;
            try
            {
                if (WeaponManager.instance == null || WeaponManager.instance.allWeapons == null) return null;
                List<WeaponManager.WeaponEntry> all = WeaponManager.instance.allWeapons;
                for (int i = 0; i < all.Count; i++)
                {
                    WeaponManager.WeaponEntry w = all[i];
                    if (w == null || w.prefab == null || string.IsNullOrEmpty(w.name)) continue;
                    if (!string.Equals(w.name.Trim(), name, StringComparison.OrdinalIgnoreCase)) continue;
                    if (w.usableByAi && !w.hidden) return w;
                    if (fallback == null) fallback = w;
                }
            }
            catch { }
            return fallback;
        }

        void ApplyRuntimeConfig(BotState st)
        {
            if (st == null || st.actor == null || st.ai == null) return;
            AiActorController.Modifier m = AiActorController.Modifier.Default;
            m.meleeChargeRange = 30f;
            m.canSprint = cfg.CanSprint;
            m.ignoreFovCheck = cfg.IgnoreFOV;
            m.dieOnMovementFail = false;
            m.alwaysChargeTarget = cfg.AlwaysCharge;
            m.showKillMessage = cfg.ShowKillMessage;
            m.canJoinPlayerSquad = false;
            m.maxDetectionDistance = cfg.EngageRange;
            m.vehicleTopSpeedMultiplier = 1f;
            st.ai.modifier = m;
            st.ai.skill = (AiActorController.SkillLevel)(int)cfg.Skill;
            st.actor.speedMultiplier = cfg.MoveSpeed;
            float newMax = cfg.Health;
            if (Mathf.Abs(st.actor.maxHealth - newMax) > 0.01f)
            {
                float oldMax = st.actor.maxHealth;
                float ratio = oldMax > 0.01f ? st.actor.health / oldMax : 1f;
                st.actor.maxHealth = newMax;
                if (!st.actor.dead)
                {
                    st.actor.health = Mathf.Clamp(ratio * newMax, 1f, newMax);
                }
            }
            ApplyBotName(st);
        }

        void ApplyBotName(BotState st)
        {
            if (st == null || st.actor == null) return;
            string desired = (cfg.NamePrefix ?? "") + (st.baseName ?? "");
            if (st.appliedName == desired) return;
            try
            {
                st.actor.name = desired;
                st.appliedName = desired;
            }
            catch (Exception e)
            {
                LogWarning("set actor name failed: " + e.Message);
            }
        }

        void ApplySkinIfNeeded(BotState st, bool force)
        {
            if (st == null || st.actor == null) return;
            string desired = cfg.SkinName ?? "";
            if (!force && st.appliedSkin != null && st.appliedSkin == desired) return;
            if (desired.Length == 0)
            {
                try { st.actor.ResetModelSkin(); }
                catch (Exception e) { LogWarning("ResetModelSkin failed: " + e.Message); }
                st.appliedSkin = "";
                return;
            }
            ActorSkin skin = null;
            try { skin = ActorSkin.FromName(desired); }
            catch { skin = null; }
            if (skin != null)
            {
                try
                {
                    st.actor.SetModelSkin(skin);
                    st.appliedSkin = desired;
                    return;
                }
                catch (Exception e)
                {
                    LogWarning("SetModelSkin failed: " + e.Message);
                }
            }
            else if (warnedSkins.Add(desired))
            {
                LogWarning("skin not found: " + desired + " (using default skin)");
            }
            try { st.actor.ResetModelSkin(); } catch { }
            st.appliedSkin = desired;
        }

        void ClearEngagement(BotState st)
        {
            if (st == null) return;
            st.engageTarget = null;
            st.aimAtHead = false;
            st.acquireTime = 0f;
            st.reactionTime = 0f;
        }

        public void SyncEngagementFromAi(AiActorController ai)
        {
            if (ai == null) return;
            BotState st;
            if (!botsByAi.TryGetValue(ai, out st)) return;
            Actor tgt = ai.target;
            if (tgt == null)
            {
                ClearEngagement(st);
                return;
            }
            if (tgt == st.engageTarget) return;
            st.engageTarget = tgt;
            st.acquireTime = Time.time;
            st.reactionTime = UnityEngine.Random.Range(cfg.ReactionMin, cfg.ReactionMax);
            st.aimAtHead = false;
            if (cfg.HeadshotRate > 0f && !tgt.dead && !tgt.IsSeated() && UnityEngine.Random.value < cfg.HeadshotRate)
            {
                Vector3 hp;
                if (TryGetHeadPosition(tgt, out hp)) st.aimAtHead = true;
            }
        }

        public void OnAiDropTarget(AiActorController ai)
        {
            if (ai == null) return;
            BotState st;
            if (botsByAi.TryGetValue(ai, out st)) ClearEngagement(st);
        }

        public void ApplyReactionDelay(AiActorController ai, ref bool result)
        {
            if (!result || ai == null) return;
            BotState st;
            if (!botsByAi.TryGetValue(ai, out st)) return;
            if (st.engageTarget == null || ai.target != st.engageTarget) return;
            if (Time.time - st.acquireTime < st.reactionTime) result = false;
        }

        public void ApplyAimModification(AiActorController ai, ref Vector3 result)
        {
            if (ai == null) return;
            BotState st;
            if (!botsByAi.TryGetValue(ai, out st)) return;
            if (st.actor == null || st.actor.dead) return;
            Actor tgt = ai.target;
            if (tgt == null || tgt != st.engageTarget) return;
            Vector3 targetPoint = result;
            if (st.aimAtHead)
            {
                Vector3 hp;
                if (TryGetHeadPosition(tgt, out hp)) targetPoint = hp;
            }
            float acc = cfg.Accuracy;
            if (acc >= 0.9995f)
            {
                result = targetPoint;
                return;
            }
            Vector3 origin = st.actor.Position() + Vector3.up * 1.5f;
            Vector3 toTarget = targetPoint - origin;
            float dist = toTarget.magnitude;
            if (dist < 0.05f)
            {
                result = targetPoint;
                return;
            }
            Vector3 dir = toTarget / dist;
            float t = Time.time * 1.35f + st.seed * 0.731f;
            float a = Mathf.Sin(t * 1.13f + 0.7f) * 0.55f
                + Mathf.Sin(t * 2.71f + 1.9f) * 0.30f
                + Mathf.Sin(t * 5.37f + st.seed * 0.37f) * 0.15f;
            float b = Mathf.Sin(t * 1.61f + 2.3f) * 0.55f
                + Mathf.Sin(t * 3.17f + 0.4f) * 0.30f
                + Mathf.Sin(t * 6.11f + 1.1f) * 0.15f;
            float maxAngle = (1f - acc) * 4.0f;
            float rad = Mathf.Clamp01(Mathf.Sqrt(a * a + b * b) * 0.9f);
            float mag = (0.35f + 0.65f * rad) * maxAngle;
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            if (right.sqrMagnitude < 0.0001f) right = Vector3.Cross(Vector3.forward, dir);
            right.Normalize();
            Vector3 up = Vector3.Cross(dir, right).normalized;
            float ax = a * mag * Mathf.Deg2Rad;
            float ay = b * mag * Mathf.Deg2Rad;
            Vector3 newDir = (dir + right * Mathf.Tan(ax) + up * Mathf.Tan(ay)).normalized;
            result = origin + newDir * dist;
        }

        static bool TryGetHeadPosition(Actor target, out Vector3 pos)
        {
            pos = Vector3.zero;
            try
            {
                if (target == null || target.dead || target.ragdoll == null) return false;
                Transform tr = target.ragdoll.HumanBoneTransformActive(HumanBodyBones.Head);
                if (tr == null) return false;
                pos = tr.position;
                return true;
            }
            catch { return false; }
        }

        public bool IsManagedOrRetired(Actor actor)
        {
            if (actor == null) return false;
            return bots.ContainsKey(actor) || retiredActors.Contains(actor);
        }

        public bool ScaleBotDamage(ref DamageInfo info)
        {
            try
            {
                if (info.sourceActor == null) return true;
                if (!bots.ContainsKey(info.sourceActor)) return true;
                float mult = cfg.DamageMult;
                if (mult == 1f) return true;
                if (info.healthDamage > 0f) info.healthDamage *= mult;
                if (info.balanceDamage > 0f) info.balanceDamage *= mult;
            }
            catch { }
            return true;
        }

        public bool ShouldSuppressActorDied(Actor actor)
        {
            if (actor == null) return false;
            if (retiredActors.Contains(actor)) return true;
            if (cfg.NoTicketDrain && bots.ContainsKey(actor)) return true;
            return false;
        }

        void OnGUI()
        {
            try
            {
                if (cfg == null || !cfg.ShowOverlay) return;
                if (Event.current == null || Event.current.type != EventType.Repaint) return;
                if (GameManager.instance == null || !GameManager.instance.ingame) return;
                if (overlayStyle == null)
                {
                    overlayStyle = new GUIStyle(GUI.skin.label);
                    overlayStyle.fontSize = 14;
                    overlayStyle.fontStyle = FontStyle.Bold;
                    overlayStyle.alignment = TextAnchor.MiddleLeft;
                    overlayStyle.wordWrap = false;
                    overlayStyle.normal.textColor = Color.white;
                }
                int total = 0;
                int alive = 0;
                if (tracking)
                {
                    foreach (BotState st in bots.Values)
                    {
                        total++;
                        if (st.actor != null && !st.actor.dead) alive++;
                    }
                }
                string text = "RavenBot v" + Version + " | " + (runtimeEnabled ? "ON" : "OFF")
                    + " | bots: " + total + " (alive " + alive + ") | side: " + cfg.Side
                    + " | " + cfg.ToggleKey + " On/Off " + cfg.ReloadKey + " Reload";
                Vector2 size = overlayStyle.CalcSize(new GUIContent(text));
                Rect bg = new Rect(10f, 10f, size.x + 16f, size.y + 10f);
                Color prev = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(bg, Texture2D.whiteTexture);
                GUI.color = prev;
                GUI.Label(new Rect(bg.x + 8f, bg.y + 5f, size.x, size.y), text, overlayStyle);
            }
            catch { }
        }
    }

    public static class BotPatches
    {
        public static void IsReadyPostfix(Actor __instance, ref bool __result)
        {
            try
            {
                RavenBotPlugin p = RavenBotPlugin.Instance;
                if (p != null && __result && p.IsManagedOrRetired(__instance)) __result = false;
            }
            catch { }
        }

        public static void SetTargetPostfix(AiActorController __instance)
        {
            try
            {
                RavenBotPlugin p = RavenBotPlugin.Instance;
                if (p != null) p.SyncEngagementFromAi(__instance);
            }
            catch { }
        }

        public static void DropTargetPostfix(AiActorController __instance)
        {
            try
            {
                RavenBotPlugin p = RavenBotPlugin.Instance;
                if (p != null) p.OnAiDropTarget(__instance);
            }
            catch { }
        }

        public static void GetTargetPosPostfix(AiActorController __instance, ref Vector3 __result)
        {
            try
            {
                RavenBotPlugin p = RavenBotPlugin.Instance;
                if (p != null) p.ApplyAimModification(__instance, ref __result);
            }
            catch { }
        }

        public static void WantsToFirePostfix(AiActorController __instance, ref bool __result)
        {
            try
            {
                RavenBotPlugin p = RavenBotPlugin.Instance;
                if (p != null) p.ApplyReactionDelay(__instance, ref __result);
            }
            catch { }
        }

        public static bool DamagePrefix(ref DamageInfo info)
        {
            try
            {
                RavenBotPlugin p = RavenBotPlugin.Instance;
                if (p != null) return p.ScaleBotDamage(ref info);
            }
            catch { }
            return true;
        }

        public static bool ActorDiedPrefix(Actor __0)
        {
            try
            {
                RavenBotPlugin p = RavenBotPlugin.Instance;
                if (p != null && p.ShouldSuppressActorDied(__0)) return false;
            }
            catch { }
            return true;
        }
    }
}
