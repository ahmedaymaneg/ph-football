using Godot;
using System;
using System.Collections.Generic;

namespace PHF;

public enum MState { Kickoff, Playing, Goal, Restart, HalfTime, FullTime }

public class P
{
    public int Team; public int Index; public PlayerData D;
    public Vector2 Pos, Home, Vel;
    public float Facing;          // radians, pitch plane (atan2(z,x))
    public float Stam = 1f;
    public float KickCd, TackleCd, Think;
    public float AnimPhase, KickAnim;
    public bool IsGK => D.Slot == "GK";
    public float Speed => 5.0f + (D.Pace - 50) * 0.045f;
    public float Accel => 22f + D.Phys * 0.12f;
    public Vector2 Dir => new(Mathf.Cos(Facing), Mathf.Sin(Facing));
}

public struct InputState
{
    public Vector2 Move;
    public bool Pass, Through, Shoot, Sprint, Tackle, Switch;
    public bool Any => Move.LengthSquared() > 0.01f || Pass || Through || Shoot || Sprint || Tackle || Switch;
}

public class Engine
{
    public const float HX = 52.5f, HZ = 34f, GOALW = 3.66f, GOALH = 2.44f;
    public const float BOXR = 16.5f, BOXZ = 20.16f;

    public P[] Players = new P[22];
    public Vector2 BallPos;
    public float BallH = 0.11f, BallVH;
    public Vector2 BallVel;
    public P Owner;
    public int LastTouchTeam = -1;
    public float Spin;               // visual ball spin

    public float Clock, HalfLen;
    public int Half = 1;
    public int[] Score = new int[2];
    public int[] Shots = new int[2];
    public int[] OnTarget = new int[2];
    public float[] PossT = new float[2];
    public int[] AttackDir = new int[2] { 1, -1 };

    public MState St = MState.Kickoff;
    public float StateT;
    public string Banner = "";
    public float BannerT;
    public string SubText = "";
    public float SubT;

    public int UserTeam = 0;
    public P Controlled;
    public int Difficulty = 1;
    public float MatchLen;
    public Random Rng = new(12345);
    public List<(float minute, int team, string scorer)> Goals = new();

    public Vector2 AttackGoal(int team) => new(AttackDir[team] * HX, 0);
    public Vector2 OwnGoal(int team) => new(-AttackDir[team] * HX, 0);

    public void Setup(TeamInfo[] teams, string[] formations, Settings s, int seed)
    {
        Rng = new Random(seed);
        Difficulty = s.Difficulty;
        MatchLen = Mathf.Max(60, s.MatchMinutes * 60);
        HalfLen = MatchLen * 0.5f;
        Clock = 0; Half = 1; Score = new int[2]; Shots = new int[2]; OnTarget = new int[2];
        PossT = new float[2]; Goals.Clear(); AttackDir = new int[2] { 1, -1 };
        for (int t = 0; t < 2; t++)
        {
            var squad = Data.BuildSquad(teams[t], formations[t], seed * 7 + t);
            var slots = Data.Formations.ContainsKey(formations[t]) ? Data.Formations[formations[t]] : Data.Formations["4-3-3"];
            for (int i = 0; i < 11; i++)
            {
                var pl = new P { Team = t, Index = i, D = squad[i] };
                Players[t * 11 + i] = pl;
                PlaceHome(pl, slots[i]);
            }
        }
        UserTeam = 0;
        Controlled = Players[9]; // a forward
        Kickoff(0);
        Banner = ""; BannerT = 0; SubText = ""; SubT = 0;
    }

    void PlaceHome(P p, Data.Slot slot)
    {
        float x = slot.X * HX * 0.92f;
        float z = slot.Z * HZ * 0.88f;
        // mirror for team 1 and for the current attacking direction
        if (p.Team == 1) { x = -x; z = -z; }
        p.Home = new Vector2(x, z);
        p.Pos = p.Home;
        p.Vel = Vector2.Zero;
        p.Facing = p.Team == 0 ? 0 : Mathf.Pi;
    }

    void FlipSides()
    {
        AttackDir[0] = -AttackDir[0]; AttackDir[1] = -AttackDir[1];
        foreach (var p in Players)
        {
            p.Home = new Vector2(-p.Home.X, -p.Home.Y);
            p.Pos = p.Home;
            p.Vel = Vector2.Zero;
        }
    }

    public void Kickoff(int team)
    {
        foreach (var p in Players) { p.Pos = p.Home; p.Vel = Vector2.Zero; p.KickCd = 0; p.TackleCd = 0; }
        // kicking team: two players near the centre spot
        var t0 = Players[team * 11 + 9];
        var t1 = Players[team * 11 + 6];
        t0.Pos = new Vector2(-AttackDir[team] * 1.2f, 0.9f);
        t1.Pos = new Vector2(-AttackDir[team] * 2.2f, -1.6f);
        BallPos = Vector2.Zero; BallH = 0.11f; BallVel = Vector2.Zero; BallVH = 0; Owner = null;
        LastTouchTeam = team;
        St = MState.Kickoff; StateT = 1.1f;
        Controlled = team == UserTeam ? t0 : NearestTo(UserTeam, BallPos);
        Banner = ""; 
    }

    P NearestTo(int team, Vector2 p, bool includeGk = false)
    {
        P best = null; float bd = 1e9f;
        for (int i = 0; i < 11; i++)
        {
            var pl = Players[team * 11 + i];
            if (!includeGk && pl.IsGK) continue;
            float d = pl.Pos.DistanceSquaredTo(p);
            if (d < bd) { bd = d; best = pl; }
        }
        return best;
    }

    float TeamBestPassTarget(P from, Vector2 aimDir, out float score)
    {
        score = -1e9f; float best = 0;
        var goal = AttackGoal(from.Team);
        foreach (var p in Players)
        {
            if (p.Team != from.Team || p == from) continue;
            float d = from.Pos.DistanceTo(p.Pos);
            if (d < 4 || d > 42) continue;
            var dir = (p.Pos - from.Pos).Normalized();
            float align = dir.Dot(aimDir);
            if (align < 0.1f) continue;
            float advance = (p.Pos.X - from.Pos.X) * AttackDir[from.Team];
            float openness = 20f;
            foreach (var o in Players)
                if (o.Team != from.Team) openness = Mathf.Min(openness, o.Pos.DistanceTo(p.Pos));
            float s = align * 26f + advance * 0.7f + Mathf.Min(openness, 14f) * 1.6f - Mathf.Abs(d - 16f) * 0.5f;
            if (p.IsGK) s -= 40;
            if (s > score) { score = s; best = p.Index; }
        }
        return best;
    }

    void GiveBall(P p) { Owner = p; LastTouchTeam = p.Team; p.KickCd = 0.12f; }

    public void Pass(P from, Vector2 dir, bool through, bool lob)
    {
        if (from == null) return;
        P target = null; float bs = -1e9f;
        float bestIdx = TeamBestPassTarget(from, dir, out bs);
        foreach (var p in Players) if (p.Team == from.Team && p.Index == (int)bestIdx) target = p;
        Vector2 aim = target != null ? target.Pos + (through ? new Vector2(AttackDir[from.Team] * 4f, 0) : Vector2.Zero) : from.Pos + dir * 14f;
        Vector2 v = (aim - BallPos);
        float dist = v.Length();
        if (dist < 0.5f) dist = 0.5f;
        v = v / dist;
        float power = Mathf.Clamp(6.5f + dist * 0.5f, 9f, 24f) * (0.85f + from.D.Pass / 200f);
        BallVel = v * power;
        BallVH = lob ? 6.5f : (through ? 0.8f : 0f);
        BallH = Mathf.Max(BallH, 0.12f);
        Owner = null; LastTouchTeam = from.Team; from.KickCd = 0.28f;
        from.KickAnim = 0.22f;
        LastKicker = from;
        KickSound?.Invoke(0.5f);
    }

    public P LastKicker;

    public void Shoot(P from, float hold)
    {
        if (from == null) return;
        var goal = AttackGoal(from.Team);
        float dist = from.Pos.DistanceTo(goal);
        float acc = Mathf.Clamp(0.62f - dist / 70f, 0.2f, 0.62f) * (0.6f + from.D.Shoot / 160f);
        float aimZ = (float)(Rng.NextDouble() * 2 - 1) * (1 - acc) * 8f;
        var aim = new Vector2(goal.X, aimZ * 0.9f);
        Vector2 v = (aim - BallPos).Normalized();
        float power = Mathf.Clamp(16f + hold * 12f + from.D.Shoot * 0.09f, 16f, 31f);
        BallVel = v * power;
        BallVH = 0.8f + hold * 2.2f + (float)Rng.NextDouble() * 1.2f;
        BallH = Mathf.Max(BallH, 0.12f);
        Owner = null; LastTouchTeam = from.Team; from.KickCd = 0.3f; from.KickAnim = 0.3f;
        LastKicker = from;
        Shots[from.Team]++;
        KickSound?.Invoke(1f);
    }

    public Action<float> KickSound;
    public Action<float> GoalSound;
    public Action<float> WhistleSound;
    public Action<float> TackleSound;

    public void Update(float dt, InputState input)
    {
        dt = Mathf.Min(dt, 0.05f);
        if (BannerT > 0) BannerT -= dt;
        if (SubT > 0) SubT -= dt;

        switch (St)
        {
            case MState.Kickoff:
            case MState.Restart:
                StateT -= dt;
                UpdatePlayers(dt, default, true);
                if (St == MState.Kickoff)
                {
                    var taker = Owner == null ? NearestTo(LastTouchTeam, BallPos, true) : Owner;
                    if (StateT <= 0)
                    {
                        St = MState.Playing;
                        var t = Players[LastTouchTeam * 11 + 6];
                        if (t != null) Pass(t, new Vector2(AttackDir[LastTouchTeam], 0), false, false);
                    }
                }
                else if (StateT <= 0) St = MState.Playing;
                return;
            case MState.Goal:
                StateT -= dt;
                UpdatePlayers(dt, default, true);
                if (StateT <= 0) Kickoff(1 - LastTouchTeam == 0 ? 1 : 1 - (Score[0] > Score[1] ? 0 : 1));
                return;
            case MState.HalfTime:
                StateT -= dt;
                if (StateT <= 0) { Half = 2; FlipSides(); Kickoff(1); Banner = ""; }
                return;
            case MState.FullTime:
                UpdatePlayers(dt, default, true);
                return;
        }

        // Playing
        Clock += dt;
        if (Owner != null) PossT[Owner.Team] += dt;

        UpdatePlayers(dt, input, false);
        UpdateBall(dt);
        ResolvePossession(dt);
        CheckRules();
    }

    void UpdatePlayers(float dt, InputState input, bool freeze)
    {
        foreach (var p in Players)
        {
            if (p == null) continue;
            p.KickCd = Mathf.Max(0, p.KickCd - dt);
            p.TackleCd = Mathf.Max(0, p.TackleCd - dt);
            p.KickAnim = Mathf.Max(0, p.KickAnim - dt);
            Vector2 desired = Vector2.Zero;
            bool sprint = false;

            if (freeze) { p.Vel = p.Vel.Lerp(Vector2.Zero, 1 - Mathf.Exp(-10 * dt)); p.Pos += p.Vel * dt; p.AnimPhase += dt * p.Vel.Length() * 1.4f; continue; }

            if (p == Controlled && St == MState.Playing)
            {
                desired = input.Move.LimitLength(1f);
                sprint = input.Sprint && p.Stam > 0.05f;
            }
            else
            {
                var ai = AiTarget(p, dt);
                desired = ai.Item1;
                sprint = ai.Item2;
            }

            float spd = p.Speed * (sprint ? 1.28f : 1f) * (0.72f + 0.28f * p.Stam);
            Vector2 want = desired * spd;
            float acc = p.Accel * (sprint ? 1.25f : 1f);
            p.Vel = p.Vel.MoveToward(want, acc * dt);
            p.Pos += p.Vel * dt;
            p.Pos = new Vector2(Mathf.Clamp(p.Pos.X, -HX - 6, HX + 6), Mathf.Clamp(p.Pos.Y, -HZ - 5, HZ + 5));
            if (p.Vel.Length() > 0.35f)
            {
                float target = Mathf.Atan2(p.Vel.Y, p.Vel.X);
                p.Facing = Mathf.LerpAngle(p.Facing, target, 1 - Mathf.Exp(-12 * dt));
            }
            p.AnimPhase += dt * p.Vel.Length() * 1.9f;
            if (sprint && p.Vel.Length() > 2) p.Stam = Mathf.Max(0, p.Stam - dt * 0.045f);
            else p.Stam = Mathf.Min(1, p.Stam + dt * 0.02f);
        }
    }

    (Vector2, bool) AiTarget(P p, float dt)
    {
        var ball = BallPos;
        bool teamHas = Owner != null && Owner.Team == p.Team;

        if (p.IsGK) return (GkTarget(p, dt), false);

        // who chases on this team
        P chaser = NearestTo(p.Team, ball);
        if (Owner != null && Owner.Team != p.Team && Owner.KickCd > 0.5f) chaser = NearestTo(p.Team, ball);

        if (Owner == p)
        {
            // carrier
            var goal = AttackGoal(p.Team);
            float distGoal = p.Pos.DistanceTo(goal);
            float pressure = 99f; P presser = null;
            foreach (var o in Players) if (o != null && o.Team != p.Team) { float d = o.Pos.DistanceTo(p.Pos); if (d < pressure) { pressure = d; presser = o; } }
            p.Think -= dt;
            if (p.Think <= 0)
            {
                p.Think = 0.22f;
                float shootRange = 19f + (Difficulty == 2 ? 5 : 0);
                if (distGoal < shootRange && Mathf.Abs(p.Pos.Y) < 22 && p.KickCd <= 0 && Rng.NextDouble() < 0.3)
                { Shoot(p, 0.5f); return (Vector2.Zero, false); }
                if (pressure < 3.2f && p.KickCd <= 0 && Rng.NextDouble() < 0.75)
                {
                    var dir = (goal - p.Pos).Normalized();
                    Pass(p, dir, Rng.NextDouble() < 0.3, false);
                    return (Vector2.Zero, false);
                }
            }
            // dribble toward goal, steering away from nearest opponent
            var toGoal = (goal - p.Pos).Normalized();
            if (presser != null && pressure < 5f)
            {
                var away = (p.Pos - presser.Pos).Normalized();
                toGoal = (toGoal * 1.6f + away * 0.9f).Normalized();
            }
            return (toGoal, true);
        }

        if (teamHas)
        {
            var goal = AttackGoal(p.Team);
            Vector2 support = p.Home + (ball - new Vector2(0, 0)) * 0.18f;
            // forwards push up
            if (p.D.Role == "FW") support += new Vector2(AttackDir[p.Team] * 6f, 0);
            if (p.D.Role == "MF") support += new Vector2(AttackDir[p.Team] * 3f, 0);
            if (p == chaser && Owner != null && Owner != p)
            {
                // support the carrier from behind/side
                support = Owner.Pos + new Vector2(-AttackDir[p.Team] * 8f, Math.Sign(p.Home.Y - Owner.Pos.Y) * 6f);
            }
            return ((support - p.Pos).Normalized(), p.D.Role == "FW" && p.Stam > 0.3f);
        }

        // defending
        if (p == chaser)
        {
            var toBall = ball - p.Pos;
            if (Owner != null && Owner.Team != p.Team && p.Pos.DistanceTo(Owner.Pos) < 1.35f && p.TackleCd <= 0)
            {
                p.TackleCd = 0.5f;
                TryTackle(p, Owner);
            }
            return (toBall.Normalized(), true);
        }

        Vector2 mark = p.Home + (ball - new Vector2(0, 0)) * 0.28f;
        // mark the closest opponent to my zone
        P nearestOpp = null; float bd = 9f;
        foreach (var o in Players)
        {
            if (o == null || o.Team == p.Team || o.IsGK) continue;
            float d = o.Pos.DistanceTo(p.Home);
            if (d < bd) { bd = d; nearestOpp = o; }
        }
        if (nearestOpp != null) mark = nearestOpp.Pos + (OwnGoal(p.Team) - nearestOpp.Pos).Normalized() * 2.2f;
        var mv = (mark - p.Pos);
        return (mv.Length() > 1.2f ? mv.Normalized() : Vector2.Zero, mv.Length() > 8f);
    }

    Vector2 GkTarget(P gk, float dt)
    {
        var own = OwnGoal(gk.Team);
        float lineX = own.X - Mathf.Sign(own.X) * 1.2f;
        // rush out if the ball is in the box and close
        bool inBox = Mathf.Sign(BallPos.X - own.X) == -Mathf.Sign(own.X) || Mathf.Abs(BallPos.X - own.X) < BOXR;
        float distBall = gk.Pos.DistanceTo(BallPos);
        bool ballComing = (BallVel.Length() > 4) && (BallPos.X - own.X) * Mathf.Sign(-own.X) > -BOXR;
        Vector2 target;
        if (inBox && Mathf.Abs(BallPos.Y) < BOXZ && distBall < 12f && Owner != null && Owner.Team != gk.Team)
            target = BallPos + (own - BallPos).Normalized() * 0.6f;
        else if (inBox && Mathf.Abs(BallPos.Y) < BOXZ)
            target = new Vector2(lineX + (BallPos.X - lineX) * 0.35f, Mathf.Clamp(BallPos.Y * 0.45f, -GOALW + 1f, GOALW - 1f));
        else
            target = new Vector2(lineX, Mathf.Clamp(BallPos.Y * 0.22f, -GOALW + 1f, GOALW - 1f));

        if (distBall < 3.1f && BallH < 2.8f && gk.KickCd <= 0 && Owner != gk)
        {
            // save / claim
            if (Owner != null && Owner.Team != gk.Team) { Owner = gk; gk.KickCd = 0.9f; LastTouchTeam = gk.Team; TackleSound?.Invoke(0.8f); }
            else if (Owner == null) { Owner = gk; gk.KickCd = 0.9f; LastTouchTeam = gk.Team; }
        }
        if (gk.KickCd > 0.5f)
        {
            // holding the ball: move to the edge of the box then distribute
            var spot = new Vector2(own.X - Mathf.Sign(own.X) * 5f, 0);
            if (gk.KickCd < 0.55f && Owner == gk)
            {
                Owner = null;
                var dir = new Vector2(AttackDir[gk.Team], (float)(Rng.NextDouble() * 0.6 - 0.3));
                BallVel = dir.Normalized() * 22f; BallVH = 6f; BallH = 0.4f;
                LastTouchTeam = gk.Team; LastKicker = gk; KickSound?.Invoke(0.9f);
            }
            return (spot - gk.Pos).Normalized();
        }
        return (target - gk.Pos).Length() > 0.25f ? (target - gk.Pos).Normalized() : Vector2.Zero;
    }

    void TryTackle(P tackler, P carrier)
    {
        float diff = tackler.D.Def - (carrier.D.Pace + carrier.D.Phys) * 0.5f;
        float chance = Mathf.Clamp(0.42f + diff / 120f, 0.12f, 0.75f);
        if (Rng.NextDouble() < chance)
        {
            TackleSound?.Invoke(1f);
            if (Rng.NextDouble() < 0.18)
            {
                // foul
                Foul(carrier, tackler);
                return;
            }
            GiveBall(tackler);
            BallVel = (carrier.Pos - tackler.Pos).Normalized() * 3f;
        }
        else
        {
            BallVel = (tackler.Pos - carrier.Pos).Normalized() * 4f + new Vector2((float)Rng.NextDouble() * 2 - 1, (float)Rng.NextDouble() * 2 - 1);
            Owner = null; LastTouchTeam = carrier.Team; LastKicker = carrier;
            if (Rng.NextDouble() < 0.25f) Foul(carrier, tackler);
        }
    }

    void Foul(P victim, P offender)
    {
        Banner = "خطأ"; BannerT = 1.4f;
        WhistleSound?.Invoke(0.7f);
        var spot = victim.Pos;
        bool inBox = Mathf.Abs(spot.X - OwnGoal(offender.Team).X) < BOXR && Mathf.Abs(spot.Y) < BOXZ;
        BallPos = inBox ? new Vector2(OwnGoal(offender.Team).X - Mathf.Sign(OwnGoal(offender.Team).X) * 11f, 0) : spot;
        BallVel = Vector2.Zero; BallVH = 0; BallH = 0.11f; Owner = null;
        LastTouchTeam = victim.Team;
        St = MState.Restart; StateT = 1.3f;
        SubText = inBox ? "ضربة جزاء" : "ضربة حرة";
        SubT = 2.2f;
        // give it to the victim's team quickly
        var taker = NearestTo(victim.Team, BallPos);
        taker.Pos = BallPos + new Vector2(-AttackDir[victim.Team] * 0.8f, 0);
    }

    void UpdateBall(float dt)
    {
        if (Owner != null)
        {
            var ahead = Owner.Pos + Owner.Dir * 0.5f;
            BallPos = BallPos.Lerp(ahead, 1 - Mathf.Exp(-20 * dt));
            BallH = Mathf.Lerp(BallH, 0.11f, 1 - Mathf.Exp(-12 * dt));
            BallVH = 0;
            BallVel = Owner.Vel;
            Spin += Owner.Vel.Length() * dt * 2.4f;
            return;
        }
        BallPos += BallVel * dt;
        BallH += BallVH * dt;
        if (BallH > 0.11f) BallVH -= 9.81f * dt;
        if (BallH <= 0.11f)
        {
            BallH = 0.11f;
            if (BallVH < -1.2f) { BallVH = -BallVH * 0.5f; KickSound?.Invoke(0.2f); }
            else BallVH = 0;
            BallVel *= Mathf.Exp(-0.9f * dt);
        }
        else BallVel *= Mathf.Exp(-0.12f * dt);
        if (BallVel.Length() > 0.05f) Spin += BallVel.Length() * dt * 1.6f;
        if (BallVel.Length() < 0.15f) BallVel = Vector2.Zero;
    }

    void ResolvePossession(float dt)
    {
        if (Owner != null)
        {
            if (BallH > 2.2f) { Owner = null; return; }
            return;
        }
        P best = null; float bd = 1.25f;
        foreach (var p in Players)
        {
            if (p == null || p.KickCd > 0) continue;
            if (p.IsGK && p.KickCd > 0) continue;
            float d = p.Pos.DistanceTo(BallPos);
            if (BallH < 1.9f && d < bd) { bd = d; best = p; }
        }
        if (best != null) GiveBall(best);
    }

    void CheckRules()
    {
        if (St != MState.Playing) return;
        // goal lines
        if (BallPos.X > HX || BallPos.X < -HX)
        {
            int side = BallPos.X > HX ? 1 : -1;      // +X goal is defended by team whose AttackDir is -1
            int defending = AttackDir[0] == 1 ? 1 : 0;
            if (side > 0) defending = AttackDir[1] == -1 ? 1 : 0; else defending = AttackDir[1] == 1 ? 1 : 0;
            if (Mathf.Abs(BallPos.Y) < GOALW && BallH < GOALH)
            {
                ScoreGoal(1 - defending);
                return;
            }
            // goal kick or corner
            bool attackerLast = LastTouchTeam != defending;
            if (attackerLast)
            {
                BallPos = new Vector2(Mathf.Sign(BallPos.X) * (HX - 0.6f), Mathf.Sign(BallPos.Y) * (HZ - 0.6f));
                LastTouchTeam = 1 - defending;
                SubText = "ركنية"; SubT = 2f;
            }
            else
            {
                BallPos = new Vector2(Mathf.Sign(BallPos.X) * (HX - 5.5f), 0);
                LastTouchTeam = defending;
                SubText = "ضربة مرمى"; SubT = 2f;
            }
            BallVel = Vector2.Zero; BallVH = 0; BallH = 0.11f; Owner = null;
            St = MState.Restart; StateT = 1.4f;
            return;
        }
        if (Mathf.Abs(BallPos.Y) > HZ)
        {
            int throwTeam = 1 - LastTouchTeam;
            BallPos = new Vector2(Mathf.Clamp(BallPos.X, -HX + 1, HX - 1), Mathf.Sign(BallPos.Y) * (HZ - 0.4f));
            BallVel = Vector2.Zero; BallVH = 0; BallH = 0.11f; Owner = null;
            LastTouchTeam = throwTeam;
            SubText = "رمية تماس"; SubT = 2f;
            St = MState.Restart; StateT = 1.2f;
            var taker = NearestTo(throwTeam, BallPos);
            taker.Pos = BallPos + new Vector2(0, -Mathf.Sign(BallPos.Y) * 0.7f);
            return;
        }
        if (Clock >= HalfLen && Half == 1)
        {
            Half = 2; FlipSides();
            Banner = "نهاية الشوط الأول"; BannerT = 2.4f;
            St = MState.HalfTime; StateT = 2.4f;
            WhistleSound?.Invoke(1f);
            return;
        }
        if (Clock >= MatchLen)
        {
            St = MState.FullTime;
            Banner = "نهاية المباراة"; BannerT = 5f;
            WhistleSound?.Invoke(1f);
        }
    }

    void ScoreGoal(int team)
    {
        Score[team]++;
        var scorer = Owner ?? LastKicker ?? NearestTo(team, BallPos, true);
        string name = scorer?.D.Name ?? "لاعب";
        Goals.Add((Clock, team, name));
        OnTarget[team]++;
        Banner = "هدف!"; BannerT = 3f;
        SubText = name; SubT = 3f;
        GoalSound?.Invoke(1f);
        St = MState.Goal; StateT = 3.2f;
        BallVel = Vector2.Zero; BallVH = 0;
        LastTouchTeam = team;
        // remember who conceded for the kickoff
        LastScorerTeam = team;
    }

    public int LastScorerTeam = -1;

    public void UserPass(bool through, bool lob)
    {
        if (Owner != null && Owner.Team == UserTeam && Owner.KickCd <= 0.02f)
            Pass(Owner, Controlled.Dir, through, lob);
        else if (Controlled != null && Owner == null && Controlled.Pos.DistanceTo(BallPos) < 2.2f)
            Pass(Controlled, Controlled.Dir, through, lob);
    }

    public void UserShoot(float hold)
    {
        if (Owner != null && Owner.Team == UserTeam && Owner.KickCd <= 0.02f) Shoot(Owner, hold);
        else if (Controlled != null && Owner == null && Controlled.Pos.DistanceTo(BallPos) < 2.4f) Shoot(Controlled, hold);
    }

    public void UserSwitch()
    {
        var n = NearestTo(UserTeam, BallPos);
        if (n != null) Controlled = n;
    }

    public void UserTackle()
    {
        if (Controlled == null) return;
        if (Owner != null && Owner.Team != UserTeam && Controlled.Pos.DistanceTo(Owner.Pos) < 2.0f && Controlled.TackleCd <= 0)
        {
            Controlled.TackleCd = 0.6f;
            TryTackle(Controlled, Owner);
        }
        else
        {
            // slide toward the ball
            Controlled.Vel = (BallPos - Controlled.Pos).Normalized() * Controlled.Speed * 1.4f;
            Controlled.TackleCd = 0.7f;
        }
    }

    public void AutoControlUpdate()
    {
        if (Owner != null && Owner.Team == UserTeam) { Controlled = Owner; return; }
        if (Controlled == null || (Owner != null && Owner.Team != UserTeam && Controlled.Pos.DistanceTo(BallPos) > 12f))
        {
            var n = NearestTo(UserTeam, BallPos);
            if (n != null && (Controlled == null || Controlled.Pos.DistanceTo(BallPos) > n.Pos.DistanceTo(BallPos) + 4f)) Controlled = n;
        }
    }

    public float PossessionPct(int team)
    {
        float a = PossT[0], b = PossT[1];
        if (a + b < 0.5f) return 50;
        return 100f * (team == 0 ? a : b) / (a + b);
    }
}
