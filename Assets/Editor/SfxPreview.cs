using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Wordys.EditorTools
{
    /// <summary>
    /// Writes every synthesised sound effect, for each theme sound preset, to Builds/SfxPreview/*.wav
    /// so they can be listened to without building the game (Wordys/Export sound previews).
    /// </summary>
    internal static class SfxPreview
    {
        [MenuItem("Wordys/Export sound previews")]
        public static void Export()
        {
            var synth = typeof(SfxPlayer).GetMethod("Synthesize", BindingFlags.NonPublic | BindingFlags.Static);
            string dir = Path.Combine("Builds", "SfxPreview");
            Directory.CreateDirectory(dir);
            foreach (var preset in new[] { "soft", "wood", "synth" })
                foreach (Sfx sfx in Enum.GetValues(typeof(Sfx)))
                {
                    var clip = (AudioClip)synth.Invoke(null, new object[] { sfx, preset });
                    var data = new float[clip.samples];
                    clip.GetData(data, 0);
                    WriteWav(Path.Combine(dir, $"{preset}_{sfx}.wav"), data, clip.frequency);
                }
            Debug.Log($"Sound previews written to {Path.GetFullPath(dir)}");
        }

        private static void WriteWav(string path, float[] samples, int rate)
        {
            using var w = new BinaryWriter(File.Create(path));
            int bytes = samples.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + bytes);
            w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(rate);
            w.Write(rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' });
            w.Write(bytes);
            foreach (float s in samples)
                w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s * 0.8f, -1f, 1f) * short.MaxValue));
        }
    }
}
