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
    Button,
    /// <summary>Tile reveal: letter in the right place (bright ding).</summary>
    FlipCorrect,
    /// <summary>Tile reveal: letter in the word, elsewhere.</summary>
    FlipPresent,
    /// <summary>Tile reveal: letter not in the word (soft thud).</summary>
    FlipAbsent
}

/// <summary>
/// Short sound effects synthesised in code (no audio files). Each theme picks a preset:
/// soft (sine with overtones), wood (short triangle), synth (detuned square). Notes may ring into
/// each other and celebratory sounds get a small echo tail, so they feel fuller than plain beeps.
/// Silent when sound is off.
/// </summary>
public class SfxPlayer : MonoBehaviour
{
    public static SfxPlayer Instance { get; private set; }

    private const int SampleRate = 44100;
    private const float Volume = 0.35f;

    private struct Recipe
    {
        public (float f, float d)[] Notes;
        /// <summary>How long each note rings, as a multiple of its step (more than 1 overlaps the next).</summary>
        public float Ring;
        /// <summary>Echo tail strength (0 = none).</summary>
        public float Echo;
        public float Gain;
    }

    private static Recipe R(float ring, float echo, float gain, params (float, float)[] notes) =>
        new Recipe { Notes = notes, Ring = ring, Echo = echo, Gain = gain };

    private static readonly Dictionary<Sfx, Recipe> Recipes = new Dictionary<Sfx, Recipe>
    {
        { Sfx.Key,         R(1f, 0f, 0.55f, (880f, 0.035f)) },
        { Sfx.Delete,      R(1f, 0f, 0.5f, (520f, 0.045f)) },
        { Sfx.Button,      R(1f, 0f, 0.6f, (640f, 0.03f)) },
        { Sfx.Invalid,     R(1f, 0f, 0.8f, (220f, 0.07f), (175f, 0.1f)) },
        { Sfx.Flip,        R(1f, 0f, 0.8f, (660f, 0.05f)) },
        { Sfx.FlipCorrect, R(2.5f, 0.18f, 0.9f, (1047f, 0.05f), (1568f, 0.12f)) },
        { Sfx.FlipPresent, R(1.6f, 0.1f, 0.8f, (784f, 0.1f)) },
        { Sfx.FlipAbsent,  R(1f, 0f, 0.6f, (294f, 0.07f)) },
        { Sfx.Win,         R(3f, 0.3f, 1f, (523f, 0.08f), (659f, 0.08f), (784f, 0.08f), (1047f, 0.08f), (1319f, 0.3f)) },
        { Sfx.Lose,        R(1.6f, 0.2f, 0.9f, (392f, 0.16f), (330f, 0.16f), (262f, 0.32f)) },
        { Sfx.Coin,        R(2f, 0.12f, 0.8f, (1319f, 0.05f), (1760f, 0.1f)) },
        { Sfx.Chest,       R(3f, 0.3f, 1f, (523f, 0.07f), (784f, 0.07f), (1047f, 0.07f), (1568f, 0.25f)) },
    };

    /// <summary>Pentatonic steps for tiles revealed one after another (a rising little tune).</summary>
    private static readonly float[] RevealSteps = { 1f, 1.1225f, 1.2599f, 1.4983f, 1.6818f, 2f, 2.2449f };

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly List<AudioSource> sources = new List<AudioSource>();
    private string preset = "soft";
    private int next;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        for (int i = 0; i < 6; i++)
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

    public void Play(Sfx sfx) => Play(sfx, 1f);

    public void Play(Sfx sfx, float pitch)
    {
        if (!GameSettings.Sound || sources.Count == 0)
            return;

        var src = sources[next];
        next = (next + 1) % sources.Count;
        // Typing sounds vary a little, so a burst of keys does not sound like a machine gun.
        bool typing = sfx == Sfx.Key || sfx == Sfx.Delete || sfx == Sfx.Button;
        src.pitch = pitch * (typing ? Random.Range(0.96f, 1.04f) : 1f);
        src.PlayOneShot(Clip(sfx), Volume * Recipes[sfx].Gain);
    }

    /// <summary>Tile reveal sound for a letter state; the n-th tile of a row plays a step higher.</summary>
    public void PlayReveal(Wordys.Core.LetterState state, int order)
    {
        var sfx = state == Wordys.Core.LetterState.Correct ? Sfx.FlipCorrect
            : state == Wordys.Core.LetterState.WrongPlace ? Sfx.FlipPresent
            : Sfx.FlipAbsent;
        float step = RevealSteps[Mathf.Clamp(order, 0, RevealSteps.Length - 1)];
        // Misses climb only a little: the tune should come from the letters that hit.
        Play(sfx, sfx == Sfx.FlipAbsent ? 1f + (step - 1f) * 0.3f : step);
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
        var recipe = Recipes[sfx];

        // Notes start one after another but may ring on into the next ones (mixed, not appended).
        float total = 0, end = 0;
        foreach (var (_, dur) in recipe.Notes)
        {
            end = Mathf.Max(end, total + dur * recipe.Ring);
            total += dur;
        }
        const float echoDelay = 0.11f;
        int echoRepeats = recipe.Echo > 0 ? 3 : 0;
        int length = Mathf.CeilToInt((end + echoDelay * echoRepeats) * SampleRate) + 1;
        var buf = new float[length];

        float start = 0;
        foreach (var (freq, dur) in recipe.Notes)
        {
            float ring = dur * recipe.Ring;
            int offset = Mathf.RoundToInt(start * SampleRate);
            int n = Mathf.CeilToInt(ring * SampleRate);
            for (int i = 0; i < n && offset + i < length; i++)
            {
                float t = i / (float)SampleRate;
                buf[offset + i] += Wave(freq, t, preset) * Envelope(t, ring, preset);
            }
            start += dur;
        }

        // A small echo tail (each repeat quieter) for the celebratory sounds.
        if (echoRepeats > 0)
        {
            int d = Mathf.RoundToInt(echoDelay * SampleRate);
            for (int i = length - 1; i >= d; i--)
            {
                float sum = 0, gain = recipe.Echo;
                for (int k = 1; k <= echoRepeats && i - d * k >= 0; k++, gain *= recipe.Echo * 2f)
                    sum += buf[i - d * k] * gain;
                buf[i] += sum;
            }
        }

        // Overlapping notes add up: keep the loudest point just under clipping.
        float peak = 0;
        foreach (float s in buf)
            peak = Mathf.Max(peak, Mathf.Abs(s));
        if (peak > 0.95f)
            for (int i = 0; i < length; i++)
                buf[i] *= 0.95f / peak;

        var clip = AudioClip.Create($"sfx_{preset}_{sfx}", length, 1, SampleRate, false);
        clip.SetData(buf, 0);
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
                // Sine with two soft overtones: rounder than a pure beep.
                float w = 2f * Mathf.PI * phase;
                return (Mathf.Sin(w) + 0.28f * Mathf.Sin(2f * w) + 0.1f * Mathf.Sin(3f * w)) / 1.38f;
        }
    }

    private static float Envelope(float t, float dur, string preset)
    {
        float attack = 0.004f;
        float decayPower = preset == "wood" ? 3f : 1.8f;
        float a = Mathf.Clamp01(t / attack);
        float d = Mathf.Pow(Mathf.Clamp01(1f - t / dur), decayPower);
        return a * d;
    }
}
