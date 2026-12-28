using Godot;
using System;

namespace PHF;

// Builds the pitch, goals, stands and lighting from code.
public static class Stadium
{
    public const float HX = Engine.HX, HZ = Engine.HZ, GOALW = Engine.GOALW, GOALH = Engine.GOALH;

    public static ImageTexture PitchTexture()
    {
        int W = 1050, H = 680; // 10 px per metre
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgb8);
        var rnd = new Random(7);
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int stripe = (x / 52) % 2;
                float baseG = stripe == 0 ? 0.30f : 0.26f;
                float n = (float)(rnd.NextDouble() - 0.5) * 0.05f;
                var c = new Color(baseG * 0.42f + n * 0.3f, baseG + n, baseG * 0.34f + n * 0.2f);
                img.SetPixel(x, y, c);
            }
        }
        Color line = new Color(0.95f, 0.96f, 0.95f);
        void Rect(float x0, float z0, float x1, float z1, int th)
        {
            int px0 = (int)((x0 + HX) * 10), px1 = (int)((x1 + HX) * 10);
            int py0 = (int)((z0 + HZ) * 10), py1 = (int)((z1 + HZ) * 10);
            for (int t = 0; t < th; t++)
            {
                for (int x = px0; x <= px1; x++)
                {
                    Set(img, x, py0 + t, line); Set(img, x, py1 - t, line);
                }
                for (int y = py0; y <= py1; y++)
                {
                    Set(img, px0 + t, y, line); Set(img, px1 - t, y, line);
                }
            }
        }
        void Circle(float cx, float cz, float r, int th)
        {
            for (int a = 0; a < 720; a++)
            {
                float ang = a * Mathf.Pi / 360f;
                for (int t = 0; t < th; t++)
                {
                    float rr = r + t * 0.1f;
                    Set(img, (int)((cx + Mathf.Cos(ang) * rr + HX) * 10), (int)((cz + Mathf.Sin(ang) * rr + HZ) * 10), line);
                }
            }
        }
        // boundary
        Rect(-HX, -HZ, HX, HZ, 2);
        // halfway line
        Rect(-0.1f, -HZ, 0.1f, HZ, 2);
        Circle(0, 0, 9.15f, 2);
        Set(img, (int)(HX * 10), (int)(HZ * 10), line);
        for (int t = -3; t <= 3; t++) { Set(img, (int)(HX * 10), (int)(HZ * 10) + t, line); }
        // penalty + goal areas both ends
        foreach (int s in new[] { -1, 1 })
        {
            Rect(s * HX, -20.16f, s * (HX - 16.5f), 20.16f, 2);
            Rect(s * HX, -9.16f, s * (HX - 5.5f), 9.16f, 2);
            // penalty spot
            int sx = (int)((s * (HX - 11f) + HX) * 10), sz = (int)(HZ * 10);
            for (int dx = -3; dx <= 3; dx++) for (int dy = -3; dy <= 3; dy++) if (dx * dx + dy * dy <= 9) Set(img, sx + dx, sz + dy, line);
        }
        // corner arcs
        foreach (var (sx, sz) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) })
            for (int a = 0; a < 180; a++)
            {
                float ang = a * Mathf.Pi / 180f;
                Set(img, (int)((sx * HX + Mathf.Cos(ang) * sx * 1.0f + HX) * 10), (int)((sz * HZ + Mathf.Sin(ang) * sz * 1.0f + HZ) * 10), line);
            }
        return ImageTexture.CreateFromImage(img);
    }

    static void Set(Image img, int x, int y, Color c)
    {
        if (x < 0 || y < 0 || x >= img.GetWidth() || y >= img.GetHeight()) return;
        img.SetPixel(x, y, c);
    }

    public static ImageTexture CrowdTexture()
    {
        int W = 256, H = 128;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgb8);
        var rnd = new Random(11);
        var pal = new[] { new Color("#e4312b"), new Color("#0f8a4a"), new Color("#f2f2f2"), new Color("#1d1d1f"), new Color("#f5b81c"), new Color("#3a6fd8") };
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                img.SetPixel(x, y, new Color(0.07f, 0.07f, 0.09f));
        for (int i = 0; i < 2600; i++)
        {
            int x = rnd.Next(W), y = rnd.Next(H);
            var c = pal[rnd.Next(pal.Length)].Darkened((float)rnd.NextDouble() * 0.35f);
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                if (x + dx >= 0 && x + dx < W && y + dy >= 0 && y + dy < H) img.SetPixel(x + dx, y + dy, c);
        }
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture NetTexture()
    {
        int W = 64, H = 64;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                img.SetPixel(x, y, (x % 8 == 0 || y % 8 == 0) ? new Color(1, 1, 1, 0.55f) : new Color(1, 1, 1, 0f));
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture BallTexture()
    {
        int S = 128;
        var img = Image.CreateEmpty(S, S, false, Image.Format.Rgb8);
        var rnd = new Random(3);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) img.SetPixel(x, y, new Color(0.97f, 0.97f, 0.97f));
        for (int i = 0; i < 9; i++)
        {
            int cx = rnd.Next(S), cy = rnd.Next(S), r = 8 + rnd.Next(7);
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    if (x * x + y * y > r * r) continue;
                    int px = (cx + x + S) % S, py = (cy + y + S) % S;
                    img.SetPixel(px, py, new Color(0.08f, 0.08f, 0.1f));
                }
        }
        return ImageTexture.CreateFromImage(img);
    }

    static StandardMaterial3D Mat(Color c, float rough = 0.9f, bool unshaded = false)
        => new StandardMaterial3D { AlbedoColor = c, Roughness = rough, ShadingMode = unshaded ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel };

    public static Node3D Build(Node3D parent, bool highQuality)
    {
        var root = new Node3D { Name = "Stadium" };
        parent.AddChild(root);

        // pitch
        var pitch = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(HX * 2, HZ * 2), SubdivideWidth = 1, SubdivideDepth = 1 },
            Position = Vector3.Zero,
        };
        var pm = new StandardMaterial3D
        {
            AlbedoTexture = PitchTexture(),
            Roughness = 0.95f,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel,
        };
        pitch.MaterialOverride = pm;
        pitch.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        root.AddChild(pitch);

        // surrounding grass apron
        var apron = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(150, 110) },
            Position = new Vector3(0, -0.02f, 0),
            MaterialOverride = Mat(new Color("#14421f"), 1f),
        };
        apron.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        root.AddChild(apron);

        // goals + nets
        foreach (int s in new[] { -1, 1 })
        {
            var goal = new Node3D { Position = new Vector3(s * HX, 0, 0) };
            root.AddChild(goal);
            var white = Mat(new Color("#f4f6f8"), 0.4f);
            foreach (int zs in new[] { -1, 1 })
            {
                var post = new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.06f, Height = GOALH, RadialSegments = 8 },
                    Position = new Vector3(0, GOALH / 2, zs * GOALW),
                    MaterialOverride = white,
                };
                goal.AddChild(post);
            }
            var bar = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.06f, Height = GOALW * 2, RadialSegments = 8 },
                Position = new Vector3(0, GOALH, 0),
                Rotation = new Vector3(Mathf.Pi / 2, 0, 0),
                MaterialOverride = white,
            };
            goal.AddChild(bar);

            var netMat = new StandardMaterial3D
            {
                AlbedoTexture = NetTexture(),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                AlbedoColor = new Color(1, 1, 1, 0.9f),
            };
            float depth = 1.9f;
            var back = new MeshInstance3D
            {
                Mesh = new QuadMesh { Size = new Vector2(GOALW * 2, GOALH) },
                Position = new Vector3(s * depth, GOALH / 2, 0),
                Rotation = new Vector3(0, Mathf.Pi / 2, 0),
                MaterialOverride = netMat,
            };
            goal.AddChild(back);
            foreach (int zs in new[] { -1, 1 })
            {
                var side = new MeshInstance3D
                {
                    Mesh = new QuadMesh { Size = new Vector2(depth, GOALH) },
                    Position = new Vector3(s * depth / 2, GOALH / 2, zs * GOALW),
                    MaterialOverride = netMat,
                };
                goal.AddChild(side);
            }
            var top = new MeshInstance3D
            {
                Mesh = new QuadMesh { Size = new Vector2(depth, GOALW * 2) },
                Position = new Vector3(s * depth / 2, GOALH, 0),
                Rotation = new Vector3(Mathf.Pi / 2, 0, 0),
                MaterialOverride = netMat,
            };
            goal.AddChild(top);
        }

        // advertising boards
        var boardMat = Mat(new Color("#0d1b12"), 0.8f);
        var accentMat = Mat(new Color("#e4312b"), 0.7f);
        var greenMat = Mat(new Color("#0f8a4a"), 0.7f);
        foreach (var (pos, size, rot) in new[]
        {
            (new Vector3(0, 0.45f, HZ + 3.2f), new Vector3(120, 0.9f, 0.35f), Vector3.Zero),
            (new Vector3(0, 0.45f, -HZ - 3.2f), new Vector3(120, 0.9f, 0.35f), Vector3.Zero),
            (new Vector3(HX + 6.5f, 0.45f, 0), new Vector3(0.35f, 0.9f, 78), Vector3.Zero),
            (new Vector3(-HX - 6.5f, 0.45f, 0), new Vector3(0.35f, 0.9f, 78), Vector3.Zero),
        })
        {
            var b = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, Position = pos, MaterialOverride = boardMat };
            root.AddChild(b);
        }
        // coloured stripes on the boards
        for (int i = 0; i < 12; i++)
        {
            var s = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(6, 0.5f, 0.4f) },
                Position = new Vector3(-55 + i * 10, 0.5f, HZ + 3.25f),
                MaterialOverride = i % 3 == 0 ? accentMat : (i % 3 == 1 ? greenMat : Mat(new Color("#f2f2f2"), 0.7f)),
            };
            root.AddChild(s);
        }

        // stands
        var crowd = CrowdTexture();
        var standMat = new StandardMaterial3D
        {
            AlbedoTexture = crowd,
            AlbedoColor = new Color(0.9f, 0.9f, 0.9f),
            Roughness = 1f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel,
            Uv1Scale = new Vector3(4, 1, 1),
        };
        var concrete = Mat(new Color("#20242b"), 0.95f);
        void Stand(Vector3 pos, Vector3 size, float rotY)
        {
            var holder = new Node3D { Position = pos, Rotation = new Vector3(0, rotY, 0) };
            root.AddChild(holder);
            var back = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = standMat, Position = new Vector3(0, size.Y / 2, 0) };
            holder.AddChild(back);
            var roof = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(size.X, 0.5f, size.Z + 3f) }, Position = new Vector3(0, size.Y + 1.5f, -1f), MaterialOverride = concrete };
            holder.AddChild(roof);
            // sloped front
            var slope = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(size.X, 0.4f, 8f) },
                Position = new Vector3(0, 2.2f, size.Z / 2 + 3.6f),
                Rotation = new Vector3(-0.32f, 0, 0),
                MaterialOverride = concrete,
            };
            holder.AddChild(slope);
        }
        float standH = 13f;
        Stand(new Vector3(0, 0, HZ + 14f), new Vector3(124, standH, 3f), 0);
        Stand(new Vector3(0, 0, -HZ - 14f), new Vector3(124, standH, 3f), 0);
        Stand(new Vector3(HX + 15f, 0, 0), new Vector3(80, standH - 2f, 3f), Mathf.Pi / 2);
        Stand(new Vector3(-HX - 15f, 0, 0), new Vector3(80, standH - 2f, 3f), Mathf.Pi / 2);

        // floodlights
        foreach (var (x, z) in new[] { (HX + 20f, HZ + 22f), (HX + 20f, -HZ - 22f), (-HX - 20f, HZ + 22f), (-HX - 20f, -HZ - 22f) })
        {
            var pole = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.3f, BottomRadius = 0.45f, Height = 26f, RadialSegments = 8 },
                Position = new Vector3(x, 13, z),
                MaterialOverride = Mat(new Color("#33383f"), 0.8f),
            };
            root.AddChild(pole);
            var lamp = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(6, 2.2f, 0.6f) },
                Position = new Vector3(x, 26, z),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(1, 0.98f, 0.85f),
                    EmissionEnabled = true,
                    Emission = new Color(1f, 0.97f, 0.85f),
                    EmissionEnergyMultiplier = 2.2f,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            };
            root.AddChild(lamp);
        }

        // lighting
        var sun = new DirectionalLight3D
        {
            Rotation = new Vector3(-0.95f, 0.6f, 0),
            LightEnergy = 1.15f,
            LightColor = new Color(1f, 0.97f, 0.92f),
            ShadowEnabled = highQuality,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits,
            DirectionalShadowMaxDistance = 90f,
        };
        root.AddChild(sun);

        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color("#0a1220"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.55f, 0.6f, 0.72f),
            AmbientLightEnergy = 0.9f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        var we = new WorldEnvironment { Environment = env };
        root.AddChild(we);

        return root;
    }
}
