using System.Collections.Generic;
using UnityEngine;

namespace ElGato
{
    // Placeholder sound effects synthesized in code (swap for real clips later).
    public static class Sfx
    {
        const int Rate = 44100;
        static AudioSource _source;
        static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        static AudioSource Source
        {
            get
            {
                if (_source == null)
                {
                    _source = new GameObject("[Sfx]").AddComponent<AudioSource>();
                    _source.playOnAwake = false;
                }
                return _source;
            }
        }

        public static void Play(string id, float volume = 0.5f)
        {
            var clip = Get(id);
            if (clip != null) Source.PlayOneShot(clip, volume * GameSave.SfxVolume);
        }

        static AudioClip Get(string id)
        {
            if (Cache.TryGetValue(id, out var c)) return c;
            // A real sound file in Resources/Audio/Sfx/<id> replaces the synthesized one.
            c = Resources.Load<AudioClip>("Audio/Sfx/" + id);
            if (c != null)
            {
                Cache[id] = c;
                return c;
            }
            switch (id)
            {
                case "tap": c = Tone(id, new[] { 620f }, 0.04f, 0f); break;
                case "talk": c = Tone(id, new[] { 520f, 610f }, 0.035f, 0.3f); break;
                case "open": c = Tone(id, new[] { 520f, 780f }, 0.07f, 0f); break;
                case "close": c = Tone(id, new[] { 780f, 520f }, 0.07f, 0f); break;
                case "buzz": c = Tone(id, new[] { 150f, 110f }, 0.16f, 0.7f); break;
                case "chime": c = Tone(id, new[] { 660f, 880f, 1320f }, 0.13f, 0f); break;
                case "fanfare": c = Tone(id, new[] { 523f, 659f, 784f, 1046f, 784f, 1046f }, 0.12f, 0.2f); break;
                case "send": c = Sweep(id, 380f, 1300f, 0.2f); break;
                case "step": c = Noise(id, 0.035f); break;
            }
            if (c != null) Cache[id] = c;
            return c;
        }

        static AudioClip Tone(string name, float[] notes, float noteLen, float square)
        {
            int per = (int)(noteLen * Rate);
            var data = new float[per * notes.Length];
            for (int n = 0; n < notes.Length; n++)
            for (int i = 0; i < per; i++)
            {
                float t = i / (float)Rate;
                float s = Mathf.Sin(2f * Mathf.PI * notes[n] * t);
                if (square > 0f) s = Mathf.Lerp(s, Mathf.Sign(s), square);
                float env = Mathf.Min(1f, i / (Rate * 0.004f)) * (1f - i / (float)per);
                data[n * per + i] = s * env * 0.5f;
            }
            return Build(name, data);
        }

        static AudioClip Sweep(string name, float from, float to, float len)
        {
            int count = (int)(len * Rate);
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float k = i / (float)count;
                phase += 2f * Mathf.PI * Mathf.Lerp(from, to, k) / Rate;
                data[i] = Mathf.Sin(phase) * (1f - k) * 0.4f;
            }
            return Build(name, data);
        }

        static AudioClip Noise(string name, float len)
        {
            int count = (int)(len * Rate);
            var data = new float[count];
            var rng = new System.Random(7);
            float last = 0f;
            for (int i = 0; i < count; i++)
            {
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                last = Mathf.Lerp(last, n, 0.25f); // low-pass: soft thud
                data[i] = last * (1f - i / (float)count) * 0.8f;
            }
            return Build(name, data);
        }

        static AudioClip Build(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
