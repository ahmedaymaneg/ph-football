using Godot;
using System;
using System.Collections.Generic;

namespace PHF;

public class MatchView
{
    public Node3D Root;
    public Camera3D Cam;
    PlayerRig[] rigs = new PlayerRig[22];
    MeshInstance3D ballMesh;
    Engine E;
    Vector3 camPos, camLook;
    TeamInfo[] teams;
    bool highQuality = true;

    public void Build(Node3D parent, Engine engine, TeamInfo[] teamInfos, bool hq)
    {
        E = engine; teams = teamInfos; highQuality = hq;
        Root = new Node3D { Name = "MatchView" };
        parent.AddChild(Root);
        Stadium.Build(Root, hq);

        var ballMat = new StandardMaterial3D
        {
            AlbedoTexture = Stadium.BallTexture(),
            Roughness = 0.45f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel,
        };
        ballMesh = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.115f, Height = 0.23f, RadialSegments = 14, Rings = 8 },
            MaterialOverride = ballMat,
        };
        Root.AddChild(ballMesh);

        for (int t = 0; t < 2; t++)
            for (int i = 0; i < 11; i++)
            {
                var p = E.Players[t * 11 + i];
                var rig = new PlayerRig();
                rig.Build(Root, teams[t], p.D, p.IsGK, !hq);
                rigs[t * 11 + i] = rig;
            }

        Cam = new Camera3D { Fov = 42f, Near = 0.2f, Far = 400f, Current = true };
        Root.AddChild(Cam);
        var ball = new Vector3(E.BallPos.X, 0, E.BallPos.Y);
        camPos = ball + new Vector3(0, 26f, 34f);
        camLook = ball;
        Cam.Position = camPos;
        Cam.LookAt(camLook, Vector3.Up);
    }

    public void Update(float dt, bool paused)
    {
        for (int i = 0; i < 22; i++)
        {
            var p = E.Players[i];
            var rig = rigs[i];
            if (rig == null) continue;
            rig.Root.Position = new Vector3(p.Pos.X, 0, p.Pos.Y);
            bool diving = p.IsGK && p.KickCd > 0.55f && p.KickCd < 0.9f;
            rig.Animate(dt, p.Vel.Length(), p.Facing, p.KickAnim, p.IsGK, diving);
            rig.SetSelected(p == E.Controlled && p.Team == E.UserTeam);
        }

        ballMesh.Position = new Vector3(E.BallPos.X, E.BallH, E.BallPos.Y);
        float spd = E.BallVel.Length();
        if (spd > 0.05f)
        {
            var axis = new Vector3(0, 1, 0).Cross(new Vector3(E.BallVel.X, 0, E.BallVel.Y)).Normalized();
            ballMesh.Rotate(axis, spd * dt / 0.115f * 0.5f);
        }

        var ballPos = new Vector3(E.BallPos.X, 0, E.BallPos.Y);
        if (E.St == MState.Goal)
        {
            var scorer = E.Players[Mathf.Max(0, E.LastScorerTeam) * 11 + 9];
            var target = new Vector3(scorer.Pos.X, 1f, scorer.Pos.Y);
            var want = target + new Vector3(0, 6f, 12f);
            camPos = camPos.Lerp(want, 1 - Mathf.Exp(-2.5f * dt));
            camLook = camLook.Lerp(target, 1 - Mathf.Exp(-3f * dt));
        }
        else
        {
            float cx = Mathf.Clamp(ballPos.X * 0.85f, -30f, 30f);
            var want = new Vector3(cx, 25f, 36f);
            var look = new Vector3(cx, 0.6f, Mathf.Clamp(ballPos.Z * 0.35f, -12f, 12f));
            camPos = camPos.Lerp(want, 1 - Mathf.Exp(-2.2f * dt));
            camLook = camLook.Lerp(look, 1 - Mathf.Exp(-4.5f * dt));
        }
        Cam.Position = camPos;
        Cam.LookAt(camLook, Vector3.Up);
    }

    public void SetVisible(bool v) { Root.Visible = v; }
}
