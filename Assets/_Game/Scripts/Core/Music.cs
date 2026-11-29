using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ElGato
{
    // Background music. Uses Resources/Audio/Music/<track> (ogg/mp3/wav) when present,
    // otherwise synthesizes a looping track in code for that mood.
    public static class Music
    {
        class Track
        {
            public float Bpm, Swing, Drums, Arp, Pad, Keys, Crackle, Bass8ths;
            public int[][] Chords; // MIDI notes per bar
        }

        static readonly Dictionary<string, Track> Tracks = new Dictionary<string, Track>
        {
            // Lo-fi bedroom: Dm7 G7 Cmaj7 Am7
            { "quarto", new Track { Bpm = 76, Swing = 0.12f, Drums = 0.45f, Pad = 0.35f, Keys = 0.6f, Crackle = 0.25f,
                Chords = new[] { new[] { 50, 53, 57, 60 }, new[] { 43, 50, 53, 59 }, new[] { 48, 52, 55, 59 }, new[] { 45, 52, 55, 60 } } } },
            { "menu", new Track { Bpm = 70, Swing = 0.12f, Drums = 0.3f, Pad = 0.45f, Keys = 0.5f, Crackle = 0.3f,
                Chords = new[] { new[] { 45, 52, 55, 60 }, new[] { 41, 48, 52, 57 }, new[] { 43, 50, 53, 59 }, new[] { 48, 52, 55, 59 } } } },
            // Office muzak: C Am F G
            { "escritorio", new Track { Bpm = 104, Swing = 0f, Drums = 0.3f, Pad = 0.25f, Keys = 0.55f, Arp = 0.18f,
                Chords = new[] { new[] { 48, 52, 55, 60 }, new[] { 45, 52, 57, 60 }, new[] { 41, 53, 57, 60 }, new[] { 43, 50, 55, 59 } } } },
            // Neighbourhood: F G Em Am
            { "bairro", new Track { Bpm = 90, Swing = 0.1f, Drums = 0.4f, Pad = 0.3f, Keys = 0.55f, Crackle = 0.15f,
                Chords = new[] { new[] { 41, 53, 57, 60 }, new[] { 43, 50, 55, 59 }, new[] { 40, 52, 55, 59 }, new[] { 45, 52, 57, 60 } } } },
            // Livestream: Am F C G, upbeat synth
            { "live", new Track { Bpm = 112, Swing = 0f, Drums = 0.55f, Pad = 0.25f, Keys = 0.3f, Arp = 0.35f, Bass8ths = 1f,
                Chords = new[] { new[] { 45, 57, 60, 64 }, new[] { 41, 57, 60, 65 }, new[] { 48, 55, 60, 64 }, new[] { 43, 55, 59, 62 } } } },
            // Rooftop escape: Em C D Bm, driving
            { "fuga", new Track { Bpm = 150, Swing = 0f, Drums = 0.8f, Pad = 0.2f, Keys = 0f, Arp = 0.4f, Bass8ths = 1f,
                Chords = new[] { new[] { 40, 55, 59, 64 }, new[] { 36, 55, 60, 64 }, new[] { 38, 54, 57, 62 }, new[] { 35, 54, 59, 62 } } } },
            // Tower: Cm Ab Cm G, slow and tense
            { "torre", new Track { Bpm = 68, Swing = 0f, Drums = 0.35f, Pad = 0.55f, Keys = 0f, Arp = 0.2f,
                Chords = new[] { new[] { 36, 51, 55, 60 }, new[] { 32, 51, 56, 60 }, new[] { 36, 51, 55, 60 }, new[] { 31, 50, 55, 59 } } } },
            // Happy ending: C G Am F
            { "final", new Track { Bpm = 96, Swing = 0.05f, Drums = 0.45f, Pad = 0.35f, Keys = 0.55f, Arp = 0.2f,
                Chords = new[] { new[] { 48, 55, 60, 64 }, new[] { 43, 55, 59, 62 }, new[] { 45, 57, 60, 64 }, new[] { 41, 57, 60, 65 } } } },
        };

        const int Rate = 22050;
        static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();
        static AudioSource _a, _b;
        static string _current;
        static Host _host;

        class Host : MonoBehaviour { }

        static void Ensure()
        {
            if (_host != null) return;
            var go = new GameObject("[Music]");
            Object.DontDestroyOnLoad(go);
            _host = go.AddComponent<Host>();
            _a = go.AddComponent<AudioSource>();
            _b = go.AddComponent<AudioSource>();
            foreach (var s in new[] { _a, _b })
            {
                s.loop = true;
                s.playOnAwake = false;
                s.volume = 0f;
            }
        }

        static AudioSource _active;

        public static void Play(string track, float fade = 1.2f)
        {
            if (track == _current) return;
            Ensure();
            _current = track;
            var from = _active;
            var to = _active == _a ? _b : _a;
            to.clip = Get(track);
            to.volume = 0f;
            if (to.clip != null) to.Play();
            _active = to;
            _host.StopAllCoroutines();
            if (from != null && from != to) from.volume = Mathf.Min(from.volume, GameSave.MusicVolume * 0.5f);
            _host.StartCoroutine(Crossfade(from, to, fade));
        }

        public static void Stop(float fade = 1f)
        {
            Ensure();
            _current = null;
            var from = _active;
            _active = null;
            _host.StopAllCoroutines();
            _host.StartCoroutine(Crossfade(from, null, fade));
        }

        public static void ApplyVolume()
        {
            if (_host == null || _active == null) return;
            _active.volume = GameSave.MusicVolume * 0.5f;
        }

        static IEnumerator Crossfade(AudioSource from, AudioSource to, float seconds)
        {
            float target = GameSave.MusicVolume * 0.5f;
            float fromStart = from != null ? from.volume : 0f, t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / seconds);
                if (from != null) from.volume = fromStart * (1f - k);
                if (to != null) to.volume = target * k;
                yield return null;
            }
            if (from != null && from != to) { from.Stop(); from.volume = 0f; }
            if (to != null) to.volume = target;
        }

        static AudioClip Get(string track)
        {
            if (Cache.TryGetValue(track, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/Music/" + track);
            if (c == null && Tracks.TryGetValue(track, out var def)) c = Synthesize(track, def);
            Cache[track] = c;
            return c;
        }

        // ---------------- Synth ----------------

        static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        static AudioClip Synthesize(string name, Track tr)
        {
            float beat = 60f / tr.Bpm, bar = beat * 4f;
            int bars = 8;
            int total = Mathf.CeilToInt(bars * bar * Rate);
            var buf = new float[total];
            var rng = new System.Random(name.GetHashCode());

            for (int b = 0; b < bars; b++)
            {
                var chord = tr.Chords[b % tr.Chords.Length];
                float t0 = b * bar;

                if (tr.Pad > 0f)
                    for (int i = 1; i < chord.Length; i++)
                        Note(buf, t0, bar, Freq(chord[i]), 0.05f * tr.Pad, 2, 0.35f, 0.4f);

                // Bass: roots on 1 and 3, or driving 8ths
                if (tr.Bass8ths > 0f)
                    for (int e = 0; e < 8; e++) Note(buf, t0 + e * beat / 2f, beat / 2f * 0.9f, Freq(chord[0] - 12 + 12), 0.16f, 1, 0.005f, 0.05f);
                else
                {
                    Note(buf, t0, beat * 1.8f, Freq(chord[0]), 0.2f, 0, 0.01f, 0.2f);
                    Note(buf, t0 + beat * 2f, beat * 1.6f, Freq(chord[0] + (b % 2 == 0 ? 7 : 0)), 0.16f, 0, 0.01f, 0.2f);
                }

                // Electric-piano stabs
                if (tr.Keys > 0f)
                    foreach (float pos in new[] { 0f, 1.5f + tr.Swing, 2.5f, 3.5f + tr.Swing })
                        for (int i = 1; i < chord.Length; i++)
                            Keys(buf, t0 + pos * beat, beat * 0.9f, Freq(chord[i]), 0.07f * tr.Keys);

                // Arpeggio in 16ths, an octave up
                if (tr.Arp > 0f)
                    for (int s = 0; s < 16; s++)
                    {
                        int note = chord[1 + (s % (chord.Length - 1))] + 12;
                        Note(buf, t0 + s * beat / 4f, beat / 4f * 0.8f, Freq(note), 0.05f * tr.Arp, 1, 0.003f, 0.06f);
                    }

                // Drums
                if (tr.Drums > 0f)
                    for (int q = 0; q < 8; q++)
                    {
                        float pos = t0 + q * beat / 2f + (q % 2 == 1 ? tr.Swing * beat : 0f);
                        bool fast = tr.Bpm >= 120f;
                        if (q == 0 || q == 4 || (fast && (q == 2 || q == 6)) || (!fast && q == 5)) Kick(buf, pos, 0.5f * tr.Drums);
                        if (q == 2 || q == 6) Snare(buf, pos, 0.22f * tr.Drums, rng);
                        Hat(buf, pos, (q % 2 == 0 ? 0.06f : 0.035f) * tr.Drums, rng);
                    }
            }

            // Vinyl crackle
            if (tr.Crackle > 0f)
                for (int i = 0; i < total; i++)
                    if (rng.NextDouble() < 0.0006 * tr.Crackle) buf[i] += (float)(rng.NextDouble() - 0.5) * 0.25f * tr.Crackle;

            // Warm low-pass, then normalize
            float lp = 0f, peak = 0.001f;
            for (int i = 0; i < total; i++)
            {
                lp += (buf[i] - lp) * 0.35f;
                buf[i] = lp;
                peak = Mathf.Max(peak, Mathf.Abs(lp));
            }
            float g = 0.8f / peak;
            for (int i = 0; i < total; i++) buf[i] *= g;

            var clip = AudioClip.Create("music_" + name, total, 1, Rate, false);
            clip.SetData(buf, 0);
            return clip;
        }

        // wave: 0 sine, 1 soft square, 2 triangle
        static void Note(float[] buf, float start, float dur, float f, float amp, int wave, float attack, float release)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            float phase = 0f, inc = f / Rate;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / Mathf.Max(0.001f, attack)) * Mathf.Min(1f, (dur - t) / Mathf.Max(0.001f, release));
                phase += inc;
                float p = phase - Mathf.Floor(phase);
                float v = wave == 0 ? Mathf.Sin(p * 6.2831853f)
                    : wave == 1 ? Mathf.Clamp(Mathf.Sin(p * 6.2831853f) * 2.5f, -1f, 1f) * 0.7f
                    : 1f - 4f * Mathf.Abs(p - 0.5f);
                buf[s0 + i] += v * amp * Mathf.Max(0f, env);
            }
        }

        static void Keys(float[] buf, float start, float dur, float f, float amp)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 3.2f) * Mathf.Min(1f, t / 0.004f);
                float v = Mathf.Sin(6.2831853f * f * t) + 0.3f * Mathf.Sin(6.2831853f * f * 2f * t) * Mathf.Exp(-t * 8f);
                buf[s0 + i] += v * amp * env;
            }
        }

        static void Kick(float[] buf, float start, float amp)
        {
            int s0 = (int)(start * Rate), n = (int)(0.28f * Rate);
            float phase = 0f;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                phase += Mathf.Lerp(120f, 45f, Mathf.Clamp01(t / 0.12f)) / Rate;
                buf[s0 + i] += Mathf.Sin(phase * 6.2831853f) * amp * Mathf.Exp(-t * 14f);
            }
        }

        static void Snare(float[] buf, float start, float amp, System.Random rng)
        {
            int s0 = (int)(start * Rate), n = (int)(0.18f * Rate);
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                buf[s0 + i] += (noise * 0.8f + Mathf.Sin(6.2831853f * 185f * t) * 0.4f) * amp * Mathf.Exp(-t * 22f);
            }
        }

        static void Hat(float[] buf, float start, float amp, System.Random rng)
        {
            int s0 = (int)(start * Rate), n = (int)(0.05f * Rate);
            float last = 0f;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = noise - last; // crude high-pass
                last = noise;
                buf[s0 + i] += hp * amp * Mathf.Exp(-t * 60f);
            }
        }
    }
}
