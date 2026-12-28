using Godot;
using System;

namespace PHF;

// Procedurally generated sound effects (no external audio assets).
public class Sfx
{
    AudioStreamPlayer kick, whistle, goal, tackle, ui, crowd;
    bool enabled = true;

    static AudioStreamWav Make(float[] samples, int rate = 22050)
    {
        var bytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            short s = (short)Mathf.Clamp(samples[i] * 32000f, -32000, 32000);
            bytes[i * 2] = (byte)(s & 0xff);
            bytes[i * 2 + 1] = (byte)((s >> 8) & 0xff);
        }
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = rate,
            Stereo = false,
            Data = bytes,
        };
    }

    static float[] Kick()
    {
        int n = 4410; var s = new float[n]; var rnd = new Random(1);
        for (int i = 0; i < n; i++)
        {
            float t = i / 22050f;
            float env = Mathf.Exp(-t * 26f);
            float thump = Mathf.Sin(2 * Mathf.Pi * (110f - t * 40f) * t);
            float noise = (float)(rnd.NextDouble() * 2 - 1) * Mathf.Exp(-t * 60f);
            s[i] = (thump * 0.7f + noise * 0.5f) * env;
        }
        return s;
    }

    static float[] Whistle()
    {
        int n = 11025; var s = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / 22050f;
            float env = Mathf.Min(1f, t * 30f) * Mathf.Exp(-Mathf.Max(0, t - 0.12f) * 7f);
            float f = 2100f + Mathf.Sin(2 * Mathf.Pi * 28 * t) * 140f;
            s[i] = (Mathf.Sin(2 * Mathf.Pi * f * t) * 0.6f + Mathf.Sin(2 * Mathf.Pi * f * 1.5f * t) * 0.2f) * env * 0.8f;
        }
        return s;
    }

    static float[] GoalRoar()
    {
        int n = 44100; var s = new float[n]; var rnd = new Random(5);
        float lp = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / 22050f;
            float env = Mathf.Min(1f, t * 6f) * Mathf.Exp(-Mathf.Max(0, t - 0.6f) * 1.6f);
            float noise = (float)(rnd.NextDouble() * 2 - 1);
            lp += (noise - lp) * 0.06f;
            float tone = Mathf.Sin(2 * Mathf.Pi * 320 * t) * 0.15f * Mathf.Exp(-t * 2f);
            s[i] = (lp * 1.6f + tone) * env * 0.85f;
        }
        return s;
    }

    static float[] Tackle()
    {
        int n = 3300; var s = new float[n]; var rnd = new Random(9);
        for (int i = 0; i < n; i++)
        {
            float t = i / 22050f;
            float env = Mathf.Exp(-t * 40f);
            s[i] = (float)(rnd.NextDouble() * 2 - 1) * env * 0.7f;
        }
        return s;
    }

    static float[] Ui()
    {
        int n = 2600; var s = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / 22050f;
            float env = Mathf.Exp(-t * 22f);
            s[i] = Mathf.Sin(2 * Mathf.Pi * 720 * t) * env * 0.35f;
        }
        return s;
    }

    static float[] CrowdLoop()
    {
        int n = 22050 * 3; var s = new float[n]; var rnd = new Random(13);
        float lp = 0, lp2 = 0;
        for (int i = 0; i < n; i++)
        {
            float noise = (float)(rnd.NextDouble() * 2 - 1);
            lp += (noise - lp) * 0.03f;
            lp2 += (lp - lp2) * 0.05f;
            float fade = Mathf.Min(1f, Mathf.Min(i, n - i) / 8000f);
            s[i] = lp2 * 2.2f * fade;
        }
        return s;
    }

    static AudioStreamPlayer Player(Node parent, float[] samples, float db)
    {
        var p = new AudioStreamPlayer { Stream = Make(samples), VolumeDb = db, MaxPolyphony = 4 };
        parent.AddChild(p);
        return p;
    }

    public void Build(Node parent)
    {
        kick = Player(parent, Kick(), -6);
        whistle = Player(parent, Whistle(), -4);
        goal = Player(parent, GoalRoar(), -3);
        tackle = Player(parent, Tackle(), -8);
        ui = Player(parent, Ui(), -10);
        crowd = Player(parent, CrowdLoop(), -22);
        var w = (AudioStreamWav)crowd.Stream;
        w.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        w.LoopEnd = w.Data.Length / 2;
        crowd.Play();
    }

    public void SetEnabled(bool on)
    {
        enabled = on;
        if (!on) crowd?.Stop(); else crowd?.Play();
    }

    public void KickSfx(float v) { if (enabled) { kick.VolumeDb = -6 + 8 * v; kick.Play(); } }
    public void WhistleSfx(float v) { if (enabled) whistle.Play(); }
    public void GoalSfx(float v) { if (enabled) goal.Play(); }
    public void TackleSfx(float v) { if (enabled) tackle.Play(); }
    public void UiSfx() { if (enabled) ui.Play(); }
}
