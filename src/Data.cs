using Godot;
using System;
using System.Collections.Generic;

namespace PHF;

public class TeamInfo
{
    public string Name;      // Arabic name
    public string Short;     // 3-letter code
    public Color Shirt;      // primary kit
    public Color Shorts;
    public Color Socks;
    public Color Gk;
    public Color Accent;     // trim / badge accent
    public int Strength;     // 60..85

    public TeamInfo(string name, string shortName, Color shirt, Color shorts, Color socks, Color gk, Color accent, int strength)
    {
        Name = name; Short = shortName; Shirt = shirt; Shorts = shorts; Socks = socks; Gk = gk; Accent = accent; Strength = strength;
    }
}

public class PlayerData
{
    public string Name;
    public int Number;
    public string Role;   // GK, DF, MF, FW
    public string Slot;   // GK, LB, CB, RB, CDM, CM, CAM, LW, RW, ST ...
    public int Pace, Shoot, Pass, Def, Phys;
    public int Overall => (Pace + Shoot + Pass + Def + Phys) / 5;
}

public static class Data
{
    public static readonly List<TeamInfo> Teams = new List<TeamInfo>
    {
        new("فلسطين",        "PLE", new Color("#e4312b"), new Color("#1d1d1f"), new Color("#f2f2f2"), new Color("#0f8a4a"), new Color("#0f8a4a"), 80),
        new("نادي القدس",    "QDS", new Color("#0f8a4a"), new Color("#f2f2f2"), new Color("#0f8a4a"), new Color("#e4312b"), new Color("#e4312b"), 78),
        new("شباب غزة",      "GZA", new Color("#e4312b"), new Color("#0f8a4a"), new Color("#e4312b"), new Color("#1d1d1f"), new Color("#f2f2f2"), 76),
        new("نادي الخليل",   "HBR", new Color("#f2f2f2"), new Color("#1d1d1f"), new Color("#f2f2f2"), new Color("#e4312b"), new Color("#0f8a4a"), 75),
        new("أهلي نابلس",    "NBS", new Color("#1d1d1f"), new Color("#e4312b"), new Color("#1d1d1f"), new Color("#f2f2f2"), new Color("#e4312b"), 74),
        new("نادي يافا",     "YFA", new Color("#f5b81c"), new Color("#1d1d1f"), new Color("#f5b81c"), new Color("#0f8a4a"), new Color("#1d1d1f"), 74),
        new("نادي حيفا",     "HFA", new Color("#0f8a4a"), new Color("#1d1d1f"), new Color("#f2f2f2"), new Color("#e4312b"), new Color("#f5b81c"), 73),
        new("شباب رام الله", "RAM", new Color("#3a6fd8"), new Color("#f2f2f2"), new Color("#3a6fd8"), new Color("#e4312b"), new Color("#f2f2f2"), 72),
        new("نادي بيت لحم",  "BTL", new Color("#8e44ad"), new Color("#f2f2f2"), new Color("#8e44ad"), new Color("#0f8a4a"), new Color("#f5b81c"), 71),
        new("نادي جنين",     "JNN", new Color("#e4312b"), new Color("#f2f2f2"), new Color("#1d1d1f"), new Color("#0f8a4a"), new Color("#f2f2f2"), 70),
        new("نادي طولكرم",   "TLK", new Color("#f2f2f2"), new Color("#0f8a4a"), new Color("#e4312b"), new Color("#1d1d1f"), new Color("#0f8a4a"), 70),
        new("نادي أريحا",    "ARI", new Color("#f5b81c"), new Color("#0f8a4a"), new Color("#1d1d1f"), new Color("#e4312b"), new Color("#0f8a4a"), 69),
        new("نادي رفح",      "RFH", new Color("#1d1d1f"), new Color("#f5b81c"), new Color("#1d1d1f"), new Color("#f2f2f2"), new Color("#f5b81c"), 68),
        new("نادي خان يونس", "KHY", new Color("#0f8a4a"), new Color("#f5b81c"), new Color("#0f8a4a"), new Color("#e4312b"), new Color("#f2f2f2"), 68),
        new("نادي صفد",      "SFD", new Color("#3a6fd8"), new Color("#1d1d1f"), new Color("#f2f2f2"), new Color("#f5b81c"), new Color("#3a6fd8"), 67),
        new("نادي عكا",      "AKA", new Color("#f2f2f2"), new Color("#3a6fd8"), new Color("#3a6fd8"), new Color("#0f8a4a"), new Color("#3a6fd8"), 66),
    };

    static readonly string[] FirstNames =
    {
        "أحمد","محمد","يوسف","عمر","خالد","سامي","زياد","رامي","أنس","باسل","طارق","ليث",
        "كريم","ماجد","هاني","وليد","نادر","سائد","معاذ","جهاد","أمين","فادي","بلال","سيف"
    };
    static readonly string[] LastNames =
    {
        "أبو علي","النجار","الشريف","حجازي","قاسم","منصور","برغوثي","خليل","سالم","درويش","أبو زيد","الحلبي",
        "شاهين","الجمل","الخطيب","زيتون","عوض","مصطفى","العمري","حمدان","أبو ندى","السلطان","فارس","بركات"
    };

    // Formation slots: x in [-1..1] (defence..attack), z in [-1..1] (left..right)
    public class Slot { public string Code; public float X; public float Z; public string Role;
        public Slot(string c, float x, float z, string r) { Code = c; X = x; Z = z; Role = r; } }

    public static readonly Dictionary<string, Slot[]> Formations = new()
    {
        ["4-3-3"] = new[]
        {
            new Slot("GK", -0.97f, 0f, "GK"),
            new Slot("LB", -0.78f, -0.72f, "DF"), new Slot("CB", -0.86f, -0.26f, "DF"),
            new Slot("CB", -0.86f, 0.26f, "DF"), new Slot("RB", -0.78f, 0.72f, "DF"),
            new Slot("CM", -0.42f, -0.34f, "MF"), new Slot("CDM", -0.58f, 0f, "MF"), new Slot("CM", -0.42f, 0.34f, "MF"),
            new Slot("LW", 0.30f, -0.66f, "FW"), new Slot("ST", 0.44f, 0f, "FW"), new Slot("RW", 0.30f, 0.66f, "FW"),
        },
        ["4-4-2"] = new[]
        {
            new Slot("GK", -0.97f, 0f, "GK"),
            new Slot("LB", -0.78f, -0.72f, "DF"), new Slot("CB", -0.86f, -0.26f, "DF"),
            new Slot("CB", -0.86f, 0.26f, "DF"), new Slot("RB", -0.78f, 0.72f, "DF"),
            new Slot("LM", -0.30f, -0.68f, "MF"), new Slot("CM", -0.40f, -0.22f, "MF"),
            new Slot("CM", -0.40f, 0.22f, "MF"), new Slot("RM", -0.30f, 0.68f, "MF"),
            new Slot("ST", 0.42f, -0.18f, "FW"), new Slot("ST", 0.42f, 0.18f, "FW"),
        },
        ["4-2-3-1"] = new[]
        {
            new Slot("GK", -0.97f, 0f, "GK"),
            new Slot("LB", -0.78f, -0.72f, "DF"), new Slot("CB", -0.86f, -0.26f, "DF"),
            new Slot("CB", -0.86f, 0.26f, "DF"), new Slot("RB", -0.78f, 0.72f, "DF"),
            new Slot("CDM", -0.58f, -0.22f, "MF"), new Slot("CDM", -0.58f, 0.22f, "MF"),
            new Slot("LM", -0.18f, -0.66f, "MF"), new Slot("CAM", -0.10f, 0f, "MF"), new Slot("RM", -0.18f, 0.66f, "MF"),
            new Slot("ST", 0.44f, 0f, "FW"),
        },
        ["3-5-2"] = new[]
        {
            new Slot("GK", -0.97f, 0f, "GK"),
            new Slot("CB", -0.84f, -0.36f, "DF"), new Slot("CB", -0.88f, 0f, "DF"), new Slot("CB", -0.84f, 0.36f, "DF"),
            new Slot("LM", -0.30f, -0.80f, "MF"), new Slot("CM", -0.44f, -0.24f, "MF"),
            new Slot("CDM", -0.52f, 0f, "MF"), new Slot("CM", -0.44f, 0.24f, "MF"), new Slot("RM", -0.30f, 0.80f, "MF"),
            new Slot("ST", 0.42f, -0.18f, "FW"), new Slot("ST", 0.42f, 0.18f, "FW"),
        },
    };

    public static PlayerData[] BuildSquad(TeamInfo t, string formation, int seed)
    {
        var rnd = new Random(seed);
        var slots = Formations.ContainsKey(formation) ? Formations[formation] : Formations["4-3-3"];
        var list = new List<PlayerData>();
        int number = 1;
        foreach (var s in slots)
        {
            int baseR = t.Strength + rnd.Next(-6, 7);
            var p = new PlayerData
            {
                Slot = s.Code,
                Role = s.Role,
                Number = s.Code == "GK" ? 1 : (number == 1 ? ++number : number++),
                Name = FirstNames[rnd.Next(FirstNames.Length)] + " " + LastNames[rnd.Next(LastNames.Length)],
            };
            int Pac = Math.Clamp(baseR + (s.Role == "FW" ? 6 : s.Role == "DF" ? -2 : 0) + rnd.Next(-5, 6), 45, 94);
            int Sho = Math.Clamp(baseR + (s.Role == "FW" ? 6 : s.Role == "DF" ? -10 : 0) + rnd.Next(-5, 6), 40, 94);
            int Pas = Math.Clamp(baseR + (s.Role == "MF" ? 5 : 0) + rnd.Next(-5, 6), 40, 94);
            int Def = Math.Clamp(baseR + (s.Role == "DF" ? 8 : s.Role == "FW" ? -8 : 0) + rnd.Next(-5, 6), 40, 94);
            int Phy = Math.Clamp(baseR + rnd.Next(-6, 7), 45, 94);
            if (s.Role == "GK") { Pac = Math.Clamp(baseR - 5, 40, 80); Def = Math.Clamp(baseR + 8, 50, 96); }
            p.Pace = Pac; p.Shoot = Sho; p.Pass = Pas; p.Def = Def; p.Phys = Phy;
            list.Add(p);
        }
        return list.ToArray();
    }
}

public class Settings
{
    public int Difficulty = 1;      // 0 easy, 1 normal, 2 hard
    public int MatchMinutes = 4;    // real minutes per match
    public bool Sound = true;
    public bool RightHanded = true;
    public bool HighQuality = true;
    public int HomeTeam = 0;

    public static Settings Load()
    {
        var s = new Settings();
        var cfg = new ConfigFile();
        if (cfg.Load("user://ph_settings.cfg") == Error.Ok)
        {
            s.Difficulty = (int)cfg.GetValue("game", "difficulty", 1);
            s.MatchMinutes = (int)cfg.GetValue("game", "minutes", 4);
            s.Sound = (bool)cfg.GetValue("game", "sound", true);
            s.RightHanded = (bool)cfg.GetValue("game", "right_handed", true);
            s.HighQuality = (bool)cfg.GetValue("game", "high_quality", true);
            s.HomeTeam = (int)cfg.GetValue("game", "home_team", 0);
        }
        return s;
    }

    public void Save()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("game", "difficulty", Difficulty);
        cfg.SetValue("game", "minutes", MatchMinutes);
        cfg.SetValue("game", "sound", Sound);
        cfg.SetValue("game", "right_handed", RightHanded);
        cfg.SetValue("game", "high_quality", HighQuality);
        cfg.SetValue("game", "home_team", HomeTeam);
        cfg.Save("user://ph_settings.cfg");
    }
}
