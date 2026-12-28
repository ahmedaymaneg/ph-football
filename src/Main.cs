using Godot;
using System;
using System.Collections.Generic;

namespace PHF;

public partial class Main : Node3D
{
    enum Screen { Title, Menu, TeamSelect, Settings, About, Match, Result }

    CanvasLayer ui;
    Control screenRoot, overlay;
    Hud hud;
    MatchView view;
    Engine engine;
    Settings settings;
    Sfx sfx;
    Screen screen = Screen.Title;
    TeamInfo[] matchTeams = new TeamInfo[2];
    bool paused;
    float acc;
    InputState prevInput;
    float resultDelay;
    bool keyboard = true;

    string shotName = "";
    string shotPath = "/tmp/ph-shot.png";
    float shotSim;
    int frames;
    bool shotDone;
    int testMatches;

    public override void _Ready()
    {
        settings = Settings.Load();
        Hud.Font = GD.Load<FontFile>("res://assets/Cairo.ttf");
        sfx = new Sfx();
        sfx.Build(this);
        sfx.SetEnabled(settings.Sound);

        ui = new CanvasLayer { Name = "UI" };
        AddChild(ui);
        screenRoot = new Control { Name = "Screens", MouseFilter = Control.MouseFilterEnum.Ignore };
        screenRoot.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        ui.AddChild(screenRoot);

        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a.StartsWith("--shot=")) shotName = a.Substring(7);
            if (a.StartsWith("--sim=")) float.TryParse(a.Substring(6), out shotSim);
            if (a.StartsWith("--out=")) shotPath = a.Substring(6);
            if (a == "--touch") keyboard = false;
            if (a.StartsWith("--test=")) testMatches = int.Parse(a.Substring(7));
        }

        if (testMatches > 0)
        {
            RunTests(testMatches);
            GetTree().Quit();
            return;
        }
        if (shotName != "")
        {
            GD.Print("SHOT MODE: " + shotName);
            if (shotName == "match" || shotName == "fulltime") { StartMatch(0, 1); if (shotName == "fulltime") shotSim = 10000; }
            else if (shotName == "menu") ShowMenu();
            else if (shotName == "select") ShowTeamSelect();
            else ShowTitle();
        }
        else ShowTitle();
    }

    void RunTests(int n)
    {
        for (int i = 0; i < n; i++)
        {
            var e = new Engine();
            var t = new[] { Data.Teams[i % Data.Teams.Count], Data.Teams[(i + 5) % Data.Teams.Count] };
            e.Setup(t, new[] { "4-3-3", "4-2-3-1" }, settings, 100 + i * 13);
            var none = new InputState();
            int guard = 0;
            while (e.St != MState.FullTime && guard < 60 * 60 * 12)
            {
                e.Update(1f / 60f, none);
                e.AutoControlUpdate();
                guard++;
            }
            GD.Print($"MATCH {i} {t[0].Short} {e.Score[0]}-{e.Score[1]} {t[1].Short} | poss {e.PossessionPct(0):0}/{e.PossessionPct(1):0} | shots {e.Shots[0]}/{e.Shots[1]} | onTarget {e.OnTarget[0]}/{e.OnTarget[1]} | simMin {(int)(guard / 3600f)}");
        }
    }

    void ClearScreen()
    {
        foreach (Node c in screenRoot.GetChildren()) { screenRoot.RemoveChild(c); c.QueueFree(); }
    }

    Control NewScreen()
    {
        ClearScreen();
        var c = new Control { MouseFilter = Control.MouseFilterEnum.Stop };
        c.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        c.LayoutDirection = Control.LayoutDirectionEnum.Rtl;
        screenRoot.AddChild(c);
        return c;
    }

    void Background(Control parent)
    {
        var bg = new ColorRect { Color = new Color("#06100b") };
        bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        bg.MouseFilter = Control.MouseFilterEnum.Ignore;
        parent.AddChild(bg);

        var glow = new ColorRect { Color = new Color(0.06f, 0.35f, 0.2f, 0.35f) };
        glow.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        glow.MouseFilter = Control.MouseFilterEnum.Ignore;
        parent.AddChild(glow);

        var colors = new[] { new Color("#1d1d1f"), new Color("#f2f2f2"), new Color("#0f8a4a") };
        for (int i = 0; i < 3; i++)
        {
            var s = new ColorRect { Color = colors[i] };
            s.SetAnchorsPreset(Control.LayoutPreset.TopWide);
            s.OffsetLeft = 0; s.OffsetRight = 0;
            s.OffsetTop = i * 14; s.OffsetBottom = i * 14 + 12;
            s.MouseFilter = Control.MouseFilterEnum.Ignore;
            parent.AddChild(s);
        }
        var accent = new ColorRect { Color = new Color("#e4312b") };
        accent.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        accent.OffsetTop = 44; accent.OffsetBottom = 47;
        accent.MouseFilter = Control.MouseFilterEnum.Ignore;
        parent.AddChild(accent);
    }

    void ShowTitle()
    {
        screen = Screen.Title;
        var c = NewScreen();
        Background(c);

        var title = Hud.MakeLabel("PH FOOTBALL", 108, new Color("#ffffff"));
        title.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        title.OffsetLeft = -700; title.OffsetRight = 700; title.OffsetTop = 96; title.OffsetBottom = 224;
        c.AddChild(title);

        var sub = Hud.MakeLabel("فلسطين · كرة القدم", 42, new Color("#0f8a4a"));
        sub.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        sub.OffsetLeft = -700; sub.OffsetRight = 700; sub.OffsetTop = 262; sub.OffsetBottom = 322;
        c.AddChild(sub);

        var line = new ColorRect { Color = new Color("#e4312b") };
        line.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        line.OffsetLeft = -180; line.OffsetRight = 180; line.OffsetTop = 334; line.OffsetBottom = 338;
        line.MouseFilter = Control.MouseFilterEnum.Ignore;
        c.AddChild(line);

        var start = Hud.MakeButton("ابدأ", 40, new Color("#0f8a4a"));
        start.SetAnchorsPreset(Control.LayoutPreset.Center);
        start.OffsetLeft = -220; start.OffsetRight = 220; start.OffsetTop = 20; start.OffsetBottom = 110;
        start.Pressed += () => { sfx.UiSfx(); ShowMenu(); };
        c.AddChild(start);

        var credit = Hud.MakeLabel("من صنع: أحمد أيمن", 26, new Color("#cfd8d2"));
        credit.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        credit.OffsetTop = -90; credit.OffsetBottom = -50;
        c.AddChild(credit);

        var ver = Hud.MakeLabel("النسخة 1.0 · مرحلة 1: الماتش", 18, new Color("#6f8a7c"));
        ver.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        ver.OffsetTop = -52; ver.OffsetBottom = -18;
        c.AddChild(ver);
    }

    void ShowMenu()
    {
        screen = Screen.Menu;
        var c = NewScreen();
        Background(c);

        var title = Hud.MakeLabel("PH FOOTBALL", 64, new Color("#ffffff"));
        title.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        title.OffsetLeft = -600; title.OffsetRight = 600; title.OffsetTop = 60; title.OffsetBottom = 150;
        c.AddChild(title);

        var box = new VBoxContainer();
        box.SetAnchorsPreset(Control.LayoutPreset.Center);
        box.OffsetLeft = -280; box.OffsetRight = 280; box.OffsetTop = -60; box.OffsetBottom = 320;
        box.AddThemeConstantOverride("separation", 18);
        c.AddChild(box);

        void Add(string text, Action a)
        {
            var b = Hud.MakeButton(text, 30);
            b.Pressed += () => { sfx.UiSfx(); a(); };
            box.AddChild(b);
        }
        Add("ماتش سريع", ShowTeamSelect);
        Add("الإعدادات", ShowSettings);
        Add("عن اللعبة", ShowAbout);

        var credit = Hud.MakeLabel("أحمد أيمن", 22, new Color("#8aa79a"));
        credit.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        credit.OffsetTop = -70; credit.OffsetBottom = -30;
        c.AddChild(credit);
    }

    void ShowTeamSelect()
    {
        screen = Screen.TeamSelect;
        var c = NewScreen();
        Background(c);

        var title = Hud.MakeLabel("اختر فريقك", 48, new Color("#ffffff"));
        title.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        title.OffsetLeft = -600; title.OffsetRight = 600; title.OffsetTop = 40; title.OffsetBottom = 120;
        c.AddChild(title);

        var hint = Hud.MakeLabel("الخصم: " + Data.Teams[(settings.HomeTeam + 3) % Data.Teams.Count].Name, 24, new Color("#9fc2ae"));
        hint.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        hint.OffsetLeft = -600; hint.OffsetRight = 600; hint.OffsetTop = 110; hint.OffsetBottom = 150;
        c.AddChild(hint);

        var grid = new GridContainer { Columns = 4 };
        grid.SetAnchorsPreset(Control.LayoutPreset.Center);
        grid.OffsetLeft = -620; grid.OffsetRight = 620; grid.OffsetTop = -140; grid.OffsetBottom = 300;
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddThemeConstantOverride("v_separation", 12);
        c.AddChild(grid);

        for (int i = 0; i < Data.Teams.Count; i++)
        {
            int idx = i;
            var t = Data.Teams[i];
            var b = Hud.MakeButton(t.Name, 22, t.Shirt.Darkened(0.15f));
            b.CustomMinimumSize = new Vector2(290, 70);
            b.AddThemeColorOverride("font_color", Luma(t.Shirt) > 0.6f ? new Color("#101010") : new Color("#ffffff"));
            b.Pressed += () => { sfx.UiSfx(); settings.HomeTeam = idx; settings.Save(); StartMatch(idx, (idx + 3) % Data.Teams.Count); };
            grid.AddChild(b);
        }

        var back = Hud.MakeButton("رجوع", 24, new Color("#2a2f36"));
        back.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        back.OffsetLeft = 24; back.OffsetRight = 200; back.OffsetTop = -84; back.OffsetBottom = -24;
        back.Pressed += () => { sfx.UiSfx(); ShowMenu(); };
        c.AddChild(back);
    }

    static float Luma(Color c) => 0.299f * c.R + 0.587f * c.G + 0.114f * c.B;

    void ShowSettings()
    {
        screen = Screen.Settings;
        var c = NewScreen();
        Background(c);

        var title = Hud.MakeLabel("الإعدادات", 48, new Color("#ffffff"));
        title.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        title.OffsetLeft = -600; title.OffsetRight = 600; title.OffsetTop = 40; title.OffsetBottom = 120;
        c.AddChild(title);

        var box = new VBoxContainer();
        box.SetAnchorsPreset(Control.LayoutPreset.Center);
        box.OffsetLeft = -320; box.OffsetRight = 320; box.OffsetTop = -120; box.OffsetBottom = 360;
        box.AddThemeConstantOverride("separation", 14);
        c.AddChild(box);

        void Row(string label, string value, Action next)
        {
            var b = Hud.MakeButton(label + ":  " + value, 24);
            b.Pressed += () => { sfx.UiSfx(); next(); };
            box.AddChild(b);
        }

        Row("الصعوبة", settings.Difficulty == 0 ? "سهل" : settings.Difficulty == 1 ? "متوسط" : "صعب", () =>
        {
            settings.Difficulty = (settings.Difficulty + 1) % 3; settings.Save(); ShowSettings();
        });
        Row("طول الماتش", settings.MatchMinutes + " دقيقة", () =>
        {
            settings.MatchMinutes = settings.MatchMinutes == 2 ? 4 : settings.MatchMinutes == 4 ? 6 : settings.MatchMinutes == 6 ? 8 : 2;
            settings.Save(); ShowSettings();
        });
        Row("الصوت", settings.Sound ? "مفتوح" : "مقفول", () =>
        {
            settings.Sound = !settings.Sound; settings.Save(); sfx.SetEnabled(settings.Sound); ShowSettings();
        });
        Row("الجودة", settings.HighQuality ? "عالية" : "عادية", () =>
        {
            settings.HighQuality = !settings.HighQuality; settings.Save(); ShowSettings();
        });
        Row("التحكم", settings.RightHanded ? "يمين" : "شمال", () =>
        {
            settings.RightHanded = !settings.RightHanded; settings.Save(); ShowSettings();
        });

        var back = Hud.MakeButton("رجوع", 24, new Color("#2a2f36"));
        back.Pressed += () => { sfx.UiSfx(); ShowMenu(); };
        box.AddChild(back);
    }

    void ShowAbout()
    {
        screen = Screen.About;
        var c = NewScreen();
        Background(c);

        var title = Hud.MakeLabel("عن اللعبة", 48, new Color("#ffffff"));
        title.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        title.OffsetLeft = -600; title.OffsetRight = 600; title.OffsetTop = 40; title.OffsetBottom = 120;
        c.AddChild(title);

        string text = "PH FOOTBALL — لعبة كرة قدم ثلاثية الأبعاد بهوية فلسطينية.\n\n" +
                      "النسخة الحالية: مرحلة 1 — ماتش كامل 11 ضد 11 قابل للعب على الموبايل.\n" +
                      "تحكم باللمس: عصا للحركة، وأزرار للتمرير والتسديد والبينية والجري والتدخل والتبديل.\n\n" +
                      "كل الفرق والأسماء والأطقم والشعارات من تصميم اللعبة، ومفيش أي شعارات أو لاعيبة حقيقية.\n" +
                      "الموسيقى والأصوات مولّدة داخل اللعبة.\n\n" +
                      "تصميم وتطوير: أحمد أيمن";

        var body = Hud.MakeLabel(text, 24, new Color("#dcece4"), HorizontalAlignment.Right);
        body.SetAnchorsPreset(Control.LayoutPreset.Center);
        body.OffsetLeft = -600; body.OffsetRight = 600; body.OffsetTop = -140; body.OffsetBottom = 300;
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        c.AddChild(body);

        var back = Hud.MakeButton("رجوع", 24, new Color("#2a2f36"));
        back.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        back.OffsetLeft = 24; back.OffsetRight = 200; back.OffsetTop = -84; back.OffsetBottom = -24;
        back.Pressed += () => { sfx.UiSfx(); ShowMenu(); };
        c.AddChild(back);
    }

    void StartMatch(int homeIdx, int awayIdx)
    {
        screen = Screen.Match;
        var c = NewScreen();
        c.MouseFilter = Control.MouseFilterEnum.Ignore;

        engine = new Engine();
        matchTeams[0] = Data.Teams[homeIdx];
        matchTeams[1] = Data.Teams[awayIdx];
        engine.Setup(matchTeams, new[] { "4-3-3", "4-2-3-1" }, settings, 42 + homeIdx * 7);
        engine.KickSound = sfx.KickSfx;
        engine.GoalSound = sfx.GoalSfx;
        engine.WhistleSound = sfx.WhistleSfx;
        engine.TackleSound = sfx.TackleSfx;

        view = new MatchView();
        view.Build(this, engine, matchTeams, settings.HighQuality);

        hud = new Hud();
        hud.Build(c, settings);
        hud.SetTeams(matchTeams[0].Short, matchTeams[1].Short, matchTeams[0].Shirt.Lightened(0.25f), matchTeams[1].Shirt.Lightened(0.25f));
        hud.OnPause = () => ShowPause(true);

        paused = false; acc = 0; resultDelay = 0; prevInput = default;
    }

    void ShowPause(bool on)
    {
        if (overlay != null) { overlay.QueueFree(); overlay = null; }
        paused = on;
        if (!on) return;
        overlay = new Control { MouseFilter = Control.MouseFilterEnum.Stop };
        overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        overlay.LayoutDirection = Control.LayoutDirectionEnum.Rtl;
        screenRoot.AddChild(overlay);

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.65f) };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        overlay.AddChild(dim);

        var title = Hud.MakeLabel("إيقاف مؤقت", 56, new Color("#ffffff"));
        title.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        title.OffsetLeft = -400; title.OffsetRight = 400; title.OffsetTop = 90; title.OffsetBottom = 190;
        overlay.AddChild(title);

        var box = new VBoxContainer();
        box.SetAnchorsPreset(Control.LayoutPreset.Center);
        box.OffsetLeft = -260; box.OffsetRight = 260; box.OffsetTop = -80; box.OffsetBottom = 260;
        box.AddThemeConstantOverride("separation", 18);
        overlay.AddChild(box);

        var resume = Hud.MakeButton("استكمال", 30);
        resume.Pressed += () => { sfx.UiSfx(); ShowPause(false); };
        box.AddChild(resume);
        var restart = Hud.MakeButton("إعادة الماتش", 30);
        restart.Pressed += () => { sfx.UiSfx(); ShowPause(false); StartMatch(settings.HomeTeam, (settings.HomeTeam + 3) % Data.Teams.Count); };
        box.AddChild(restart);
        var quit = Hud.MakeButton("خروج للقائمة", 30, new Color("#3a1d1d"));
        quit.Pressed += () => { sfx.UiSfx(); ShowPause(false); QuitMatch(); ShowMenu(); };
        box.AddChild(quit);
    }

    void QuitMatch()
    {
        if (view != null) { view.Root.QueueFree(); view = null; }
        engine = null;
        hud = null;
        paused = false;
    }

    void ShowResult()
    {
        screen = Screen.Result;
        var c = NewScreen();
        Background(c);
        int h = engine.Score[0], a = engine.Score[1];

        var title = Hud.MakeLabel(h > a ? "فوز " + matchTeams[0].Name : h < a ? "فوز " + matchTeams[1].Name : "تعادل", 56, new Color("#f5b81c"));
        title.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        title.OffsetLeft = -700; title.OffsetRight = 700; title.OffsetTop = 50; title.OffsetBottom = 140;
        c.AddChild(title);

        var score = Hud.MakeLabel($"{matchTeams[0].Short}  {h} - {a}  {matchTeams[1].Short}", 72, new Color("#ffffff"));
        score.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        score.OffsetLeft = -700; score.OffsetRight = 700; score.OffsetTop = 140; score.OffsetBottom = 250;
        c.AddChild(score);

        var stats = Hud.MakeLabel(
            $"الاستحواذ: {engine.PossessionPct(0):0}% - {engine.PossessionPct(1):0}%\n" +
            $"التسديدات: {engine.Shots[0]} - {engine.Shots[1]}\n" +
            $"على المرمى: {engine.OnTarget[0]} - {engine.OnTarget[1]}", 26, new Color("#dcece4"));
        stats.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        stats.OffsetLeft = -700; stats.OffsetRight = 700; stats.OffsetTop = 270; stats.OffsetBottom = 400;
        c.AddChild(stats);

        string scorers = "";
        foreach (var g in engine.Goals)
        {
            int mm = (int)(g.minute / 60f * 90f);
            scorers += $"⚽ {g.scorer} ({matchTeams[g.team].Short}) {mm}'\n";
        }
        if (scorers == "") scorers = "مفيش أهداف";
        var gl = Hud.MakeLabel(scorers, 22, new Color("#9fc2ae"));
        gl.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        gl.OffsetLeft = -700; gl.OffsetRight = 700; gl.OffsetTop = 400; gl.OffsetBottom = 560;
        c.AddChild(gl);

        var box = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        box.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        box.OffsetTop = -120; box.OffsetBottom = -40;
        box.AddThemeConstantOverride("separation", 20);
        c.AddChild(box);

        var again = Hud.MakeButton("ماتش تاني", 28);
        again.CustomMinimumSize = new Vector2(240, 62);
        again.Pressed += () => { sfx.UiSfx(); QuitMatch(); StartMatch(settings.HomeTeam, (settings.HomeTeam + 3) % Data.Teams.Count); };
        box.AddChild(again);

        var menu = Hud.MakeButton("القائمة", 28, new Color("#2a2f36"));
        menu.CustomMinimumSize = new Vector2(240, 62);
        menu.Pressed += () => { sfx.UiSfx(); QuitMatch(); ShowMenu(); };
        box.AddChild(menu);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        if (screen == Screen.Match && engine != null && !paused)
        {
            var input = hud.Read(engine, keyboard);
            if (input.Pass && !prevInput.Pass) engine.UserPass(false, false);
            if (input.Through && !prevInput.Through) engine.UserPass(true, false);
            if (input.Tackle && !prevInput.Tackle) engine.UserTackle();
            if (input.Switch && !prevInput.Switch) engine.UserSwitch();
            if (!input.Shoot && prevInput.Shoot) { engine.UserShoot(hud.ShootHold); hud.ShootHold = 0; }
            prevInput = input;

            acc += dt;
            int steps = 0;
            while (acc >= 1f / 60f && steps < 6)
            {
                engine.Update(1f / 60f, input);
                engine.AutoControlUpdate();
                acc -= 1f / 60f;
                steps++;
            }
            if (acc > 0.5f) acc = 0;

            view?.Update(dt, false);
            hud?.Update(engine, dt);

            if (engine.St == MState.FullTime)
            {
                resultDelay += dt;
                if (resultDelay > 1.6f) ShowResult();
            }
        }

        if (shotName != "" && !shotDone)
        {
            frames++;
            if ((shotName == "match" || shotName == "fulltime") && engine != null && shotSim > 0)
            {
                float left = shotSim;
                var noInput = new InputState();
                int guard = 0;
                while (left > 0 && guard < 400000)
                {
                    engine.Update(1f / 60f, noInput);
                    engine.AutoControlUpdate();
                    left -= 1f / 60f; guard++;
                    if (engine.St == MState.FullTime) break;
                }
                shotSim = 0;
                if (engine.St == MState.FullTime) { resultDelay = 99f; }
                view?.Update(0.4f, false);
                hud?.Update(engine, 0.4f);
            }
            if (frames > 10)
            {
                shotDone = true;
                var img = GetViewport().GetTexture().GetImage();
                img.SavePng(shotPath);
                GD.Print("SAVED " + shotPath);
                GetTree().Quit();
            }
        }
    }
}
