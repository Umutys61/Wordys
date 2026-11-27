using System.Collections.Generic;
using UnityEngine;

public enum Sfx
{
    Key,
    Delete,
    Invalid,
    Flip,
    Win,
    Lose,
    Coin,
    Chest,
    Button
}

/// <summary>
/// Short sound effects synthesised in code (no audio files). Each theme picks a preset:
/// soft (sine), wood (short triangle), synth (detuned square). Silent when sound is off.
/// </summary>
public class SfxPlayer : MonoBehaviour
{
    public static SfxPlayer Instance { get; private set; }

    private const int SampleRate = 44100;
    private const float Volume = 0.35f;

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly List<AudioSource> sources = new List<AudioSource>();
    private string preset = "soft";
    private int next;

    // (frequency Hz, duration s) per note
    private static readonly Dictionary<Sfx, (float f, float d)[]> Notes = new Dictionary<Sfx, (float, float)[]>
    {
        { Sfx.Key,     new[] { (880f, 0.04f) } },
        { Sfx.Delete,  new[] { (440f, 0.05f) } },
        { Sfx.Invalid, new[] { (220f, 0.08f), (180f, 0.1f) } },
        { Sfx.Flip,    new[] { (660f, 0.05f) } },
        { Sfx.Win,     new[] { (523f, 0.09f), (659f, 0.09f), (784f, 0.09f), (1047f, 0.18f) } },
        { Sfx.Lose,    new[] { (392f, 0.15f), (330f, 0.15f), (262f, 0.25f) } },
        { Sfx.Coin,    new[] { (1319f, 0.05f), (1760f, 0.08f) } },
        { Sfx.Chest,   new[] { (523f, 0.07f), (784f, 0.07f), (1047f, 0.07f), (1568f, 0.16f) } },
        { Sfx.Button,  new[] { (600f, 0.03f) } },
    };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        for (int i = 0; i < 4; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            sources.Add(src);
        }
    }

    public void SetPreset(string newPreset)
    {
        preset = string.IsNullOrEmpty(newPreset) ? "soft" : newPreset;
    }

    public void Play(Sfx sfx)
    {
        if (!GameSettings.Sound || sources.Count == 0)
            return;

        var src = sources[next];
        next = (next + 1) % sources.Count;
        src.PlayOneShot(Clip(sfx), Volume);
    }

    private AudioClip Clip(Sfx sfx)
    {
        string key = preset + sfx;
        if (!clips.TryGetValue(key, out var clip))
            clips[key] = clip = Synthesize(sfx, preset);
        return clip;
    }

    private static AudioClip Synthesize(Sfx sfx, string preset)
    {
        var notes = Notes[sfx];
        var samples = new List<float>();
        foreach (var (freq, dur) in notes)
        {
            int n = Mathf.CeilToInt(dur * SampleRate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Envelope(t, dur, preset);
                samples.Add(Wave(freq, t, preset) * env);
            }
        }

        var clip = AudioClip.Create($"sfx_{preset}_{sfx}", samples.Count, 1, SampleRate, false);
        clip.SetData(samples.ToArray(), 0);
        return clip;
    }

    private static float Wave(float freq, float t, string preset)
    {
        float phase = t * freq;
        switch (preset)
        {
            case "wood":
                return 1f - 4f * Mathf.Abs(Mathf.Repeat(phase, 1f) - 0.5f); // triangle
            case "synth":
                float a = Mathf.Repeat(phase, 1f) < 0.5f ? 1f : -1f;
                float b = Mathf.Repeat(phase * 1.01f, 1f) < 0.5f ? 1f : -1f;
                return (a + b) * 0.25f; // detuned square, quieter
            default:
                return Mathf.Sin(2f * Mathf.PI * phase);
        }
    }

    private static float Envelope(float t, float dur, string preset)
    {
        float attack = 0.005f;
        float decayPower = preset == "wood" ? 3f : 1.5f;
        float a = Mathf.Clamp01(t / attack);
        float d = Mathf.Pow(Mathf.Clamp01(1f - t / dur), decayPower);
        return a * d;
    }
}
