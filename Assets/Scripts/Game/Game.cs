using UnityEngine;

namespace SkyHoops
{
    /// <summary>Entry point and rules. The only MonoBehaviour; it creates and updates everything else.</summary>
    public class Game : MonoBehaviour
    {
        enum State { Title, Playing, Paused, Over }

        const int MaxLives = 3;
        const float StartAltitude = 120f;
        const string BestKey = "best", PitchKey = "pullToClimb";
        static readonly Color Good = new Color(1f, .93f, .45f), Bad = new Color(1f, .45f, .38f);

        readonly FlightModel flight = new FlightModel();
        readonly Guns guns = new Guns();
        GunView gunView;
        ControlStick stick;
        PlaneView plane;
        HoopField hoops;
        WorldView world;
        Hud hud;
        Sfx sfx;
        Camera view;
        Transform splash;
        MeshRenderer splashRenderer;

        State state;
        int score, best, streak, passed, lives;
        bool pullToClimb, crashed, taughtBalloons;
        float overTime, splashTime = 1f, warnTime;

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.antiAliasing = 2;
            CapResolution(1080);

            best = PlayerPrefs.GetInt(BestKey, 0);
            pullToClimb = PlayerPrefs.GetInt(PitchKey, 1) == 1;

            Art.SetGlobals();
            RenderSettings.skybox = Art.Load("Sky");
            RenderSettings.fog = false;

            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            cam.transform.SetParent(transform, false);
            cam.AddComponent<AudioListener>();
            view = cam.AddComponent<Camera>();
            view.fieldOfView = 58f;
            view.nearClipPlane = .5f;
            view.farClipPlane = 1800f;
            view.allowHDR = false;
            view.clearFlags = CameraClearFlags.Skybox;

            world = new WorldView(transform);
            hoops = new HoopField(transform);
            plane = new PlaneView(transform, view);
            stick = new ControlStick(transform, view, p => hud.HitFire(p));
            gunView = new GunView(transform, guns);
            hud = new Hud(transform, MaxLives);
            sfx = new Sfx(gameObject);
            splashRenderer = Art.Spawn("Splash", Models.Cloud(1).ToMesh("Splash"), Art.Lit(Color.white, 0f, .4f), transform);
            splash = splashRenderer.transform;
            splashRenderer.enabled = false;

            hud.SetPitchMode(pullToClimb);
            ShowTitle();
        }

        /// <summary>High-density phones gain little from native resolution but pay for every pixel.</summary>
        static void CapResolution(int maxShortSide)
        {
            if (!Application.isMobilePlatform) return;
            int w = Mathf.Max(Screen.width, Screen.height), h = Mathf.Min(Screen.width, Screen.height);
            if (h > maxShortSide) Screen.SetResolution(Mathf.RoundToInt(w * (float)maxShortSide / h), maxShortSide, true);
        }

        // ---------------------------------------------------------------- state changes

        void ResetFlight()
        {
            score = streak = passed = 0;
            lives = MaxLives;
            crashed = taughtBalloons = false;
            guns.Clear();
            warnTime = 0f;
            flight.Reset(new Vector3(0, StartAltitude, 0), Course.SpeedAt(0));
            hoops.Restart(new Course(System.Environment.TickCount), flight.Position, 0f);
            plane.Visible = true;
            plane.Snap(flight);
            stick.Release();
            hud.SetScore(0, 1);
            hud.SetLives(lives);
            hud.ClearFlash();
        }

        void ShowTitle()
        {
            ResetFlight();
            state = State.Title;
            hud.SetPlaying(false);
            hud.SetScoreVisible(false);
            hud.ShowMenu("SKY HOOPS", "Swipe anywhere to steer. Hold FIRE to shoot balloons.\nTap to fly" + (best > 0 ? "     Best " + best : ""));
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        void StartGame()
        {
            ResetFlight();
            state = State.Playing;
            hud.HideMenu();
            hud.SetPlaying(true);
            hud.SetScoreVisible(true);
            sfx.Start();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void Pause()
        {
            if (state != State.Playing) return;
            state = State.Paused;
            stick.Release();
            sfx.Click();
            hud.SetPlaying(false);
            hud.ShowMenu("PAUSED", "Tap to continue");
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        void Resume()
        {
            state = State.Playing;
            sfx.Click();
            hud.HideMenu();
            hud.SetPlaying(true);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void EndGame()
        {
            bool record = score > best;
            if (record)
            {
                best = score;
                PlayerPrefs.SetInt(BestKey, best);
                PlayerPrefs.Save();
            }
            state = State.Over;
            sfx.GameOver(record);
            overTime = 0f;
            stick.Release();
            hud.SetPlaying(false);
            hud.ShowArrow(null);
            hud.ClearFlash();
            hud.ShowMenu(crashed ? "CRASHED" : "GAME OVER",
                (record ? "New best: " + score : "Score " + score + "   Best " + best) + "\nTap to fly again");
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        void OnApplicationPause(bool paused) { if (paused) Pause(); }
        void OnApplicationFocus(bool focused)
        {
            if (!Application.isMobilePlatform) return;
            if (focused) KeepEdgeSwipes();
            else Pause();
        }

        /// <summary>
        /// Android 10+ treats a swipe in from the side of the screen as "back". Steering uses those swipes, so ask to keep them.
        /// </summary>
        static void KeepEdgeSwipes()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                if (version.GetStatic<int>("SDK_INT") < 29) return;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    using (activity)
                    using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                    using (var decor = window.Call<AndroidJavaObject>("getDecorView"))
                    using (var all = new AndroidJavaObject("android.graphics.Rect", 0, 0, decor.Call<int>("getWidth"), decor.Call<int>("getHeight")))
                    using (var list = new AndroidJavaObject("java.util.ArrayList"))
                    {
                        list.Call<bool>("add", all);
                        decor.Call("setSystemGestureExclusionRects", list);
                    }
                }));
            }
#endif
        }

        // ---------------------------------------------------------------- frame

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            HandleTaps();

            if (state == State.Paused)
            {
                hud.Tick(dt);
                sfx.Engine(flight, 0f, dt);
                return;
            }

            float x = 0f, climb = 0f;
            if (state == State.Title)
            {
                // The demo moves the real stick, which shows the player how it works.
                Autopilot.Steer(flight, hoops.BalloonWaiting ? hoops.Current.Balloon : hoops.Current.Position, out x, out climb);
                stick.Tick(dt, new Vector2(x, pullToClimb ? -climb : climb));
            }
            else
            {
                if (state == State.Playing) stick.Tick(dt);
                else stick.Tick(dt, Vector2.zero);
                x = stick.Value.x;
                climb = pullToClimb ? -stick.Value.y : stick.Value.y;
            }

            Vector3 before = flight.Position;
            if (!crashed)
            {
                flight.Speed = FlightModel.Damp(flight.Speed, Course.SpeedAt(passed), .8f, dt);
                flight.Step(x, climb, dt);
            }

            TickGuns(dt);
            if (state == State.Playing) CheckBalloon();
            if (state == State.Playing) CheckHoop(before);
            else if (state == State.Title && Course.Test(before, flight.Position, hoops.Current) != Crossing.None)
                hoops.Advance(true);
            if (state == State.Playing) CheckGround(dt);
            if (state == State.Over) overTime += dt;

            plane.Tick(flight, dt);
            gunView.Tick(guns, flight, dt);
            hoops.Tick(dt);
            world.Tick(flight.Position);
            TickSplash(dt);
            if (state == State.Playing)
            {
                hud.ShowArrow(view.WorldToViewportPoint(hoops.Current.Position));
                ShowSight();
            }
            hud.Tick(dt);
            sfx.Engine(flight, crashed ? 0f : state == State.Playing ? .42f : .2f, dt);
        }

        void HandleTaps()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) // Android back
            {
                if (state == State.Playing) Pause();
                else if (state == State.Title) Application.Quit();
                else ShowTitle();
                return;
            }

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && Tap(t.position)) return;
            }
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.touchCount == 0 && Input.GetMouseButtonDown(0)) Tap(Input.mousePosition);
            else if (state != State.Playing && Input.GetKeyDown(KeyCode.Space)) Tap(new Vector2(Screen.width * .5f, Screen.height * .5f));
#endif
        }

        bool Tap(Vector2 at)
        {
            if (state == State.Playing)
            {
                if (!hud.HitPause(at)) return false;
                Pause();
                return true;
            }
            if (hud.HitPitch(at))
            {
                pullToClimb = !pullToClimb;
                sfx.Click();
                PlayerPrefs.SetInt(PitchKey, pullToClimb ? 1 : 0);
                PlayerPrefs.Save();
                hud.SetPitchMode(pullToClimb);
                return true;
            }
            if (state == State.Paused) Resume();
            // The short delay stops a thumb that is still steering from skipping the result.
            else if (state == State.Title || overTime > .8f) StartGame();
            return true;
        }

        void TickGuns(float dt)
        {
            Vector3? target = hoops.Target;
            // The title demo shoots for itself.
            bool trigger = state == State.Playing ? stick.Trigger
                : state == State.Title && target.HasValue && Guns.Locked(flight, target.Value);
            bool hit = guns.Step(flight, trigger, target, dt, out bool fired);
            if (state == State.Playing) hud.SetFiring(trigger);
            if (fired)
            {
                gunView.Fired();
                if (state == State.Playing) sfx.Gun();
            }
            if (!hit || state == State.Over) return;

            gunView.Burst(target.Value);
            hoops.PopBalloon();
            if (state != State.Playing) return;
            int points = 20 * Multiplier;
            score += points;
            hud.SetScore(score, Multiplier);
            hud.Flash("POP!  +" + points, Good);
            sfx.Pop();
        }

        /// <summary>A balloon that the plane reaches without shooting it costs a life.</summary>
        void CheckBalloon()
        {
            if (!hoops.BalloonWaiting) return;
            Hoop hoop = hoops.Current;
            Vector3 past = flight.Position - hoop.Balloon;
            float distance = past.magnitude;
            if (distance < Course.BalloonRadius + 2f)
            {
                gunView.Burst(hoop.Balloon);
                hoops.PopBalloon();
                sfx.Pop();
                plane.Shake(1.5f);
                LoseLife("SHOOT IT, DON'T HIT IT");
            }
            else if (Vector3.Dot(past, hoop.Normal) >= 0f)
            {
                hoops.LetBalloonGo();
                LoseLife("BALLOON GOT AWAY");
            }
            else if (!taughtBalloons && distance < Guns.Range)
            {
                taughtBalloons = true;
                hud.Flash("SHOOT THE BALLOON", Good);
            }
        }

        void ShowSight()
        {
            Vector3? target = hoops.Target;
            bool near = target.HasValue && (target.Value - flight.Position).magnitude < Guns.Range;
            if (near || stick.Trigger)
                hud.ShowSight(view.WorldToViewportPoint(flight.Position + flight.Forward * 150f), near && Guns.Locked(flight, target.Value));
            else hud.ShowSight(null, false);
        }

        /// <returns>True if that was the last one.</returns>
        bool LoseLife(string message)
        {
            streak = 0;
            lives--;
            hud.SetScore(score, 1);
            hud.SetLives(lives);
            hud.Flash(message, Bad);
            sfx.Miss();
            if (lives > 0) return false;
            EndGame();
            return true;
        }

        void CheckHoop(Vector3 before)
        {
            Hoop hoop = hoops.Current;
            Crossing crossing = Course.Test(before, flight.Position, hoop);
            bool lost = (flight.Position - hoop.Position).sqrMagnitude > 420f * 420f;
            if (crossing == Crossing.Through)
            {
                passed++;
                streak++;
                int multiplier = Multiplier;
                if (streak % 5 == 0 && streak <= 20) sfx.StreakUp();
                bool perfect = (flight.Position - hoop.Position).magnitude < hoop.Radius * .4f;
                int points = (10 + (perfect ? 5 : 0)) * (hoop.Gold ? 3 : 1) * multiplier;
                score += points;
                hud.SetScore(score, multiplier);
                hud.Flash((hoop.Gold ? "GOLD  +" : perfect ? "PERFECT  +" : "+") + points, Good);
                sfx.Hoop(hoop.Gold, streak);
                hoops.Advance(true);
            }
            else if (crossing == Crossing.Missed || lost)
            {
                hoops.Advance(false);
                if (LoseLife("MISSED")) return;

                // If the next hoop is no longer reachable, lay a fresh course ahead of the plane.
                Vector3 to = hoops.Current.Position - flight.Position;
                if (lost || to.magnitude < 60f || Vector3.Angle(to, flight.Forward) > 50f)
                    hoops.Realign(flight.Position, flight.Yaw);
            }
        }

        int Multiplier => Mathf.Min(5, 1 + streak / 5);

        void CheckGround(float dt)
        {
            if (state != State.Playing) return; // the last life may have just gone
            float clearance = flight.Position.y - WorldLayout.HeightAt(flight.Position);
            if (clearance < 1.4f)
            {
                crashed = true;
                plane.Visible = false;
                plane.Shake(2.5f);
                sfx.Crash();
                splash.position = flight.Position;
                splashTime = 0f;
                splashRenderer.enabled = true;
                EndGame();
                return;
            }
            warnTime -= dt;
            if (clearance < 28f && flight.Pitch < 2f && warnTime <= 0f)
            {
                hud.Flash("TOO LOW", Bad);
                sfx.Warning();
                warnTime = 1.2f;
            }
        }

        void TickSplash(float dt)
        {
            if (splashTime >= 1f) return;
            splashTime = Mathf.Min(1f, splashTime + dt * 1.1f);
            splash.localScale = Vector3.one * (Mathf.Sin(splashTime * Mathf.PI) * .35f + .001f);
            splashRenderer.enabled = splashTime < 1f;
        }
    }
}
