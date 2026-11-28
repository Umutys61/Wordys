using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Calm background music synthesised in code (no audio files): a 24-second loop of four chords
/// with a soft pad, a sparse arpeggio and a bass note. The theme's sound preset picks the timbre
/// (soft = electric piano, wood = marimba, synth = warm saw). Loops seamlessly; off when the
/// music setting is off. The clip is rendered on a worker thread so nothing stutters.
/// </summary>
public class MusicPlayer : MonoBehaviour
{
    public static MusicPlayer Instance { get; private set; }

    private const int SampleRate = 22050;
    private const float Volume = 0.22f;
    private const float FadeTime = 1.2f;
    private const float Beat = 0.75f;          // 80 BPM
    private const int BeatsPerChord = 8;        // two bars of 4/4

    // Four chords (MIDI notes): pad voicing; the bass plays the first note an octave down.
    private static readonly int[][] Progression =
    {
        new[] { 60, 64, 67, 71 }, // Cmaj7
        new[] { 57, 60, 64, 67 }, // Am7
        new[] { 53, 57, 60, 64 }, // Fmaj7
        new[] { 55, 59, 62, 64 }, // G6
    };

    // Arpeggio: chord-tone index per eighth note over two bars, -1 = rest.
    private static readonly int[] Arp = { 0, 2, 1, 3, -1, 2, 1, -1, 3, 2, 0, 2, -1, 1, 2, -1 };

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private AudioSource source;
    private string preset = "soft";
    private string rendering;
    private Task<float[]> job;
    private float level; // current fade level 0..1

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.volume = 0;
    }

    public void SetPreset(string newPreset)
    {
        preset = string.IsNullOrEmpty(newPreset) ? "soft" : newPreset;
    }

    private void Update()
    {
        // Finish a render started on the worker thread (AudioClip must be made on the main thread).
        if (job != null && job.IsCompleted)
        {
            if (job.Status == TaskStatus.RanToCompletion)
            {
                var data = job.Result;
                var clip = AudioClip.Create("music_" + rendering, data.Length, 1, SampleRate, false);
                clip.SetData(data, 0);
                clips[rendering] = clip;
            }
            job = null;
            rendering = null;
        }

        bool wanted = GameSettings.Music;
        bool needsSwap = source.clip == null || source.clip.name != "music_" + preset;

        if (wanted && needsSwap && !clips.ContainsKey(preset) && job == null)
        {
            string p = preset;
            rendering = p;
            job = Task.Run(() => Render(p));
        }

        // Fade out to swap themes or stop; fade in once the right clip plays.
        float target = wanted && !needsSwap ? 1f : 0f;
        level = Mathf.MoveTowards(level, target, Time.unscaledDeltaTime / FadeTime);
        source.volume = level * Volume;

        if (level <= 0f)
        {
            if (source.isPlaying)
                source.Pause();
            if (wanted && needsSwap && clips.TryGetValue(preset, out var next))
            {
                source.clip = next;
                source.Play();
            }
        }
        else if (wanted && !source.isPlaying && source.clip != null)
        {
            source.UnPause();
        }

        if (wanted && !needsSwap && !source.isPlaying)
            source.Play();
    }

    // ---- synthesis (worker thread: no Unity objects, only maths) ---------------

    private static float[] Render(string preset)
    {
        int chordSamples = (int)(BeatsPerChord * Beat * SampleRate);
        int total = chordSamples * Progression.Length;
        var buf = new float[total];
        var rng = new System.Random(7);

        for (int c = 0; c < Progression.Length; c++)
        {
            var chord = Progression[c];
            int start = c * chordSamples;

            // Pad: every chord tone, slow swell; the tail overlaps the next chord (wraps at the loop end).
            float padLen = BeatsPerChord * Beat + 1.6f;
            foreach (int note in chord)
                AddNote(buf, start, Freq(note), padLen, 0.07f, preset, Voice.Pad, rng);

            // Bass on beats 1 and 5.
            AddNote(buf, start, Freq(chord[0] - 12), Beat * 3.5f, 0.16f, preset, Voice.Bass, rng);
            AddNote(buf, start + (int)(4 * Beat * SampleRate), Freq(chord[0] - 12), Beat * 3.5f, 0.12f, preset, Voice.Bass, rng);

            // Arpeggio an octave up, eighth notes.
            for (int i = 0; i < Arp.Length; i++)
            {
                if (Arp[i] < 0)
                    continue;
                int at = start + (int)(i * Beat * 0.5f * SampleRate);
                float accent = i % 4 == 0 ? 1f : 0.75f;
                AddNote(buf, at, Freq(chord[Arp[i]] + 12), 1.4f, 0.12f * accent, preset, Voice.Pluck, rng);
            }
        }

        // Normalise to a safe peak.
        float peak = 0.0001f;
        foreach (float s in buf)
            peak = System.Math.Max(peak, System.Math.Abs(s));
        float gain = 0.9f / peak;
        for (int i = 0; i < buf.Length; i++)
            buf[i] *= gain;
        return buf;
    }

    private enum Voice { Pad, Bass, Pluck }

    private static float Freq(int midi) => 440f * (float)System.Math.Pow(2, (midi - 69) / 12.0);

    private static void AddNote(float[] buf, int start, float freq, float dur, float amp, string preset, Voice voice,
        System.Random rng)
    {
        int n = (int)(dur * SampleRate);
        double detune = 1 + (rng.NextDouble() - 0.5) * 0.004; // tiny random detune keeps it alive
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = Envelope(t, dur, preset, voice);
            if (env <= 0.0001f)
                continue;
            double phase = t * freq * detune;
            float s = Wave(phase, t, preset, voice);
            int idx = (start + i) % buf.Length; // wrap: seamless loop
            buf[idx] += s * env * amp;
        }
    }

    private static float Wave(double phase, float t, string preset, Voice voice)
    {
        double w = 2 * System.Math.PI * phase;
        switch (preset)
        {
            case "wood":
                if (voice == Voice.Pluck) // marimba: fundamental + a quickly fading 4th harmonic
                    return (float)(System.Math.Sin(w) + 0.25 * System.Math.Sin(4 * w) * System.Math.Exp(-t * 18));
                return (float)(System.Math.Sin(w) * 0.8 + 0.2 * System.Math.Sin(2 * w));
            case "synth":
            {
                // Band-limited saw (6 harmonics) with a slow shimmer on the pad.
                double s = 0;
                int harmonics = voice == Voice.Bass ? 3 : 6;
                for (int h = 1; h <= harmonics; h++)
                    s += System.Math.Sin(h * w) / h;
                if (voice == Voice.Pad)
                    s *= 0.8 + 0.2 * System.Math.Sin(2 * System.Math.PI * 0.25 * t);
                return (float)(s * 0.55);
            }
            default:
                if (voice == Voice.Pluck) // electric piano: sine + soft 2nd harmonic that fades
                    return (float)(System.Math.Sin(w) + 0.35 * System.Math.Sin(2 * w) * System.Math.Exp(-t * 4));
                return (float)System.Math.Sin(w);
        }
    }

    private static float Envelope(float t, float dur, string preset, Voice voice)
    {
        switch (voice)
        {
            case Voice.Pad:
            {
                float attack = Clamp01(t / 1.4f);
                float release = Clamp01((dur - t) / 1.6f);
                return Smooth(attack) * Smooth(release);
            }
            case Voice.Bass:
                return Clamp01(t / 0.02f) * (float)System.Math.Exp(-t * 1.2) * Clamp01((dur - t) / 0.3f);
            default:
            {
                float decay = preset == "wood" ? 5f : preset == "synth" ? 2.5f : 3.2f;
                return Clamp01(t / 0.006f) * (float)System.Math.Exp(-t * decay) * Clamp01((dur - t) / 0.2f);
            }
        }
    }

    private static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    private static float Smooth(float v) => v * v * (3 - 2 * v);
}
