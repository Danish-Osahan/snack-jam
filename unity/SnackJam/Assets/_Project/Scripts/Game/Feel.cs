using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace SnackJam.Game
{
    /// <summary>
    /// Game feel: little synthesized sound effects (no audio files) and taptic feedback on iPhone.
    /// ponytail: sounds are generated once from simple tones; swap in recorded clips when there is an audio pass.
    /// </summary>
    public static class Feel
    {
        public enum Buzz { Light, Medium, Heavy, Success, Error }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void SJHaptic(int style);
#else
        static void SJHaptic(int style) { }
#endif

        const int Rate = 44100;
        static AudioSource src;
        static readonly Dictionary<string, AudioClip> Clips = new();

        public static void Haptic(Buzz b) => SJHaptic((int)b);

        static AudioSource music;

        /// <summary>Player settings from the pause sheet, kept between sessions.</summary>
        public static bool SoundOn
        {
            get => PlayerPrefs.GetInt("snackjam.sound", 1) == 1;
            set => PlayerPrefs.SetInt("snackjam.sound", value ? 1 : 0);
        }
        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt("snackjam.music", 1) == 1;
            set { PlayerPrefs.SetInt("snackjam.music", value ? 1 : 0); if (music != null) music.mute = !value; }
        }
        static readonly Dictionary<int, AudioClip> Songs = new();
        static int playing = -1;

        /// <summary>
        /// Background loop for a world, quiet under the effects: 0 night (slow lo-fi plucks and a soft swing),
        /// 1 snow (music-box bells over a gentle waltz-feel bass), 2 beach (steel-drum-ish melody, bouncy bass, shaker),
        /// 4 canyon (twangy E minor cowboy line, loping bass, woodblock hoofbeats),
        /// anything else the day festival tune. ponytail: each is a generated 32-beat loop (~15-20 s); swap for composed
        /// tracks in a real audio pass.
        /// </summary>
        /// <summary>The loop for a world (see <see cref="Music"/>); the park is the day festival. 8 is the menu theme.</summary>
        public const int MenuSong = 8;

        public static int SongOf(Rules.World w) => w switch
        {
            Rules.World.Snow => 1, Rules.World.Beach => 2, Rules.World.Park => 3, Rules.World.Canyon => 4,
            Rules.World.Blossom => 5, Rules.World.Harbour => 6, Rules.World.Harvest => 7, _ => 0,
        };

        public static void Music(int world = -1, bool on = true)
        {
            if (music == null)
            {
                var go = new GameObject("Music");
                Object.DontDestroyOnLoad(go);
                music = go.AddComponent<AudioSource>();
                music.loop = true;
                music.volume = 0.3f;
                music.mute = !MusicOn;
            }
            if (!on) { music.Stop(); return; }
            if (world == playing && music.isPlaying) return;
            if (!Songs.TryGetValue(world, out var clip)) Songs[world] = clip = Resources.Load<AudioClip>($"Audio/music{world}") ?? Tune(world); // recorded track if there is one
            playing = world;
            music.clip = clip;
            music.Play();
        }

        /// <summary>One song: tempo, a melody of eighth notes (0 = rest, 64 of them), a bass root per bar, and colour.</summary>
        sealed class Song
        {
            public float Bpm, Decay = 9, Bright = 0.25f, Swing;
            public int[] Mel, Bass;
            public bool Bells, Shaker, Ticks = true, Clop;
        }

        static readonly Song Day = new()
        {
            Bpm = 112,
            Mel = new[]
            {
                72, 0, 76, 79, 76, 0, 74, 72,  69, 0, 72, 74, 76, 0, 0, 0,
                72, 0, 76, 79, 81, 79, 76, 0,  74, 0, 72, 74, 72, 0, 0, 0,
                77, 0, 76, 74, 72, 0, 74, 76,  79, 0, 76, 74, 72, 0, 69, 0,
                74, 0, 76, 79, 76, 74, 72, 0,  71, 0, 74, 0, 72, 0, 0, 0,
            },
            Bass = new[] { 48, 48, 45, 45, 41, 41, 43, 43 },
        };

        static readonly Song Night = new()
        {
            Bpm = 84, Decay = 5, Bright = 0.12f, Swing = 0.12f, Ticks = false,
            Mel = new[] // A minor pentatonic, lazy and spacious
            {
                69, 0, 0, 72, 76, 0, 74, 0,  72, 0, 0, 0, 69, 0, 0, 0,
                67, 0, 0, 69, 72, 0, 74, 72,  69, 0, 0, 0, 0, 0, 0, 0,
                69, 0, 0, 72, 76, 0, 79, 0,  76, 0, 74, 0, 72, 0, 0, 0,
                74, 0, 72, 0, 69, 0, 67, 0,  69, 0, 0, 0, 0, 0, 0, 0,
            },
            Bass = new[] { 45, 45, 41, 41, 48, 48, 43, 43 },
        };

        static readonly Song Snow = new()
        {
            Bpm = 96, Decay = 6, Bright = 0.05f, Bells = true,
            Mel = new[] // music box: high, light, G major
            {
                79, 0, 83, 0, 86, 0, 83, 0,  81, 0, 79, 0, 78, 0, 0, 0,
                79, 0, 83, 0, 86, 0, 88, 0,  86, 0, 0, 0, 0, 0, 0, 0,
                84, 0, 83, 0, 81, 0, 79, 0,  81, 0, 83, 0, 79, 0, 0, 0,
                76, 0, 78, 0, 79, 0, 81, 0,  79, 0, 0, 0, 0, 0, 0, 0,
            },
            Bass = new[] { 43, 43, 40, 40, 36, 36, 38, 38 },
        };

        static readonly Song Beach = new()
        {
            Bpm = 118, Decay = 7, Bright = 0.45f, Shaker = true, Swing = 0.08f,
            Mel = new[] // F major, bouncy, steel-drum colour
            {
                77, 0, 81, 0, 84, 81, 0, 77,  79, 0, 77, 76, 77, 0, 0, 0,
                77, 0, 81, 84, 86, 0, 84, 81,  79, 0, 81, 79, 77, 0, 0, 0,
                82, 0, 81, 79, 77, 0, 79, 81,  84, 0, 81, 0, 79, 0, 77, 0,
                76, 0, 77, 79, 81, 79, 77, 0,  76, 0, 79, 0, 77, 0, 0, 0,
            },
            Bass = new[] { 41, 41, 46, 46, 48, 48, 41, 41 },
        };

        static readonly Song Canyon = new()
        {
            Bpm = 100, Decay = 4, Bright = 0.55f, Swing = 0.15f, Ticks = false, Clop = true,
            Mel = new[] // E minor pentatonic, a twangy cowboy line over a loping i-VI-VII-i
            {
                64, 0, 67, 69, 71, 0, 0, 69,  71, 0, 74, 0, 76, 0, 0, 0,
                74, 0, 71, 69, 67, 0, 69, 0,  64, 0, 0, 0, 0, 0, 0, 0,
                76, 0, 74, 0, 71, 0, 74, 76,  79, 0, 76, 0, 74, 0, 0, 0,
                71, 0, 69, 67, 69, 0, 71, 0,  64, 0, 0, 0, 0, 0, 0, 0,
            },
            Bass = new[] { 40, 40, 36, 36, 38, 38, 40, 40 },
        };

        static readonly Song Blossom = new()
        {
            Bpm = 88, Decay = 6, Bright = 0.4f, Ticks = false,
            Mel = new[] // D major pentatonic, plucked like a koto, unhurried
            {
                74, 0, 76, 0, 78, 0, 81, 0,  78, 0, 76, 0, 74, 0, 0, 0,
                71, 0, 74, 0, 76, 78, 76, 0,  74, 0, 0, 0, 0, 0, 0, 0,
                81, 0, 83, 0, 81, 0, 78, 76,  78, 0, 81, 0, 76, 0, 0, 0,
                74, 0, 71, 0, 69, 0, 71, 74,  74, 0, 0, 0, 0, 0, 0, 0,
            },
            Bass = new[] { 50, 50, 47, 47, 43, 43, 45, 45 },
        };

        static readonly Song Harbour = new()
        {
            Bpm = 104, Decay = 5, Bright = 0.3f, Swing = 0.2f,
            Mel = new[] // D dorian, a rolling sea-shanty swing
            {
                62, 0, 65, 67, 69, 0, 67, 65,  64, 0, 60, 0, 62, 0, 0, 0,
                62, 0, 65, 67, 69, 0, 72, 0,  71, 0, 69, 67, 69, 0, 0, 0,
                74, 0, 72, 69, 67, 0, 69, 71,  72, 0, 69, 0, 67, 0, 64, 0,
                65, 0, 64, 62, 60, 0, 64, 0,  62, 0, 0, 0, 0, 0, 0, 0,
            },
            Bass = new[] { 38, 38, 36, 36, 43, 43, 38, 38 },
        };

        static readonly Song Harvest = new()
        {
            Bpm = 124, Decay = 8, Bright = 0.5f, Shaker = true,
            Mel = new[] // G major hoedown, fiddle-quick
            {
                79, 81, 83, 0, 83, 81, 79, 0,  76, 79, 81, 0, 79, 0, 0, 0,
                79, 81, 83, 86, 88, 0, 86, 83,  81, 0, 83, 81, 79, 0, 0, 0,
                84, 0, 83, 81, 79, 0, 81, 83,  86, 0, 83, 0, 81, 0, 79, 0,
                76, 79, 81, 83, 81, 79, 76, 0,  79, 0, 0, 0, 0, 0, 0, 0,
            },
            Bass = new[] { 43, 43, 48, 48, 50, 50, 43, 43 },
        };

        /// <summary>Loudest sample of a world's loop (tests: audible, never clipping).</summary>
        public static float TunePeak(int world)
        {
            var c = Tune(world);
            var d = new float[c.samples];
            c.GetData(d, 0);
            var peak = 0f;
            foreach (var x in d) peak = Mathf.Max(peak, Mathf.Abs(x));
            return peak;
        }

        static AudioClip Tune(int world)
        {
            var song = world switch { 0 => Night, 1 => Snow, 2 => Beach, 4 => Canyon, 5 => Blossom, 6 => Harbour, 7 => Harvest, _ => Day };
            var beat = 60 / song.Bpm;
            var n = (int)(32 * beat * Rate);
            var data = new float[n];
            for (var i = 0; i < song.Mel.Length; i++)
            {
                if (song.Mel[i] == 0) continue;
                var at = i * beat / 2 + (i % 2 == 1 ? song.Swing * beat : 0);
                Pluck(data, at, Hz(song.Mel[i]), 0.6f, song.Bells ? 0.11f : 0.15f, song.Decay, song.Bright, song.Bells);
            }
            for (var bar = 0; bar < 8; bar++)
                for (var b = 0; b < 4; b++)
                {
                    var t0 = (bar * 4 + b) * beat;
                    var root = song.Bass[bar];
                    if (song == Snow) // waltz feel: root, then a soft chord tone
                        Pluck(data, t0, Hz(b == 0 ? root : root + (b == 2 ? 7 : 12)), beat * 0.9f, b == 0 ? 0.18f : 0.07f, 4, 0.1f, false);
                    else if (song == Canyon) // lope: root on the beat, fifth on the swung off-beat
                        Pluck(data, t0 + (b % 2) * beat * (0.5f + song.Swing), Hz(b % 2 == 0 ? root : root + 7), beat * 0.5f, 0.17f, 6, 0.2f, false);
                    else if (song == Beach || song == Harbour || song == Harvest) // bouncy root-fifth
                        Pluck(data, t0, Hz(b % 2 == 0 ? root : root + 7), beat * 0.6f, 0.17f, 8, 0.2f, false);
                    else
                        Pluck(data, t0, Hz(root), beat * 0.9f, b % 2 == 0 ? 0.2f : 0.12f, song == Night ? 2.5f : 4, 0.15f, false);
                    if (song.Ticks && b % 2 == 1) Pluck(data, t0, Hz(root + 19), 0.12f, 0.05f, 30, 0.25f, false);
                    if (song.Clop) // hoofbeats: two woodblock clicks a beat, high then low
                        for (var h = 0; h < 2; h++) Pluck(data, t0 + h * beat * (0.5f + song.Swing), h == 0 ? 1760 : 1320, 0.05f, 0.045f, 70, 0, false);
                    if (song.Shaker) for (var h = 0; h < 2; h++) Hiss(data, t0 + h * beat / 2, 0.06f, h == 1 ? 0.05f : 0.025f);
                    if (song == Night && b == 2) Hiss(data, t0, 0.12f, 0.03f); // brushed snare
                }
            var c = AudioClip.Create($"music{world}", n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static void Hiss(float[] data, float start, float dur, float vol)
        {
            var s0 = (int)(start * Rate);
            var count = (int)(dur * Rate);
            for (var i = 0; i < count && s0 + i < data.Length; i++)
            {
                var t = (float)i / Rate;
                data[s0 + i] += Noise() * Mathf.Exp(-t * 40) * vol;
            }
        }

        static float Hz(int midi) => 440f * Mathf.Pow(2, (midi - 69) / 12f);

        static void Pluck(float[] data, float start, float hz, float dur, float vol, float decay, float bright = 0.25f, bool bell = false)
        {
            var s0 = (int)(start * Rate);
            var count = (int)(dur * Rate);
            for (var i = 0; i < count && s0 + i < data.Length; i++)
            {
                var t = (float)i / Rate;
                var env = Mathf.Min(1, t / 0.005f) * Mathf.Exp(-t * decay);
                var tone = bell // music box: inharmonic partials ring like a tine
                    ? Sine(hz * t) + Sine(hz * 2.76f * t) * 0.3f * Mathf.Exp(-t * 6) + Sine(hz * 5.4f * t) * 0.12f * Mathf.Exp(-t * 12)
                    : Sine(hz * t) + Sine(hz * 2 * t) * bright + Sine(hz * 3 * t) * bright * 0.35f;
                data[s0 + i] += tone * env * vol;
            }
        }

        /// <summary>Pitch of step <paramref name="n"/> up a major pentatonic scale: rising sounds that always sound sweet.</summary>
        public static float Pentatonic(int n) => Mathf.Pow(2, (new[] { 0, 2, 4, 7, 9 }[n % 5] + 12 * (n / 5)) / 12f);

        /// <summary>Plays a named effect; <paramref name="pitch"/> shifts it (e.g. rising clinks).</summary>
        public static void Play(string name, float pitch = 1, float volume = 1)
        {
            if (!SoundOn) return;
            if (src == null)
            {
                var go = new GameObject("Feel");
                Object.DontDestroyOnLoad(go);
                src = go.AddComponent<AudioSource>();
            }
            if (!Clips.TryGetValue(name, out var clip)) Clips[name] = clip = Resources.Load<AudioClip>($"Audio/{name}") ?? Make(name); // recorded effect if there is one
            if (clip == null) return;
            src.pitch = pitch * Random.Range(0.99f, 1.01f); // tiny wobble only, so scales stay in tune
            src.PlayOneShot(clip, volume);
        }

        static AudioClip Make(string name) => name switch
        {
            "click" => Clip(name, 0.08f, (t, d) => (Sine(988 * t) + Sine(1976 * t) * 0.2f) * Soft(t, d, 0.002f, 55) * 0.22f), // soft button pop
            "blocked" => Clip(name, 0.18f, (t, d) => Tri(Sweep(t, d, 150, 95)) * Env(t, d, 0.005f) * 0.5f),
            "park" => Clip(name, 0.22f, (t, d) => (Sine(Sweep(t, d, 196, 165)) + Sine(880 * t) * 0.2f * Mathf.Exp(-t * 60)) * Soft(t, d, 0.005f, 18) * 0.45f), // thump with a woody tick
            "coin" => Clip(name, 0.4f, (t, d) => (Sine(1568 * t) + Sine(3136 * t) * 0.25f * Mathf.Exp(-t * 12) + Sine(4700 * t) * 0.08f * Mathf.Exp(-t * 40)) * Soft(t, d, 0.003f, 10) * 0.2f), // bright bell, soft edge
            "clink" => Clip(name, 0.3f, (t, d) => (Sine(1047 * t) + Sine(2094 * t) * 0.3f * Mathf.Exp(-t * 25) + Sine(3140 * t) * 0.1f * Mathf.Exp(-t * 60)) * Soft(t, d, 0.003f, 15) * 0.26f), // kalimba pluck
            "depart" => Clip(name, 0.6f, (t, d) => Hush() * Mathf.Pow(Mathf.Sin(Mathf.PI * t / d), 2) * 0.3f), // gentle whoosh
            "happy" => Clip(name, 0.6f, (t, d) => Sine(1047 * t) * Soft(t, d, 0.004f, 8) * 0.2f
                                                    + (t < 0.11f ? 0 : Sine(1568 * t) * Soft(t - 0.11f, d, 0.004f, 7) * 0.17f)), // two soft bells, a fifth apart
            "sad" => Clip(name, 0.32f, (t, d) => Tri(Sweep(t, d, 440, 300)) * Env(t, d, 0.01f) * 0.3f),
            "combo" => Clip(name, 0.3f, (t, d) => Sine(Sweep(t, d, 880, 1760)) * Env(t, d, 0.005f) * 0.25f),
            "win" => Clip(name, 1.8f, (t, d) =>
            {
                // fanfare: a quick arpeggio up, then a held major chord with a little sparkle on top
                var notes = new[] { 523f, 659f, 784f, 1047f };
                var i = Mathf.Min(3, (int)(t / 0.12f));
                var lt = t - i * 0.12f;
                var arp = Sine(notes[i] * t) * Mathf.Exp(-lt * (i == 3 ? 2 : 10)) * 0.28f;
                var ct = t - 0.5f;
                var chord = ct < 0 ? 0 : (Sine(523 * t) + Sine(659 * t) + Sine(784 * t)) * Mathf.Exp(-ct * 1.6f) * 0.11f;
                var sparkle = ct < 0 ? 0 : Sine(2093 * t) * Mathf.Exp(-((ct * 8) % 1) * 6) * Mathf.Exp(-ct * 2) * 0.05f;
                return arp + chord + sparkle;
            }),
            "bump" => Clip(name, 0.22f, (t, d) => (Sine(Sweep(t, d, 140, 70)) * 0.7f + Noise() * 0.25f * Mathf.Exp(-t * 40)) * Env(t, d, 0.002f) * 0.7f
                                                    + Sine(Sweep(t, d, 1500, 1100)) * Mathf.Exp(-t * 25) * 0.08f), // thud and a little squeak
            "munch" => Clip(name, 0.36f, (t, d) =>
            {
                var k = (int)(t / 0.12f); // three crunchy bites
                var lt = t - k * 0.12f;
                return Noise() * Mathf.Exp(-lt * 35) * 0.3f * (k < 3 ? 1 : 0);
            }),
            "yum" => Clip(name, 0.5f, (t, d) => Sine(Sweep(t, d, 520, 880) ) * Env(t, d, 0.01f) * 0.28f + Sine(1320 * t) * Mathf.Exp(-t * 6) * 0.1f * (t > 0.25f ? 1 : 0)),
            "hmm" => Clip(name, 0.5f, (t, d) => Tri(220 * t + 0.6f * Mathf.Sin(2 * Mathf.PI * 6 * t)) * Env(t, d, 0.03f) * 0.22f),
            "lose" => Clip(name, 0.7f, (t, d) => Tri(Sweep(t, d, 392, 196)) * Env(t, d, 0.01f) * 0.3f),
            _ => null,
        };

        delegate float Wave(float t, float d);

        static AudioClip Clip(string name, float dur, Wave f)
        {
            var n = (int)(dur * Rate);
            var data = new float[n];
            for (var i = 0; i < n; i++) data[i] = f((float)i / Rate, dur);
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        // Phase helpers: Sweep returns the accumulated phase (in cycles) of a linear frequency glide.
        static float Sweep(float t, float d, float f0, float f1) => f0 * t + (f1 - f0) * t * t / (2 * d);
        static float Sine(float cycles) => Mathf.Sin(2 * Mathf.PI * cycles);
        static float Tri(float cycles) => 1 - 4 * Mathf.Abs(cycles - Mathf.Floor(cycles + 0.5f));
        static float Noise() => Random.value * 2 - 1;
        static float Env(float t, float d, float attack) => Mathf.Min(1, t / attack) * Mathf.Pow(1 - t / d, 2);
        // A gentle attack, an exponential ring-out, and a fade to zero at the clip's end so nothing clicks.
        static float Soft(float t, float d, float attack, float decay) => Mathf.Min(1, t / attack) * Mathf.Exp(-t * decay) * Mathf.Min(1, (d - t) * 40);
        static float hush;
        static float Hush() => hush += (Noise() - hush) * 0.12f; // low-passed noise: air, not hiss
    }
}
