using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// Cuts single sounds out of longer recordings without an audio editor: it finds where the
    /// loudness rises above the background (each clack, thud or breath), cuts that piece with a little
    /// padding and a short fade-out, evens out its peak level, and saves it as a .wav.
    /// </summary>
    public static class AudioSlicer
    {
        /// <summary>One sound found in a recording, in sample frames.</summary>
        public struct Piece
        {
            public int Start, End;
            public float PeakDb;
            public float Seconds(int frequency) => (End - Start) / (float)frequency;
        }

        /// <summary>
        /// Finds the separate sounds in a clip: stretches whose loudness (10 ms windows) is within
        /// <paramref name="thresholdDb"/> of the loudest moment. Gaps shorter than <paramref name="mergeGap"/>
        /// seconds join two parts into one sound (e.g. the "clack-clack" of a bolt).
        /// </summary>
        public static List<Piece> Find(AudioClip clip, float thresholdDb = -24f, float mergeGap = 0.12f, float minLength = 0.04f)
        {
            float[] mono = Mono(clip);
            int window = Mathf.Max(1, clip.frequency / 100);
            int windows = mono.Length / window;
            var rms = new float[windows];
            float loudest = 1e-6f;
            for (int w = 0; w < windows; w++)
            {
                double sum = 0;
                for (int i = w * window; i < (w + 1) * window; i++) sum += mono[i] * mono[i];
                rms[w] = Mathf.Sqrt((float)(sum / window));
                loudest = Mathf.Max(loudest, rms[w]);
            }

            float threshold = loudest * Mathf.Pow(10f, thresholdDb / 20f);
            int gapWindows = Mathf.RoundToInt(mergeGap * 100f);
            var pieces = new List<Piece>();
            int startW = -1, lastLoudW = -1;
            for (int w = 0; w <= windows; w++)
            {
                bool loud = w < windows && rms[w] >= threshold;
                if (loud)
                {
                    if (startW < 0) startW = w;
                    lastLoudW = w;
                }
                else if (startW >= 0 && (w == windows || w - lastLoudW > gapWindows))
                {
                    var piece = new Piece { Start = startW * window, End = (lastLoudW + 1) * window };
                    if (piece.Seconds(clip.frequency) >= minLength)
                    {
                        float peak = 0f;
                        for (int i = piece.Start; i < piece.End; i++) peak = Mathf.Max(peak, Mathf.Abs(mono[i]));
                        piece.PeakDb = 20f * Mathf.Log10(Mathf.Max(peak, 1e-6f));
                        pieces.Add(piece);
                    }
                    startW = -1;
                }
            }
            return pieces;
        }

        /// <summary>
        /// Saves one piece as a 16-bit .wav: a little lead-in, a tail so it rings out naturally, a short
        /// fade-out, and the peak set to <paramref name="peakDb"/> (−1 dB = nearly full scale).
        /// </summary>
        public static void Save(AudioClip clip, Piece piece, string assetPath,
            float padBefore = 0.015f, float tail = 0.25f, float fadeOut = 0.06f, float peakDb = -1f)
        {
            int channels = clip.channels;
            var all = new float[clip.samples * channels];
            clip.GetData(all, 0);

            int start = Mathf.Max(0, piece.Start - Mathf.RoundToInt(padBefore * clip.frequency));
            int end = Mathf.Min(clip.samples, piece.End + Mathf.RoundToInt(tail * clip.frequency));
            int frames = end - start;
            var cut = new float[frames * channels];
            System.Array.Copy(all, start * channels, cut, 0, cut.Length);

            // Fade the last bit out so there's no click, and a tiny fade-in on the lead-in
            int fadeFrames = Mathf.Min(frames, Mathf.RoundToInt(fadeOut * clip.frequency));
            int fadeInFrames = Mathf.Min(frames, Mathf.RoundToInt(0.004f * clip.frequency));
            for (int f = 0; f < frames; f++)
            {
                float gain = 1f;
                if (f >= frames - fadeFrames) gain *= (frames - f) / (float)fadeFrames;
                if (f < fadeInFrames) gain *= f / (float)fadeInFrames;
                for (int c = 0; c < channels; c++) cut[f * channels + c] *= gain;
            }

            float peak = 1e-6f;
            foreach (float s in cut) peak = Mathf.Max(peak, Mathf.Abs(s));
            float scale = Mathf.Pow(10f, peakDb / 20f) / peak;
            for (int i = 0; i < cut.Length; i++) cut[i] *= scale;

            WriteWav(assetPath, cut, channels, clip.frequency);
            AssetDatabase.ImportAsset(assetPath);
        }

        /// <summary>
        /// Saves a stretch of a recording (from <paramref name="startSeconds"/> to <paramref name="endSeconds"/>) as a
        /// 16-bit .wav. With <paramref name="loopCrossfade"/> above 0, the last that many seconds are blended into
        /// the start, so the clip loops without a seam (a helicopter idling); otherwise it fades in and out.
        /// </summary>
        public static void SaveRange(AudioClip clip, float startSeconds, float endSeconds, string assetPath,
            float loopCrossfade = 0f, float fadeIn = 0.05f, float fadeOut = 0.5f, float peakDb = -1f, float lowPassHz = 0f)
        {
            int channels = clip.channels;
            var all = new float[clip.samples * channels];
            clip.GetData(all, 0);
            if (lowPassHz > 0f) LowPass(all, channels, clip.frequency, lowPassHz);
            int start = Mathf.Clamp(Mathf.RoundToInt(startSeconds * clip.frequency), 0, clip.samples);
            int end = Mathf.Clamp(Mathf.RoundToInt(endSeconds * clip.frequency), start, clip.samples);
            int cross = Mathf.Min((end - start) / 2, Mathf.RoundToInt(loopCrossfade * clip.frequency));
            int frames = end - start - cross;
            var cut = new float[frames * channels];
            System.Array.Copy(all, start * channels, cut, 0, cut.Length);

            if (cross > 0)
            {
                // The tail (just past the cut) fades out over the clip's opening, which fades in: no seam when it loops
                for (int f = 0; f < cross; f++)
                {
                    float t = f / (float)cross;
                    for (int c = 0; c < channels; c++)
                        cut[f * channels + c] = cut[f * channels + c] * t + all[(start + frames + f) * channels + c] * (1f - t);
                }
            }
            else
            {
                int inFrames = Mathf.Min(frames, Mathf.RoundToInt(fadeIn * clip.frequency));
                int outFrames = Mathf.Min(frames, Mathf.RoundToInt(fadeOut * clip.frequency));
                for (int f = 0; f < frames; f++)
                {
                    float gain = 1f;
                    if (f < inFrames) gain *= f / (float)inFrames;
                    if (f >= frames - outFrames) gain *= (frames - f) / (float)outFrames;
                    for (int c = 0; c < channels; c++) cut[f * channels + c] *= gain;
                }
            }

            float peak = 1e-6f;
            foreach (float s in cut) peak = Mathf.Max(peak, Mathf.Abs(s));
            float scale = Mathf.Pow(10f, peakDb / 20f) / peak;
            for (int i = 0; i < cut.Length; i++) cut[i] *= scale;

            WriteWav(assetPath, cut, channels, clip.frequency);
            AssetDatabase.ImportAsset(assetPath);
        }

        /// <summary>
        /// Rolls off the highs above <paramref name="cutoffHz"/> (two gentle passes), so a close sound seems far away:
        /// a mountain torrent becomes the distant roar of a spillway.
        /// </summary>
        static void LowPass(float[] samples, int channels, int frequency, float cutoffHz)
        {
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoffHz / frequency);
            for (int c = 0; c < channels; c++)
                for (int pass = 0; pass < 2; pass++)
                {
                    float y = 0f;
                    for (int i = c; i < samples.Length; i += channels)
                    {
                        y += a * (samples[i] - y);
                        samples[i] = y;
                    }
                }
        }

        static float[] Mono(AudioClip clip)
        {
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            if (clip.channels == 1) return data;
            var mono = new float[clip.samples];
            for (int f = 0; f < clip.samples; f++)
            {
                float sum = 0f;
                for (int c = 0; c < clip.channels; c++) sum += data[f * clip.channels + c];
                mono[f] = sum / clip.channels;
            }
            return mono;
        }

        static void WriteWav(string assetPath, float[] samples, int channels, int frequency)
        {
            string full = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            using var writer = new BinaryWriter(File.Create(full));
            int dataBytes = samples.Length * 2;
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataBytes);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);                          // fmt chunk size
            writer.Write((short)1);                    // PCM
            writer.Write((short)channels);
            writer.Write(frequency);
            writer.Write(frequency * channels * 2);    // bytes per second
            writer.Write((short)(channels * 2));       // block align
            writer.Write((short)16);                   // bits per sample
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataBytes);
            foreach (float s in samples)
                writer.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32768, 32767));
        }
    }
}
