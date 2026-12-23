using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BigInteger = System.Numerics.BigInteger;
using System.Text;

namespace RavenBotConfigurator
{
    public enum BotSide { Enemy, Ally, Both, RedOnly, BlueOnly }
    public enum BotSkill { Beginner, Normal, Veteran, Elite }

    /// <summary>Mirror of the plugin's BotConfig (same file format / keys). Values for accuracy and headshot rate are 0..1 here.</summary>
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
        public BigInteger PlayerHealth = new BigInteger(100);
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
        public string ToggleKey = "F8";
        public string ReloadKey = "F9";

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static readonly BigInteger PlayerHealthMax = BigInteger.Parse(new string('9', 90), Inv);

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
                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                string val = line.Substring(eq + 1).Trim();
                if (key == "nameprefix")
                {
                    // Preserve the literal prefix, including intentional leading/trailing spaces.
                    int rawEq = rawLine.IndexOf('=');
                    if (rawEq >= 0) val = rawLine.Substring(rawEq + 1);
                }
                switch (key)
                {
                    case "enabled": c.Enabled = ParseBool(val, c.Enabled); break;
                    case "side":
                    {
                        string sideVal = val.Trim();
                        if (sideVal.Equals("red", StringComparison.OrdinalIgnoreCase) || sideVal == "\u7EA2\u65B9" || sideVal == "\u4EC5\u7EA2\u65B9") sideVal = "RedOnly";
                        else if (sideVal.Equals("blue", StringComparison.OrdinalIgnoreCase) || sideVal == "\u84DD\u65B9" || sideVal == "\u4EC5\u84DD\u65B9") sideVal = "BlueOnly";
                        c.Side = ParseEnum<BotSide>(sideVal, c.Side);
                        break;
                    }
                    case "botcount": c.BotCount = ParseInt(val, c.BotCount); break;
                    case "squadsize": c.SquadSize = ParseInt(val, c.SquadSize); break;
                    case "respawn": c.Respawn = ParseBool(val, c.Respawn); break;
                    case "respawndelay": c.RespawnDelay = ParseFloat(val, c.RespawnDelay); break;
                    case "skill": c.Skill = ParseEnum<BotSkill>(val, c.Skill); break;
                    case "reactionmin": c.ReactionMin = ParseFloat(val, c.ReactionMin); break;
                    case "reactionmax": c.ReactionMax = ParseFloat(val, c.ReactionMax); break;
                    case "accuracy": c.Accuracy = ParseFloat(val, c.Accuracy); break;
                    case "headshotrate": c.HeadshotRate = ParseFloat(val, c.HeadshotRate); break;
                    case "engagerange": c.EngageRange = ParseFloat(val, c.EngageRange); break;
                    case "movespeed": c.MoveSpeed = ParseFloat(val, c.MoveSpeed); break;
                    case "health": c.Health = ParseFloat(val, c.Health); break;
                    case "damagemult": c.DamageMult = ParseFloat(val, c.DamageMult); break;
                    case "healthregenpersecond": c.HealthRegenPerSecond = ParseFloat(val, c.HealthRegenPerSecond); break;
                    case "ammoregenpersecond": c.AmmoRegenPerSecond = ParseInt(val, c.AmmoRegenPerSecond); break;
                    case "playerhealthregenpersecond": c.PlayerHealthRegenPerSecond = ParseFloat(val, c.PlayerHealthRegenPerSecond); break;
                    case "playerammoregenpersecond": c.PlayerAmmoRegenPerSecond = ParseInt(val, c.PlayerAmmoRegenPerSecond); break;
                    case "playermovespeed": c.PlayerMoveSpeed = ParseFloat(val, c.PlayerMoveSpeed); break;
                    case "playerhealth": c.PlayerHealth = ParseBigInteger(val, c.PlayerHealth); break;
                    case "alwayscharge": c.AlwaysCharge = ParseBool(val, c.AlwaysCharge); break;
                    case "ignorefov": c.IgnoreFOV = ParseBool(val, c.IgnoreFOV); break;
                    case "cansprint": c.CanSprint = ParseBool(val, c.CanSprint); break;
                    case "showkillmessage": c.ShowKillMessage = ParseBool(val, c.ShowKillMessage); break;
                    case "noticketdrain": c.NoTicketDrain = ParseBool(val, c.NoTicketDrain); break;
                    case "weaponprimary": c.WeaponPrimary = val; break;
                    case "weaponsecondary": c.WeaponSecondary = val; break;
                    case "weapongear1": c.WeaponGear1 = val; break;
                    case "weapongear2": c.WeaponGear2 = val; break;
                    case "weapongear3": c.WeaponGear3 = val; break;
                    case "customnames": c.CustomNames = val; break;
                    case "nameprefix": c.NamePrefix = val; break;
                    case "skinname": c.SkinName = val; break;
                    case "showoverlay": c.ShowOverlay = ParseBool(val, c.ShowOverlay); break;
                    case "togglekey": if (val.Length > 0) c.ToggleKey = val; break;
                    case "reloadkey": if (val.Length > 0) c.ReloadKey = val; break;
                }
            }
            c.Sanitize();
            return c;
        }

        static float FixFloat(float v, float fallback)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return fallback;
            return v;
        }

        static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }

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
            BotCount = Math.Max(1, Math.Min(200, BotCount));
            SquadSize = Math.Max(1, Math.Min(6, SquadSize));
            RespawnDelay = Clamp(FixFloat(RespawnDelay, 5f), 0f, 60f);
            ReactionMin = Clamp(FixFloat(ReactionMin, 0.35f), 0f, 5f);
            ReactionMax = Clamp(FixFloat(ReactionMax, 0.75f), 0f, 5f);
            if (ReactionMin > ReactionMax)
            {
                float t = ReactionMin;
                ReactionMin = ReactionMax;
                ReactionMax = t;
            }
            Accuracy = Clamp(FixFloat(Accuracy, 0.65f), 0f, 1f);
            HeadshotRate = Clamp(FixFloat(HeadshotRate, 0.15f), 0f, 1f);
            EngageRange = Clamp(FixFloat(EngageRange, 180f), 10f, 1000f);
            MoveSpeed = Clamp(FixFloat(MoveSpeed, 1f), 0.2f, 3f);
            Health = Clamp(FixFloat(Health, 100f), 10f, 2000f);
            DamageMult = Clamp(FixFloat(DamageMult, 1f), 0.1f, 5f);
            HealthRegenPerSecond = Clamp(FixFloat(HealthRegenPerSecond, 0f), 0f, 2000f);
            AmmoRegenPerSecond = Math.Max(0, Math.Min(9999, AmmoRegenPerSecond));
            PlayerHealthRegenPerSecond = Clamp(FixFloat(PlayerHealthRegenPerSecond, 0f), 0f, 2000f);
            PlayerAmmoRegenPerSecond = Math.Max(0, Math.Min(9999, PlayerAmmoRegenPerSecond));
            PlayerMoveSpeed = Clamp(FixFloat(PlayerMoveSpeed, 1f), 0.2f, 3f);
            if (PlayerHealth < BigInteger.One) PlayerHealth = BigInteger.One;
            if (PlayerHealth > PlayerHealthMax) PlayerHealth = PlayerHealthMax;
            WeaponPrimary = NormalizeWeaponValue(WeaponPrimary);
            WeaponSecondary = NormalizeWeaponValue(WeaponSecondary);
            WeaponGear1 = NormalizeWeaponValue(WeaponGear1);
            WeaponGear2 = NormalizeWeaponValue(WeaponGear2);
            WeaponGear3 = NormalizeWeaponValue(WeaponGear3);
            SkinName = NormalizeSkinName(SkinName);
            if (CustomNames == null) CustomNames = "";
            CustomNames = CustomNames.Replace("\r", " ").Replace("\n", " ").Trim();
            if (NamePrefix == null) NamePrefix = "";
            NamePrefix = NamePrefix.Replace("\r", " ").Replace("\n", " ").Replace("\0", "");
            if (NamePrefix.Length > 64) NamePrefix = NamePrefix.Substring(0, 64);
        }

        public string Serialize()
        {
            Sanitize();
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# RavenBot v2 configuration. The plugin reloads this file automatically when saved.");
            sb.AppendLine("# Weapon slots: empty = random/vanilla AI choice, none = no weapon, otherwise exact weapon name.");
            sb.AppendLine("Enabled=" + (Enabled ? "1" : "0"));
            sb.AppendLine("Side=" + Side);
            sb.AppendLine("BotCount=" + BotCount.ToString(Inv));
            sb.AppendLine("SquadSize=" + SquadSize.ToString(Inv));
            sb.AppendLine("Respawn=" + (Respawn ? "1" : "0"));
            sb.AppendLine("RespawnDelay=" + RespawnDelay.ToString("0.###", Inv));
            sb.AppendLine("Skill=" + Skill);
            sb.AppendLine("ReactionMin=" + ReactionMin.ToString("0.###", Inv));
            sb.AppendLine("ReactionMax=" + ReactionMax.ToString("0.###", Inv));
            sb.AppendLine("Accuracy=" + Accuracy.ToString("0.####", Inv));
            sb.AppendLine("HeadshotRate=" + HeadshotRate.ToString("0.####", Inv));
            sb.AppendLine("EngageRange=" + EngageRange.ToString("0.###", Inv));
            sb.AppendLine("MoveSpeed=" + MoveSpeed.ToString("0.###", Inv));
            sb.AppendLine("Health=" + Health.ToString("0.###", Inv));
            sb.AppendLine("DamageMult=" + DamageMult.ToString("0.###", Inv));
            sb.AppendLine("HealthRegenPerSecond=" + HealthRegenPerSecond.ToString("0.###", Inv));
            sb.AppendLine("AmmoRegenPerSecond=" + AmmoRegenPerSecond.ToString(Inv));
            sb.AppendLine("PlayerHealthRegenPerSecond=" + PlayerHealthRegenPerSecond.ToString("0.###", Inv));
            sb.AppendLine("PlayerAmmoRegenPerSecond=" + PlayerAmmoRegenPerSecond.ToString(Inv));
            sb.AppendLine("PlayerMoveSpeed=" + PlayerMoveSpeed.ToString("0.###", Inv));
            sb.AppendLine("PlayerHealth=" + PlayerHealth.ToString(Inv));
            sb.AppendLine("AlwaysCharge=" + (AlwaysCharge ? "1" : "0"));
            sb.AppendLine("IgnoreFOV=" + (IgnoreFOV ? "1" : "0"));
            sb.AppendLine("CanSprint=" + (CanSprint ? "1" : "0"));
            sb.AppendLine("ShowKillMessage=" + (ShowKillMessage ? "1" : "0"));
            sb.AppendLine("NoTicketDrain=" + (NoTicketDrain ? "1" : "0"));
            sb.AppendLine("WeaponPrimary=" + (WeaponPrimary ?? ""));
            sb.AppendLine("WeaponSecondary=" + (WeaponSecondary ?? ""));
            sb.AppendLine("WeaponGear1=" + (WeaponGear1 ?? ""));
            sb.AppendLine("WeaponGear2=" + (WeaponGear2 ?? ""));
            sb.AppendLine("WeaponGear3=" + (WeaponGear3 ?? ""));
            sb.AppendLine("CustomNames=" + (CustomNames ?? ""));
            sb.AppendLine("NamePrefix=" + (NamePrefix ?? ""));
            sb.AppendLine("SkinName=" + (SkinName ?? ""));
            sb.AppendLine("ShowOverlay=" + (ShowOverlay ? "1" : "0"));
            sb.AppendLine("ToggleKey=" + (ToggleKey ?? "F8"));
            sb.AppendLine("ReloadKey=" + (ReloadKey ?? "F9"));
            return sb.ToString();
        }

        static bool ParseBool(string s, bool fallback)
        {
            if (s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase) || s.Equals("yes", StringComparison.OrdinalIgnoreCase) || s.Equals("on", StringComparison.OrdinalIgnoreCase)) return true;
            if (s == "0" || s.Equals("false", StringComparison.OrdinalIgnoreCase) || s.Equals("no", StringComparison.OrdinalIgnoreCase) || s.Equals("off", StringComparison.OrdinalIgnoreCase)) return false;
            return fallback;
        }
        static float ParseFloat(string s, float fallback) { float v; return float.TryParse(s, NumberStyles.Float, Inv, out v) ? v : fallback; }
        static int ParseInt(string s, int fallback) { int v; return int.TryParse(s, NumberStyles.Integer, Inv, out v) ? v : fallback; }
        static BigInteger ParseBigInteger(string s, BigInteger fallback)
        {
            BigInteger v;
            return BigInteger.TryParse(s.Trim(), NumberStyles.Integer, Inv, out v) ? v : fallback;
        }

        public static bool TryParsePlayerHealth(string s, out BigInteger value)
        {
            value = BigInteger.Zero;
            if (string.IsNullOrEmpty(s)) return false;
            if (!BigInteger.TryParse(s.Trim(), NumberStyles.Integer, Inv, out value)) return false;
            return value >= BigInteger.One;
        }

        static T ParseEnum<T>(string s, T fallback) where T : struct
        {
            try { if (Enum.IsDefined(typeof(T), s)) return (T)Enum.Parse(typeof(T), s, true); } catch { }
            return fallback;
        }
    }

    /// <summary>Weapon and skin names exported by the plugin to BepInEx\config\RavenBotWeapons.txt.</summary>
    public class WeaponListData
    {
        public bool FileFound;
        public DateTime WriteTimeUtc = DateTime.MinValue;
        public readonly List<string> Weapons = new List<string>();
        public readonly List<string> Skins = new List<string>();

        static bool ContainsIgnoreCase(List<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], value, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public static WeaponListData Load(string path)
        {
            WeaponListData d = new WeaponListData();
            try
            {
                if (!File.Exists(path)) return d;
                d.FileFound = true;
                d.WriteTimeUtc = File.GetLastWriteTimeUtc(path);
                string section = "";
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;
                    if (line[0] == '[' && line[line.Length - 1] == ']')
                    {
                        section = line.Substring(1, line.Length - 2).Trim();
                        continue;
                    }
                    if (section.Equals("Skins", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!ContainsIgnoreCase(d.Skins, line)) d.Skins.Add(line);
                    }
                    else
                    {
                        if (!ContainsIgnoreCase(d.Weapons, line)) d.Weapons.Add(line);
                    }
                }
            }
            catch { }
            return d;
        }
    }
}
