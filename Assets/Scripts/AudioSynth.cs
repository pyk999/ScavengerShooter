// C# 合成音频：BGM 与各类音效全部用 AudioClip 合成，无需外部音频资源。
using System;
using UnityEngine;

namespace Scavenger
{
    public static class AudioSynth
    {
        public enum Wave { Sine }
        const int SampleRate = 44100;

        public static AudioClip Tone(float freq, float dur, float vol = 0.5f, Wave wave = Wave.Sine)
        {
            int n = Mathf.CeilToInt(SampleRate * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t / 0.008f) * Mathf.Clamp01((dur - t) / 0.08f);
                float s = Sample(wave, freq, t);
                data[i] = s * vol * env;
            }
            var clip = AudioClip.Create("tone", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip Sweep(float f0, float f1, float dur, float vol = 0.5f)
        {
            int n = Mathf.CeilToInt(SampleRate * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float k = t / dur;
                float freq = Mathf.Lerp(f0, f1, k);
                float env = Mathf.Clamp01(t / 0.005f) * Mathf.Clamp01((dur - t) / 0.1f);
                float phase = 0f;
                // 简单相位积分
                phase = (f0 * t + 0.5f * (f1 - f0) * k * t) * Mathf.PI * 2f;
                data[i] = Mathf.Sin(phase) * vol * env;
            }
            var clip = AudioClip.Create("sweep", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip Noise(float dur, float vol = 0.3f)
        {
            int n = Mathf.CeilToInt(SampleRate * dur);
            var data = new float[n];
            var rng = new System.Random(1234);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t / 0.003f) * Mathf.Clamp01((dur - t) / 0.05f);
                data[i] = (float)(rng.NextDouble() * 2.0 - 1.0) * vol * env;
            }
            var clip = AudioClip.Create("noise", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // 拾取三音上升琶音
        public static AudioClip Pickup()
        {
            int n = Mathf.CeilToInt(SampleRate * 0.24f);
            var data = new float[n];
            float[] freqs = { 660f, 880f, 1320f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                int seg = Mathf.Min(2, (int)(t / 0.08f));
                float lt = t - seg * 0.08f;
                float env = Mathf.Clamp01(lt / 0.005f) * Mathf.Clamp01((0.09f - lt) / 0.09f);
                data[i] = Mathf.Sin(freqs[seg] * t * Mathf.PI * 2f) * 0.4f * env;
            }
            var clip = AudioClip.Create("pickup", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // 购买成功：金币“叮当”两声（G6 → C7），带一点金属泛音
        public static AudioClip Buy()
        {
            int n = Mathf.CeilToInt(SampleRate * 0.34f);
            var data = new float[n];
            float[] freq = { 1567.98f, 2093.0f };
            float[] start = { 0f, 0.085f };
            for (int k = 0; k < 2; k++)
            {
                int i0 = Mathf.RoundToInt(start[k] * SampleRate);
                int i1 = Mathf.Min(n, Mathf.RoundToInt((start[k] + 0.24f) * SampleRate));
                for (int i = i0; i < i1; i++)
                {
                    float t = (float)i / SampleRate - start[k];
                    float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 14f);
                    float s = Mathf.Sin(freq[k] * t * Mathf.PI * 2f) * 0.32f
                            + Mathf.Sin(freq[k] * 2f * t * Mathf.PI * 2f) * 0.11f
                            + Mathf.Sin(freq[k] * 3f * t * Mathf.PI * 2f) * 0.04f;
                    data[i] += s * env;
                }
            }
            var clip = AudioClip.Create("buy", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // 金币不足 / 不可购买：低沉的两声「嘟嘟」否定音（和购买成功的清脆上行 buy 音明显不同）
        public static AudioClip Deny()
        {
            int n = Mathf.CeilToInt(SampleRate * 0.26f);
            var data = new float[n];
            float[] freq = { 196f, 147f };
            float[] start = { 0f, 0.125f };
            for (int k = 0; k < 2; k++)
            {
                int i0 = Mathf.RoundToInt(start[k] * SampleRate);
                int i1 = Mathf.Min(n, Mathf.RoundToInt((start[k] + 0.11f) * SampleRate));
                for (int i = i0; i < i1; i++)
                {
                    float t = (float)i / SampleRate - start[k];
                    float env = Mathf.Clamp01(t / 0.004f) * Mathf.Clamp01((0.11f - t) / 0.03f);
                    float ph = freq[k] * t * Mathf.PI * 2f;
                    float s = Mathf.Sin(ph) * 0.30f + Mathf.Sign(Mathf.Sin(ph)) * 0.10f;   // 带点方波的「低音蜂鸣」
                    data[i] += s * env;
                }
            }
            var clip = AudioClip.Create("deny", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // UI 按钮点击：很短的清脆「嗒」声
        public static AudioClip Click()
        {
            int n = Mathf.CeilToInt(SampleRate * 0.06f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 55f);
                data[i] = (Mathf.Sin(880f * t * Mathf.PI * 2f) * 0.25f + Mathf.Sin(1760f * t * Mathf.PI * 2f) * 0.08f) * env;
            }
            var clip = AudioClip.Create("click", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // 爆裂箭爆炸：低频冲击 + 噪声爆破
        public static AudioClip Explosion()
        {
            int n = Mathf.CeilToInt(SampleRate * 0.35f);
            var data = new float[n];
            var rng = new System.Random(4321);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 14f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float sweep = Mathf.Sin((120f - 70f * t) * t * Mathf.PI * 2f);
                data[i] = (noise * 0.35f + sweep * 0.45f) * env;
            }
            var clip = AudioClip.Create("explosion", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // BGM：16 秒循环五声音阶氛围乐
        public static AudioClip Bgm()
        {
            int durSec = 16;
            int n = SampleRate * durSec;
            var data = new float[n];
            // 五声音阶（C D E G A）
            float[] scale = { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f };
            var rng = new System.Random(777);
            // 简单序列：每 2 秒一个音
            float noteDur = 2f;
            int notesPer = 8;
            for (int s = 0; s < notesPer; s++)
            {
                float start = s * noteDur;
                float freq = scale[rng.Next(scale.Length)];
                int i0 = Mathf.RoundToInt(start * SampleRate);
                int i1 = Mathf.Min(n, Mathf.RoundToInt((start + noteDur) * SampleRate));
                for (int i = i0; i < i1; i++)
                {
                    float t = (float)i / SampleRate - start;
                    float env = Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((noteDur - t) / 0.6f);
                    float v = Mathf.Sin(freq * t * Mathf.PI * 2f) * 0.16f * env;
                    // 叠加一个低八度
                    v += Mathf.Sin(freq * 0.5f * t * Mathf.PI * 2f) * 0.08f * env;
                    data[i] += v;
                }
            }
            // 轻微延音底音
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                data[i] += Mathf.Sin(130.81f * t * Mathf.PI * 2f) * 0.03f;
            }
            var clip = AudioClip.Create("bgm", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Sample(Wave w, float freq, float t)
        {
            return Mathf.Sin(freq * t * Mathf.PI * 2f);
        }
    }
}
