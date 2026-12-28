using Godot;
using System;

namespace PHF;

// Circular action button that reacts to touch and mouse.
public partial class ActionButton : Control
{
    public string Caption = "";
    public Color Tint = new Color("#0f8a4a");
    public Action PressedAction;
    public Action ReleasedAction;
    public bool Held;
    float glow;
    int touchIndex = -1;

    public ActionButton()
    {
        MouseFilter = MouseFilterEnum.Stop;
        CustomMinimumSize = new Vector2(92, 92);
        Size = new Vector2(92, 92);
        PivotOffset = new Vector2(46, 46);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventScreenTouch t)
        {
            if (t.Pressed && touchIndex < 0)
            {
                touchIndex = t.Index; Held = true; glow = 1f;
                PressedAction?.Invoke();
                AcceptEvent();
            }
            else if (!t.Pressed && t.Index == touchIndex)
            {
                touchIndex = -1; Held = false;
                ReleasedAction?.Invoke();
                AcceptEvent();
            }
        }
        else if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
        {
            if (mb.Pressed) { Held = true; glow = 1f; PressedAction?.Invoke(); }
            else { Held = false; ReleasedAction?.Invoke(); }
            AcceptEvent();
        }
    }

    public override void _Process(double delta)
    {
        glow = Mathf.Max(0, glow - (float)delta * 3.2f);
        Scale = new Vector2(1f - glow * 0.06f, 1f - glow * 0.06f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var c = new Vector2(46, 46);
        float r = 44;
        DrawCircle(c + new Vector2(0, 3), r, new Color(0, 0, 0, 0.35f));
        DrawCircle(c, r, new Color(Tint.R, Tint.G, Tint.B, Held ? 0.98f : 0.82f));
        DrawArc(c, r - 2, 0, Mathf.Tau, 32, new Color(1, 1, 1, Held ? 0.95f : 0.5f), 2.5f);
        if (glow > 0.02f) DrawArc(c, r + 3 * glow, 0, Mathf.Tau, 32, new Color(1, 1, 1, glow * 0.5f), 3f);
        var font = Hud.Font;
        if (font != null && Caption.Length > 0)
        {
            int fs = Caption.Length > 5 ? 15 : 18;
            var size = font.GetStringSize(Caption, HorizontalAlignment.Center, -1, fs);
            DrawString(font, c + new Vector2(-size.X / 2, size.Y / 4), Caption, HorizontalAlignment.Left, -1, fs, new Color(1, 1, 1));
        }
    }
}

public partial class Joystick : Control
{
    public Vector2 Value = Vector2.Zero;
    int touchIndex = -1;
    Vector2 knob;
    Vector2 center;
    float radius = 92;

    public Joystick()
    {
        MouseFilter = MouseFilterEnum.Stop;
        CustomMinimumSize = new Vector2(200, 200);
        Size = new Vector2(200, 200);
    }

    public override void _Ready()
    {
        center = Size / 2;
        radius = Mathf.Min(Size.X, Size.Y) * 0.46f;
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventScreenTouch t)
        {
            if (t.Pressed && touchIndex < 0)
            {
                touchIndex = t.Index;
                UpdateKnob(t.Position);
                AcceptEvent();
            }
            else if (!t.Pressed && t.Index == touchIndex)
            {
                touchIndex = -1;
                Value = Vector2.Zero;
                knob = Vector2.Zero;
                AcceptEvent();
            }
        }
        else if (@event is InputEventScreenDrag d && d.Index == touchIndex)
        {
            UpdateKnob(d.Position);
            AcceptEvent();
        }
        else if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
        {
            if (mb.Pressed) { touchIndex = 0; UpdateKnob(mb.Position); }
            else if (touchIndex == 0) { touchIndex = -1; Value = Vector2.Zero; knob = Vector2.Zero; }
            AcceptEvent();
        }
        else if (@event is InputEventMouseMotion mm && touchIndex == 0)
        {
            UpdateKnob(mm.Position);
        }
    }

    void UpdateKnob(Vector2 pos)
    {
        center = Size / 2;
        radius = Mathf.Min(Size.X, Size.Y) * 0.46f;
        var d = pos - center;
        if (d.Length() > radius) d = d.Normalized() * radius;
        knob = d;
        Value = d / radius;
    }

    public override void _Draw()
    {
        center = Size / 2;
        radius = Mathf.Min(Size.X, Size.Y) * 0.46f;
        DrawCircle(center, radius, new Color(0.05f, 0.06f, 0.08f, 0.42f));
        DrawArc(center, radius, 0, Mathf.Tau, 40, new Color(1, 1, 1, 0.35f), 3f);
        DrawCircle(center + knob, radius * 0.42f, new Color(0.95f, 0.96f, 0.97f, 0.85f));
        DrawCircle(center + knob, radius * 0.42f, new Color(0.06f, 0.5f, 0.29f, 0.5f));
    }

    public override void _Process(double delta) { QueueRedraw(); }
}

public class Hud
{
    public static FontFile Font;
    public CanvasLayer Layer;
    public Control Root;
    public Label Clock, ScoreHome, ScoreAway, Banner, Sub, CodeHome, CodeAway;
    public Panel ScorePanel;
    public Joystick Stick;
    public ActionButton PassBtn, ShootBtn, ThroughBtn, SprintBtn, TackleBtn, SwitchBtn, PauseBtn;
    public Action OnPause;
    public float ShootHold;
    public bool ShootHeld;
    public bool SprintHeld;

    public static StyleBoxFlat Panel(Color bg, int radius = 14, Color? border = null, int bw = 0)
    {
        var sb = new StyleBoxFlat { BgColor = bg };
        sb.CornerRadiusTopLeft = sb.CornerRadiusTopRight = sb.CornerRadiusBottomLeft = sb.CornerRadiusBottomRight = radius;
        sb.ContentMarginLeft = 18; sb.ContentMarginRight = 18; sb.ContentMarginTop = 8; sb.ContentMarginBottom = 8;
        if (border.HasValue) { sb.BorderColor = border.Value; sb.BorderWidthLeft = sb.BorderWidthRight = sb.BorderWidthTop = sb.BorderWidthBottom = bw; }
        return sb;
    }

    public static Button MakeButton(string text, int size = 26, Color? bg = null)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 62) };
        b.AddThemeFontOverride("font", Font);
        b.AddThemeFontSizeOverride("font_size", size);
        b.AddThemeColorOverride("font_color", new Color("#ffffff"));
        b.AddThemeColorOverride("font_hover_color", new Color("#ffe680"));
        b.AddThemeColorOverride("font_pressed_color", new Color("#ffe680"));
        b.AddThemeStyleboxOverride("normal", Panel(bg ?? new Color("#12291d"), 12, new Color("#0f8a4a"), 2));
        b.AddThemeStyleboxOverride("hover", Panel(new Color("#1a3b29"), 12, new Color("#e4312b"), 2));
        b.AddThemeStyleboxOverride("pressed", Panel(new Color("#0b1f15"), 12, new Color("#f5b81c"), 2));
        b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        return b;
    }

    public static Label MakeLabel(string text, int size, Color color, HorizontalAlignment align = HorizontalAlignment.Center)
    {
        var l = new Label { Text = text, HorizontalAlignment = align, VerticalAlignment = VerticalAlignment.Center };
        l.AddThemeFontOverride("font", Font);
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        return l;
    }

    public void Build(Control parent, Settings settings)
    {
        Root = new Control { Name = "Hud", MouseFilter = Control.MouseFilterEnum.Ignore };
        Root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        parent.AddChild(Root);
        Root.LayoutDirection = Control.LayoutDirectionEnum.Ltr;

        ScorePanel = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
        ScorePanel.AddThemeStyleboxOverride("panel", Panel(new Color(0.03f, 0.09f, 0.06f, 0.88f), 16, new Color("#0f8a4a"), 2));
        Root.AddChild(ScorePanel);
        ScorePanel.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        ScorePanel.OffsetLeft = -230; ScorePanel.OffsetRight = 230; ScorePanel.OffsetTop = 10; ScorePanel.OffsetBottom = 74;

        var hb = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        hb.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        hb.AddThemeConstantOverride("separation", 16);
        ScorePanel.AddChild(hb);

        CodeHome = MakeLabel("PLE", 22, new Color("#f2f2f2"));
        ScoreHome = MakeLabel("0", 34, new Color("#f5b81c"));
        Clock = MakeLabel("00:00", 24, new Color("#f2f2f2"));
        ScoreAway = MakeLabel("0", 34, new Color("#f5b81c"));
        CodeAway = MakeLabel("QDS", 22, new Color("#f2f2f2"));
        foreach (var l in new[] { CodeHome, ScoreHome, Clock, ScoreAway, CodeAway })
        {
            l.CustomMinimumSize = new Vector2(l == Clock ? 96 : 58, 44);
            hb.AddChild(l);
        }

        Banner = MakeLabel("", 54, new Color("#f5b81c"));
        Banner.SetAnchorsPreset(Control.LayoutPreset.Center);
        Banner.OffsetLeft = -400; Banner.OffsetRight = 400; Banner.OffsetTop = -150; Banner.OffsetBottom = -40;
        Banner.MouseFilter = Control.MouseFilterEnum.Ignore;
        Root.AddChild(Banner);

        Sub = MakeLabel("", 30, new Color("#ffffff"));
        Sub.SetAnchorsPreset(Control.LayoutPreset.Center);
        Sub.OffsetLeft = -400; Sub.OffsetRight = 400; Sub.OffsetTop = -60; Sub.OffsetBottom = 10;
        Sub.MouseFilter = Control.MouseFilterEnum.Ignore;
        Root.AddChild(Sub);

        PauseBtn = new ActionButton { Caption = "||", Tint = new Color("#1b2430") };
        Root.AddChild(PauseBtn);
        PauseBtn.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        PauseBtn.OffsetLeft = -80; PauseBtn.OffsetRight = -16; PauseBtn.OffsetTop = 12; PauseBtn.OffsetBottom = 76;
        PauseBtn.CustomMinimumSize = new Vector2(64, 64);
        PauseBtn.PressedAction = () => OnPause?.Invoke();

        Stick = new Joystick();
        Root.AddChild(Stick);
        bool right = settings.RightHanded;
        Stick.SetAnchorsPreset(right ? Control.LayoutPreset.BottomLeft : Control.LayoutPreset.BottomRight);
        if (right) { Stick.OffsetLeft = 24; Stick.OffsetRight = 264; Stick.OffsetTop = -284; Stick.OffsetBottom = -44; }
        else { Stick.OffsetLeft = -264; Stick.OffsetRight = -24; Stick.OffsetTop = -284; Stick.OffsetBottom = -44; }

        PassBtn = Btn("تمرير", new Color("#0f8a4a"));
        ShootBtn = Btn("تسديد", new Color("#e4312b"));
        ThroughBtn = Btn("بينية", new Color("#3a6fd8"));
        SprintBtn = Btn("جري", new Color("#f5b81c"));
        TackleBtn = Btn("تدخل", new Color("#8e44ad"));
        SwitchBtn = Btn("تبديل", new Color("#455a64"));

        void Place(Control c, float ax, float ay)
        {
            Root.AddChild(c);
            c.SetAnchorsPreset(right ? Control.LayoutPreset.BottomRight : Control.LayoutPreset.BottomLeft);
            float ox = right ? -ax : ax;
            float oy = -ay;
            c.OffsetLeft = ox - 46; c.OffsetRight = ox + 46; c.OffsetTop = oy - 46; c.OffsetBottom = oy + 46;
        }
        Place(PassBtn, 130, 130);
        Place(ShootBtn, 250, 105);
        Place(ThroughBtn, 110, 260);
        Place(SprintBtn, 250, 250);
        Place(TackleBtn, 370, 175);
        Place(SwitchBtn, 40, 330);

        ShootBtn.PressedAction = () => { ShootHeld = true; ShootHold = 0; };
        ShootBtn.ReleasedAction = () => { ShootHeld = false; };
        SprintBtn.PressedAction = () => SprintHeld = true;
        SprintBtn.ReleasedAction = () => SprintHeld = false;
    }

    ActionButton Btn(string caption, Color tint) => new ActionButton { Caption = caption, Tint = tint };

    public void SetTeams(string home, string away, Color homeC, Color awayC)
    {
        CodeHome.Text = home; CodeAway.Text = away;
        CodeHome.AddThemeColorOverride("font_color", homeC);
        CodeAway.AddThemeColorOverride("font_color", awayC);
    }

    public void Update(Engine e, float dt)
    {
        ScoreHome.Text = e.Score[0].ToString();
        ScoreAway.Text = e.Score[1].ToString();
        int total = (int)e.Clock;
        int mm = total / 60, ss = total % 60;
        Clock.Text = $"{mm:00}:{ss:00}";
        Banner.Text = e.BannerT > 0 ? e.Banner : "";
        Sub.Text = e.SubT > 0 ? e.SubText : "";
        Banner.Modulate = new Color(1, 1, 1, Mathf.Clamp(e.BannerT, 0, 1));
        if (ShootHeld) ShootHold = Mathf.Min(ShootHold + dt, 1f);
    }

    public InputState Read(Engine e, bool keyboard)
    {
        var st = new InputState();
        st.Move = new Vector2(Stick.Value.X, Stick.Value.Y);
        if (keyboard)
        {
            var k = Vector2.Zero;
            if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up)) k.Y -= 1;
            if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down)) k.Y += 1;
            if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left)) k.X -= 1;
            if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) k.X += 1;
            if (k.LengthSquared() > 0.01f) st.Move = k.Normalized();
            st.Sprint = Input.IsKeyPressed(Key.Shift);
        }
        st.Sprint |= SprintHeld;
        st.Shoot |= ShootHeld;
        st.Pass |= PassBtn.Held;
        st.Through |= ThroughBtn.Held;
        st.Tackle |= TackleBtn.Held;
        st.Switch |= SwitchBtn.Held;
        if (st.Move.LengthSquared() > 1) st.Move = st.Move.Normalized();
        return st;
    }
}
