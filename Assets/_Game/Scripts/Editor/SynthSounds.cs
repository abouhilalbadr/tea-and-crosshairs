using System.IO;
using UnityEditor;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// Sounds made in code instead of downloaded (so no licence to track). Each is written once as a .wav
    /// into Assets/_Game/Audio/Sfx, where AudioBuilder picks it up by name like any other clip.
    /// Delete the file to make it again after changing the numbers here.
    /// </summary>
    public static class SynthSounds
    {
        const int Rate = 44100;

        /// <summary>
        /// The bullet-cam whoosh (bullet_whoosh.wav, 1.4 s): soft rushing air that swells quickly and
        /// fades while its pitch slides down, like something flying past. Noise through a band-pass whose
        /// centre sweeps from about 2.5 kHz to 500 Hz.
        /// </summary>
        public static void EnsureWhoosh(string folder)
        {
            string path = $"{folder}/bullet_whoosh.wav";
            if (File.Exists(path)) return;

            float seconds = 1.4f;
            int count = (int)(seconds * Rate);
            var samples = new float[count];
            var random = new System.Random(7);
            float low = 0f, lower = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                // The band's top and bottom slide down together (a falling "pitch")
                float top = Mathf.Lerp(2500f, 500f, Mathf.Sqrt(t));
                float a = 1f - Mathf.Exp(-2f * Mathf.PI * top / Rate);
                float b = 1f - Mathf.Exp(-2f * Mathf.PI * top * 0.25f / Rate);
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                low += a * (noise - low);
                lower += b * (low - lower);
                float band = low - lower;
                // Quick swell (60 ms), then a long soft fade
                float envelope = Mathf.Clamp01(t * seconds / 0.06f) * Mathf.Exp(-3.2f * t);
                samples[i] = band * envelope;
            }

            // Normalise to a gentle peak
            float peak = 0.0001f;
            foreach (var s in samples) peak = Mathf.Max(peak, Mathf.Abs(s));
            for (int i = 0; i < count; i++) samples[i] *= 0.7f / peak;

            WriteWav(path, samples);
            AssetDatabase.ImportAsset(path);
        }

        /// <summary>
        /// The pigeon of the comic moments: pigeon_flutter.wav (0.7 s, a startled clatter of wings: short puffs of
        /// soft noise, quick at first and slowing as it flies off) and pigeon_coo.wav (0.6 s, an indignant
        /// "hrroo-OO": a low hooting tone that rolls and rises).
        /// </summary>
        public static void EnsurePigeon(string folder)
        {
            string flutter = $"{folder}/pigeon_flutter.wav";
            if (!File.Exists(flutter))
            {
                int count = (int)(0.7f * Rate);
                var samples = new float[count];
                var random = new System.Random(11);
                float low = 0f, lower = 0f, beat = 0f;
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / Rate;
                    // Wing beats: 17 a second at first, 11 by the end; each a sharp puff that dies away
                    beat += Mathf.Lerp(17f, 11f, t / 0.7f) / Rate;
                    float puff = Mathf.Exp(-9f * (beat % 1f));
                    float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                    low += 0.22f * (noise - low);      // band-pass, roughly 400 Hz to 1.7 kHz: feathers, not hiss
                    lower += 0.055f * (low - lower);
                    samples[i] = (low - lower) * puff * Mathf.Exp(-2.6f * t);
                }
                Normalise(samples, 0.6f);
                WriteWav(flutter, samples);
                AssetDatabase.ImportAsset(flutter);
            }

            string coo = $"{folder}/pigeon_coo.wav";
            if (!File.Exists(coo))
            {
                int count = (int)(0.6f * Rate);
                var samples = new float[count];
                float phase = 0f;
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / Rate;
                    // Two notes: a short low one, then a longer one that climbs (290 Hz up to 410 Hz)
                    bool second = t > 0.2f;
                    float note = second ? Mathf.Lerp(330f, 410f, Mathf.SmoothStep(0f, 1f, (t - 0.2f) / 0.25f)) : 290f;
                    phase += 2f * Mathf.PI * note / Rate;
                    float roll = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 24f * t); // the throaty rolling
                    float envelope = second
                        ? Mathf.Clamp01((t - 0.2f) / 0.04f) * Mathf.Clamp01((0.6f - t) / 0.16f)
                        : Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((0.17f - t) / 0.05f);
                    samples[i] = (Mathf.Sin(phase) + 0.3f * Mathf.Sin(2f * phase) + 0.1f * Mathf.Sin(3f * phase)) * roll * envelope;
                }
                Normalise(samples, 0.55f);
                WriteWav(coo, samples);
                AssetDatabase.ImportAsset(coo);
            }
        }

        static void Normalise(float[] samples, float to)
        {
            float peak = 0.0001f;
            foreach (var s in samples) peak = Mathf.Max(peak, Mathf.Abs(s));
            for (int i = 0; i < samples.Length; i++) samples[i] *= to / peak;
        }

        /// <summary>16-bit mono PCM .wav.</summary>
        static void WriteWav(string path, float[] samples)
        {
            using var writer = new BinaryWriter(File.Create(path));
            int bytes = samples.Length * 2;
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + bytes);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);           // size of the format block
            writer.Write((short)1);     // PCM
            writer.Write((short)1);     // mono
            writer.Write(Rate);
            writer.Write(Rate * 2);     // bytes per second
            writer.Write((short)2);     // bytes per sample
            writer.Write((short)16);    // bits
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(bytes);
            foreach (var s in samples) writer.Write((short)(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));
        }
    }
}
