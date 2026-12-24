using UnityEngine;

namespace SkyHoops
{
    /// <summary>Plays the sounds, which are generated once at start-up.</summary>
    public class Sfx
    {
        readonly AudioSource engine, wind, effects, tuned, guns;
        readonly AudioClip gun, pop, chime, gold, streakUp, miss, crash, warning, click, start, gameOver, record;
        float engineLevel, windLevel, throttle = 1f;

        public Sfx(GameObject host)
        {
            engine = Source(host);
            wind = Source(host);
            effects = Source(host);
            tuned = Source(host); // pitch is per source, so hoops and guns get their own
            guns = Source(host);

            Loop(engine, "Engine", Sounds.Engine());
            Loop(wind, "Wind", Sounds.Wind());
            gun = Clip("Gun", Sounds.Gun());
            pop = Clip("Pop", Sounds.Pop());
            chime = Clip("Chime", Sounds.Chime());
            gold = Clip("Gold", Sounds.GoldChime());
            streakUp = Clip("Streak", Sounds.StreakUp());
            miss = Clip("Miss", Sounds.Miss());
            crash = Clip("Crash", Sounds.Crash());
            warning = Clip("Warning", Sounds.Warning());
            click = Clip("Click", Sounds.Click());
            start = Clip("Start", Sounds.Start());
            gameOver = Clip("Game Over", Sounds.GameOver());
            record = Clip("Record", Sounds.Record());
        }

        public void Gun()
        {
            guns.pitch = Random.Range(.93f, 1.07f);
            guns.PlayOneShot(gun, .5f);
        }

        public void Hoop(bool isGold, int streak)
        {
            tuned.pitch = 1f + Mathf.Min(streak, 10) * .03f; // rises with the streak
            tuned.PlayOneShot(isGold ? gold : chime, .7f);
        }

        public void Pop() => effects.PlayOneShot(pop, 1f);
        public void StreakUp() => effects.PlayOneShot(streakUp, .55f);
        public void Miss() => effects.PlayOneShot(miss, .7f);
        public void Crash() => effects.PlayOneShot(crash, 1f);
        public void Warning() => effects.PlayOneShot(warning, .6f);
        public void Click() => effects.PlayOneShot(click, .7f);
        public void Start() => effects.PlayOneShot(start, .6f);
        public void GameOver(bool isRecord) => effects.PlayOneShot(isRecord ? record : gameOver, .7f);

        /// <summary>The engine strains in a climb and races in a dive, when the wind also picks up.</summary>
        public void Engine(FlightModel f, float volume, float dt)
        {
            float pace = Mathf.InverseLerp(34f, 60f, f.Speed), climb = f.Pitch / FlightModel.MaxPitch;
            throttle = FlightModel.Damp(throttle, Mathf.Lerp(.95f, 1.4f, pace) - climb * .16f + Mathf.Abs(f.Roll) * .0008f, 5f, dt);
            engineLevel = FlightModel.Damp(engineLevel, volume * (1f + .2f * climb), 8f, dt);
            windLevel = FlightModel.Damp(windLevel, volume * (.22f + .25f * pace + .45f * Mathf.Max(0f, -climb)), 6f, dt);
            engine.pitch = throttle;
            engine.volume = engineLevel;
            wind.volume = windLevel;
        }

        static AudioSource Source(GameObject host)
        {
            var s = host.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        static void Loop(AudioSource source, string name, float[] data)
        {
            source.clip = Clip(name, data);
            source.loop = true;
            source.volume = 0f;
            source.Play();
        }

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Sounds.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
