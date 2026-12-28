using Godot;
using System;

namespace PHF;

// Procedural 3D footballer built from primitives, animated in code.
public class PlayerRig
{
    public Node3D Root;
    Node3D body, armL, armR, legL, legR, head;
    MeshInstance3D ring;
    float phase;

    static CapsuleMesh torsoMesh, armMesh, legMesh, thighMesh;
    static SphereMesh headMesh, hairMesh, handMesh;
    static BoxMesh bootMesh, shortsMesh;
    static CylinderMesh shadowMesh;

    static void EnsureMeshes()
    {
        if (torsoMesh != null) return;
        torsoMesh = new CapsuleMesh { Radius = 0.19f, Height = 0.62f, RadialSegments = 10, Rings = 3 };
        armMesh = new CapsuleMesh { Radius = 0.055f, Height = 0.55f, RadialSegments = 6, Rings = 2 };
        legMesh = new CapsuleMesh { Radius = 0.075f, Height = 0.78f, RadialSegments = 6, Rings = 2 };
        thighMesh = new CapsuleMesh { Radius = 0.085f, Height = 0.44f, RadialSegments = 6, Rings = 2 };
        headMesh = new SphereMesh { Radius = 0.115f, Height = 0.23f, RadialSegments = 10, Rings = 6 };
        hairMesh = new SphereMesh { Radius = 0.118f, Height = 0.2f, RadialSegments = 8, Rings = 4 };
        handMesh = new SphereMesh { Radius = 0.05f, Height = 0.1f, RadialSegments = 6, Rings = 3 };
        bootMesh = new BoxMesh { Size = new Vector3(0.16f, 0.07f, 0.1f) };
        shortsMesh = new BoxMesh { Size = new Vector3(0.3f, 0.22f, 0.24f) };
        shadowMesh = new CylinderMesh { TopRadius = 0.42f, BottomRadius = 0.42f, Height = 0.012f, RadialSegments = 14 };
    }

    static StandardMaterial3D Mat(Color c, float rough = 0.85f, bool unshaded = false)
    {
        return new StandardMaterial3D
        {
            AlbedoColor = c,
            Roughness = rough,
            Metallic = 0f,
            ShadingMode = unshaded ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel,
        };
    }

    static MeshInstance3D Mesh(Mesh m, Material mat, Node3D parent, Vector3 pos, Vector3? scale = null)
    {
        var mi = new MeshInstance3D { Mesh = m, MaterialOverride = mat, Position = pos };
        if (scale.HasValue) mi.Scale = scale.Value;
        parent.AddChild(mi);
        return mi;
    }

    public void Build(Node3D parent, TeamInfo team, PlayerData data, bool isGk, bool lowQuality)
    {
        EnsureMeshes();
        var skinTones = new[] { new Color("#c98d63"), new Color("#8a5a3b"), new Color("#e0b48c"), new Color("#6b4229") };
        var skin = skinTones[Math.Abs(data.Name.GetHashCode()) % skinTones.Length];
        var hair = new Color("#1a1512");
        var shirt = isGk ? team.Gk : team.Shirt;
        var shorts = isGk ? team.Gk.Darkened(0.25f) : team.Shorts;
        var socks = isGk ? team.Gk.Darkened(0.35f) : team.Socks;

        var shirtMat = Mat(shirt);
        var shortsMat = Mat(shorts);
        var socksMat = Mat(socks);
        var skinMat = Mat(skin, 0.9f);
        var hairMat = Mat(hair, 1f);
        var bootMat = Mat(new Color("#141414"), 0.7f);
        var gloveMat = Mat(isGk ? new Color("#f5b81c") : skin, 0.8f);

        Root = new Node3D { Name = "P" + data.Number };
        parent.AddChild(Root);

        body = new Node3D();
        Root.AddChild(body);

        // shadow
        if (!lowQuality)
        {
            var sh = Mesh(shadowMesh, Mat(new Color(0, 0, 0, 0.35f), 1f, true), Root, new Vector3(0, 0.02f, 0));
            var m = (StandardMaterial3D)sh.MaterialOverride;
            m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
            m.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
            sh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }

        // legs (pivot at hip)
        legL = new Node3D { Position = new Vector3(0, 0.86f, -0.1f) };
        legR = new Node3D { Position = new Vector3(0, 0.86f, 0.1f) };
        body.AddChild(legL); body.AddChild(legR);
        foreach (var (leg, isLeft) in new[] { (legL, true), (legR, false) })
        {
            Mesh(thighMesh, socksMat, leg, new Vector3(0, -0.24f, 0));
            Mesh(legMesh, skinMat, leg, new Vector3(0, -0.62f, 0));
            Mesh(bootMesh, bootMat, leg, new Vector3(0.05f, -0.82f, 0));
        }

        // shorts + torso
        Mesh(shortsMesh, shortsMat, body, new Vector3(0, 0.95f, 0));
        Mesh(torsoMesh, shirtMat, body, new Vector3(0, 1.24f, 0), new Vector3(1.25f, 1f, 1.15f));
        // shoulder caps
        Mesh(handMesh, shirtMat, body, new Vector3(0, 1.5f, -0.23f), new Vector3(1.5f, 1.2f, 1.5f));
        Mesh(handMesh, shirtMat, body, new Vector3(0, 1.5f, 0.23f), new Vector3(1.5f, 1.2f, 1.5f));

        // arms
        armL = new Node3D { Position = new Vector3(0, 1.46f, -0.26f) };
        armR = new Node3D { Position = new Vector3(0, 1.46f, 0.26f) };
        body.AddChild(armL); body.AddChild(armR);
        foreach (var arm in new[] { armL, armR })
        {
            Mesh(armMesh, shirtMat, arm, new Vector3(0, -0.2f, 0));
            Mesh(armMesh, skinMat, arm, new Vector3(0, -0.42f, 0), new Vector3(0.85f, 0.55f, 0.85f));
            Mesh(handMesh, gloveMat, arm, new Vector3(0, -0.56f, 0));
        }

        // head
        head = new Node3D { Position = new Vector3(0, 1.63f, 0) };
        body.AddChild(head);
        Mesh(headMesh, skinMat, head, Vector3.Zero);
        Mesh(hairMesh, hairMat, head, new Vector3(-0.03f, 0.03f, 0), new Vector3(1f, 0.85f, 1f));
        // simple face marker: eyes
        Mesh(handMesh, Mat(new Color("#101010"), 0.6f), head, new Vector3(0.1f, 0.0f, -0.045f), new Vector3(0.28f, 0.28f, 0.28f));
        Mesh(handMesh, Mat(new Color("#101010"), 0.6f), head, new Vector3(0.1f, 0.0f, 0.045f), new Vector3(0.28f, 0.28f, 0.28f));

        // selection ring
        ring = new MeshInstance3D { Mesh = shadowMesh, Position = new Vector3(0, 0.03f, 0), Visible = false };
        var rm = Mat(new Color("#f5e14a"), 1f, true);
        rm.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        rm.AlbedoColor = new Color(1f, 0.92f, 0.3f, 0.85f);
        ring.MaterialOverride = rm;
        ring.Scale = new Vector3(1.35f, 1f, 1.35f);
        ring.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Root.AddChild(ring);
    }

    public void SetSelected(bool on) { if (ring != null) ring.Visible = on; }

    // speed in m/s, facing in radians (pitch plane), kick animation timer 0..1
    public void Animate(float dt, float speed, float facing, float kickAnim, bool isGk, bool diving, float lean = 0)
    {
        Root.Rotation = new Vector3(0, -facing, 0);
        float run = Mathf.Clamp(speed / 6.5f, 0f, 1.4f);
        phase += dt * (4.5f + speed * 1.9f);

        if (isGk && diving)
        {
            Root.Rotation = new Vector3(0, -facing, Mathf.Lerp(0, 1.1f, Mathf.Clamp(diving ? 1 : 0, 0, 1)));
            return;
        }

        float swing = Mathf.Sin(phase) * (0.15f + run * 0.75f);
        float armSwing = Mathf.Sin(phase + Mathf.Pi) * (0.1f + run * 0.55f);

        if (kickAnim > 0.01f)
        {
            float k = 1f - kickAnim;             // 0 -> 1 over the kick
            float kick = Mathf.Sin(k * Mathf.Pi) * 1.5f;
            legR.Rotation = new Vector3(-kick, 0, 0);
            legL.Rotation = new Vector3(kick * 0.15f, 0, 0);
            armL.Rotation = new Vector3(kick * 0.5f, 0, 0);
            armR.Rotation = new Vector3(-kick * 0.5f, 0, 0);
        }
        else if (isGk)
        {
            legL.Rotation = new Vector3(-0.25f + swing * 0.4f, 0, 0);
            legR.Rotation = new Vector3(-0.25f - swing * 0.4f, 0, 0);
            armL.Rotation = new Vector3(0, 0, -0.9f);
            armR.Rotation = new Vector3(0, 0, 0.9f);
        }
        else
        {
            legL.Rotation = new Vector3(swing, 0, 0);
            legR.Rotation = new Vector3(-swing, 0, 0);
            armL.Rotation = new Vector3(armSwing, 0, -0.12f - run * 0.1f);
            armR.Rotation = new Vector3(-armSwing, 0, 0.12f + run * 0.1f);
        }
        body.Position = new Vector3(0, Mathf.Abs(Mathf.Sin(phase)) * 0.035f * run, 0);
        body.Rotation = new Vector3(0, 0, -lean * 0.25f - run * 0.06f);
    }

    public void SetVisible(bool v) { if (Root != null) Root.Visible = v; }
}
