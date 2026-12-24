using System;
using UnityEngine;

namespace SkyHoops
{
    /// <summary>
    /// Every sound in the game as raw samples, generated in code. No engine calls, so they can be checked outside Unity.
    /// Phone speakers play almost nothing below 300 Hz, so each sound carries most of its energy above that.
    /// </summary>
    public static class Sounds
    {
        public const int Rate = 22050;

        // ---------------------------------------------------------------- loops

        /// <summary>
        /// Piston engine. All partials are whole numbers of hertz, so a one-second loop joins without a click.
        /// </summary>
        public static float[] Engine()
        {
            const int firing = 46, partials = 44;
            var random = new System.Random(5);
            var phase = new float[partials + 1];
            for (int k = 1; k <= partials; k++) phase[k] = (float)random.NextDouble() * 6.283f;
            float[] hiss = NoiseLoop(1f, 700f, 2600f, 9);
            return Normalise(Render(1f, (t, i) =>
            {
                float s = 0f;
                for (int k = 1; k <= partials; k++)
                {
                    float hz = k * firing;
                    // Two broad resonances: the body of the engine, and the exhaust bark that a phone can reproduce.
                    float level = .55f * Bump(hz, 110f, 90f) + 1f * Bump(hz, 520f, 230f) + .35f * Bump(hz, 1250f, 420f);
                    s += level * Mathf.Sin(6.2831853f * hz * t + phase[k]);
                }
                float beat = .5f + .5f * Tone(firing / 2, t); // alternate cylinders sound different
                float propeller = .88f + .12f * Tone(11, t);
                return (s * (.72f + .28f * beat) + hiss[i] * 1.5f * beat) * propeller;
            }), .9f);
        }

        /// <summary>Air rushing past; louder in a dive.</summary>
        public static float[] Wind() => Normalise(NoiseLoop(2f, 350f, 1500f, 21), .8f);

        // ---------------------------------------------------------------- guns and balloons

        public static float[] Gun()
        {
            var crack = new Band(900f, 4200f, 31);
            return Normalise(Render(.16f, (t, i) =>
                crack.Next() * Decay(t, 38f) * 2.2f + Sweep(420f, 130f, 30f, t) * Decay(t, 26f) * .8f), .9f);
        }

        public static float[] Pop()
        {
            var snap = new Band(500f, 6000f, 41);
            var flutter = new Band(700f, 2400f, 43);
            return Normalise(Render(.42f, (t, i) =>
                snap.Next() * Decay(t, 45f) * 3f + Sweep(900f, 240f, 24f, t) * Decay(t, 20f) * .9f
                + (t > .05f ? flutter.Next() * Decay(t - .05f, 11f) * (.5f + .5f * Tone(38, t)) * .7f : 0f)), .95f);
        }

        // ---------------------------------------------------------------- hoops and game events

        public static float[] Chime() => Notes(.6f, 7f, .08f, 880f, 1318.5f);
        public static float[] GoldChime() => Notes(.9f, 6f, .08f, 1046.5f, 1318.5f, 1568f, 2093f);
        public static float[] StreakUp() => Notes(.7f, 9f, .06f, 784f, 988f, 1175f, 1568f);
        public static float[] Start() => Notes(.8f, 7f, .11f, 523.3f, 659.3f, 784f);
        public static float[] GameOver() => Notes(1.5f, 4f, .24f, 523.3f, 440f, 349.2f, 261.6f);
        public static float[] Record() => Notes(1.6f, 5f, .13f, 523.3f, 659.3f, 784f, 1046.5f, 1318.5f);
        public static float[] Click() => Normalise(Render(.06f, (t, i) => Sweep(1500f, 900f, 40f, t) * Decay(t, 70f)), .6f);

        public static float[] Miss() => Normalise(Render(.5f, (t, i) =>
            (Square(Slide(330f, 165f, 5f, t)) * .6f + Square(Slide(247f, 123f, 5f, t)) * .4f) * Decay(t, 5.5f)), .7f);

        public static float[] Warning() => Normalise(Render(.42f, (t, i) =>
            t % .21f < .13f ? (Tone(988, t) + .3f * Tone(1976, t)) * Mathf.Min(1f, t % .21f * 200f, (.13f - t % .21f) * 200f) : 0f), .7f);

        public static float[] Crash()
        {
            var blast = new Band(120f, 1500f, 51);
            var spray = new Band(1200f, 5000f, 53);
            return Normalise(Render(1.6f, (t, i) =>
                blast.Next() * Decay(t, 4f) * 2.4f + Sweep(240f, 50f, 7f, t) * Decay(t, 6f)
                + spray.Next() * Mathf.Min(1f, t * 6f) * Decay(t, 2.6f) * .9f), .95f);
        }

        // ---------------------------------------------------------------- building blocks

        static float[] Render(float seconds, Func<float, int, float> wave)
        {
            var data = new float[(int)(Rate * seconds)];
            for (int i = 0; i < data.Length; i++) data[i] = wave(i / (float)Rate, i);
            return data;
        }

        static float[] Normalise(float[] data, float peak)
        {
            float max = 1e-6f;
            foreach (float s in data) max = Mathf.Max(max, Mathf.Abs(s));
            for (int i = 0; i < data.Length; i++) data[i] *= peak / max;
            return data;
        }

        /// <summary>Bell-like notes, each starting a little after the last.</summary>
        static float[] Notes(float seconds, float decay, float gap, params float[] hz)
        {
            float[] data = Render(seconds, (t, i) =>
            {
                float s = 0f;
                for (int n = 0; n < hz.Length; n++)
                {
                    float at = t - n * gap;
                    if (at > 0f) s += (Tone(hz[n], at) + .25f * Tone(hz[n] * 2f, at) * Decay(at, 8f)) * Decay(at, decay);
                }
                return s;
            });
            // Fade out the last few milliseconds so the cut-off can't be heard.
            int fade = Rate / 50;
            for (int i = 0; i < fade; i++) data[data.Length - 1 - i] *= i / (float)fade;
            return Normalise(data, .8f);
        }

        static float[] NoiseLoop(float seconds, float low, float high, int seed)
        {
            int n = (int)(Rate * seconds), overlap = Rate / 5;
            var band = new Band(low, high, seed);
            var raw = new float[n + overlap];
            for (int i = 0; i < raw.Length; i++) raw[i] = band.Next();
            var data = new float[n];
            Array.Copy(raw, data, n);
            // Blend the start into what would have followed the end.
            for (int i = 0; i < overlap; i++)
            {
                float a = i / (float)overlap;
                data[i] = raw[i] * Mathf.Sqrt(a) + raw[n + i] * Mathf.Sqrt(1f - a);
            }
            return data;
        }

        /// <summary>White noise limited to a frequency range.</summary>
        class Band
        {
            readonly System.Random random;
            readonly float a, b;
            float high1, high2, low;
            public Band(float lowHz, float highHz, int seed)
            {
                random = new System.Random(seed);
                a = 1f - Mathf.Exp(-6.2831853f * highHz / Rate);
                b = 1f - Mathf.Exp(-6.2831853f * lowHz / Rate);
            }
            public float Next()
            {
                high1 += a * ((float)random.NextDouble() * 2f - 1f - high1);
                high2 += a * (high1 - high2);
                low += b * (high2 - low);
                return high2 - low;
            }
        }

        static float Tone(float hz, float t) => Mathf.Sin(6.2831853f * hz * t);
        static float Bump(float x, float center, float width) => Mathf.Exp(-(x - center) * (x - center) / (2f * width * width));
        static float Decay(float t, float rate) => Mathf.Min(1f, t * 700f) * Mathf.Exp(-t * rate);

        /// <summary>Cycles completed by a pitch that falls from one frequency towards another.</summary>
        static float Slide(float from, float to, float rate, float t) => to * t + (from - to) * (1f - Mathf.Exp(-rate * t)) / rate;
        static float Sweep(float from, float to, float rate, float t) => Mathf.Sin(6.2831853f * Slide(from, to, rate, t));
        static float Square(float cycles) => (float)Math.Tanh(3f * Mathf.Sin(6.2831853f * cycles));
    }
}
