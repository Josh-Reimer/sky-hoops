using UnityEngine;

namespace SkyHoops
{
    /// <summary>Synthesised sound effects, created once at start-up.</summary>
    public class Sfx
    {
        const int Rate = 22050;
        readonly AudioSource engine, effects;
        readonly AudioClip chime, goldChime, miss, crash;

        public Sfx(GameObject host)
        {
            engine = host.AddComponent<AudioSource>();
            effects = host.AddComponent<AudioSource>();
            engine.spatialBlend = effects.spatialBlend = 0f;

            var random = new System.Random(1);
            float Noise() => (float)random.NextDouble() * 2f - 1f;
            float Tone(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);

            // Whole numbers of cycles in one second, so the loop has no click.
            engine.clip = Make("Engine", 1f, t =>
                (Tone(62, t) * .45f + Tone(124, t) * .28f + Tone(186, t) * .16f + Tone(310, t) * .07f) * (.75f + .25f * Tone(31, t)));
            engine.loop = true;
            engine.volume = 0f;
            engine.Play();

            chime = Make("Chime", .55f, t => (Tone(880, t) * Decay(t, 7f) + (t > .08f ? Tone(1318.5f, t) * Decay(t - .08f, 6f) : 0f)) * .4f);
            goldChime = Make("Gold", .8f, t => (Tone(1046.5f, t) * Decay(t, 7f) + (t > .08f ? Tone(1318.5f, t) * Decay(t - .08f, 6f) : 0f)
                + (t > .16f ? Tone(1568f, t) * Decay(t - .16f, 5f) : 0f)) * .33f);
            miss = Make("Miss", .45f, t => (Tone(196, t) + Tone(147, t)) * .35f * Decay(t, 5f));
            float low = 0f;
            crash = Make("Crash", 1.1f, t => (low = low * .8f + Noise() * .2f) * 1.8f * Decay(t, 3.5f));
        }

        public void Hoop(bool gold, int streak)
        {
            effects.pitch = 1f + Mathf.Min(streak, 10) * .03f; // rises with the streak
            effects.PlayOneShot(gold ? goldChime : chime, .7f);
        }

        public void Miss() { effects.pitch = 1f; effects.PlayOneShot(miss, .8f); }
        public void Crash() { effects.pitch = 1f; effects.PlayOneShot(crash); }

        public void Engine(float speed, float pitch, float volume)
        {
            engine.pitch = Mathf.Lerp(.85f, 1.35f, (speed - 34f) / 26f) + pitch * .003f;
            engine.volume = volume;
        }

        static float Decay(float t, float rate) => Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * rate);

        static AudioClip Make(string name, float seconds, System.Func<float, float> wave)
        {
            var data = new float[(int)(Rate * seconds)];
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
