using UnityEngine;
using UnityEngine.UI;

namespace SkyHoops
{
    /// <summary>All on-screen text and buttons. Text only changes when its value does, to avoid per-frame garbage.</summary>
    public class Hud
    {
        readonly RectTransform canvas, safe, arrow, pauseButton, pitchButton, fireButton, sight;
        readonly Text score, streak, title, subtitle, pitchLabel, flash;
        readonly RawImage fireDisc, sightImage;
        readonly GameObject menu;
        readonly RawImage[] lives;
        readonly Font font;
        float flashTime;
        Rect lastSafe;

        public Hud(Transform parent, int maxLives)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("HUD");
            go.transform.SetParent(parent, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            canvas = (RectTransform)go.transform;
            safe = Rect("Safe Area", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Vector2 topLeft = new Vector2(0, 1), topRight = Vector2.one, middle = new Vector2(.5f, .5f);

            score = Label("Score", safe, topLeft, new Vector2(300, -80), new Vector2(520, 110), 84, TextAnchor.MiddleLeft);
            streak = Label("Streak", safe, topLeft, new Vector2(300, -155), new Vector2(520, 60), 42, TextAnchor.MiddleLeft);
            streak.color = new Color(1f, .87f, .35f);

            Texture2D disc = Shape((x, y) => x * x + y * y < .85f);
            lives = new RawImage[maxLives];
            for (int i = 0; i < maxLives; i++)
                lives[i] = Picture("Life", safe, disc, topRight, new Vector2(-230 - i * 62, -80), 46);

            Texture2D bars = Shape((x, y) => Mathf.Abs(y) < .75f && Mathf.Abs(Mathf.Abs(x) - .4f) < .2f);
            pauseButton = Picture("Pause", safe, bars, topRight, new Vector2(-90, -80), 64).rectTransform;

            fireDisc = Picture("Fire", safe, disc, new Vector2(1, 0), new Vector2(-190, 190), 250);
            fireButton = fireDisc.rectTransform;
            Label("Fire Label", fireButton, middle, Vector2.zero, new Vector2(250, 100), 56, TextAnchor.MiddleCenter).text = "FIRE";

            // Ring with four ticks.
            Texture2D cross = Shape((x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y);
                return r > .58f && r < .70f || r > .42f && r < .95f && Mathf.Min(Mathf.Abs(x), Mathf.Abs(y)) < .06f;
            });
            sightImage = Picture("Gun Sight", canvas, cross, middle, Vector2.zero, 120);
            sight = sightImage.rectTransform;

            Texture2D triangle = Shape((x, y) => y > -.8f && Mathf.Abs(x) < (.9f - y) * .48f);
            RawImage pointer = Picture("Hoop Arrow", canvas, triangle, middle, Vector2.zero, 84);
            pointer.color = new Color(1f, .5f, .12f);
            arrow = pointer.rectTransform;

            flash = Label("Flash", safe, new Vector2(.5f, .82f), Vector2.zero, new Vector2(1200, 110), 68, TextAnchor.MiddleCenter);

            menu = Rect("Menu", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            title = Label("Title", menu.transform, new Vector2(.5f, .84f), Vector2.zero, new Vector2(1500, 170), 130, TextAnchor.MiddleCenter);
            subtitle = Label("Subtitle", menu.transform, new Vector2(.5f, .70f), Vector2.zero, new Vector2(1500, 130), 50, TextAnchor.MiddleCenter);

            pitchButton = Rect("Pitch Setting", menu.transform, Vector2.zero, Vector2.zero, new Vector2(290, 110), new Vector2(480, 130));
            pitchButton.gameObject.AddComponent<Image>().color = new Color(.06f, .13f, .24f, .72f);
            pitchLabel = Label("Label", pitchButton, middle, Vector2.zero, new Vector2(460, 120), 36, TextAnchor.MiddleCenter);
            ShowArrow(null);
            ShowSight(null, false);
        }

        // ---- state

        public void SetScore(int value, int multiplier)
        {
            score.text = value.ToString();
            streak.text = multiplier > 1 ? "x" + multiplier + " streak" : "";
        }

        public void SetLives(int count)
        {
            for (int i = 0; i < lives.Length; i++)
                lives[i].color = i < count ? new Color(1f, .36f, .3f) : new Color(1, 1, 1, .25f);
        }

        public void ShowMenu(string heading, string detail)
        {
            menu.SetActive(true);
            title.text = heading;
            subtitle.text = detail;
        }

        public void HideMenu() => menu.SetActive(false);

        public void SetPlaying(bool playing)
        {
            pauseButton.gameObject.SetActive(playing);
            fireButton.gameObject.SetActive(playing);
            if (!playing) ShowSight(null, false);
        }

        public void SetFiring(bool firing) =>
            fireDisc.color = firing ? new Color(1f, .45f, .2f, .85f) : new Color(.85f, .16f, .14f, .55f);

        /// <summary>Marks where the guns point. Turns red when a balloon is in reach of them.</summary>
        public void ShowSight(Vector3? viewport, bool locked)
        {
            bool show = viewport.HasValue && viewport.Value.z > 0f;
            sightImage.enabled = show;
            if (!show) return;
            sight.anchoredPosition = Vector2.Scale(new Vector2(viewport.Value.x - .5f, viewport.Value.y - .5f), canvas.rect.size);
            sightImage.color = locked ? new Color(1f, .2f, .15f) : new Color(1f, 1f, 1f, .7f);
            sight.localScale = Vector3.one * (locked ? .85f : 1f);
        }

        public void SetScoreVisible(bool visible)
        {
            score.enabled = streak.enabled = visible;
            foreach (RawImage l in lives) l.enabled = visible;
        }

        public void SetPitchMode(bool pullToClimb) =>
            pitchLabel.text = (pullToClimb ? "Drag down = climb" : "Drag up = climb") + "\n<size=28>tap to change</size>";

        public void Flash(string message, Color color)
        {
            flash.text = message;
            flash.color = color;
            flashTime = 1.1f;
        }

        public void ClearFlash() { flashTime = 0f; flash.enabled = false; }

        public bool HitPause(Vector2 p) => Hit(pauseButton, p, 50f);
        public bool HitFire(Vector2 p) => Hit(fireButton, p, 25f);
        public bool HitPitch(Vector2 p) => Hit(pitchButton, p, 10f);

        static bool Hit(RectTransform r, Vector2 screen, float margin)
        {
            if (!r.gameObject.activeInHierarchy) return false;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(r, screen, null, out Vector2 local);
            Rect box = r.rect;
            return local.x > box.xMin - margin && local.x < box.xMax + margin
                && local.y > box.yMin - margin && local.y < box.yMax + margin;
        }

        // ---- per frame

        public void Tick(float dt)
        {
            Rect area = Screen.safeArea;
            if (area != lastSafe && Screen.width > 0)
            {
                lastSafe = area;
                safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
                safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            }
            if (flashTime > 0f) flashTime -= dt;
            flash.enabled = flashTime > 0f;
            if (flash.enabled)
            {
                Color c = flash.color;
                c.a = Mathf.Clamp01(flashTime * 2.5f);
                flash.color = c;
            }
        }

        /// <summary>Points towards a hoop that is off screen. Null or a visible hoop hides the arrow.</summary>
        public void ShowArrow(Vector3? viewport)
        {
            Vector2 d = Vector2.zero;
            bool show = false;
            if (viewport.HasValue)
            {
                Vector3 v = viewport.Value;
                d = new Vector2(v.x - .5f, v.y - .5f);
                if (v.z < 0f) d = -d; // projection mirrors points behind the camera
                show = v.z < 0f || Mathf.Abs(d.x) > .47f || Mathf.Abs(d.y) > .47f;
            }
            if (arrow.gameObject.activeSelf != show) arrow.gameObject.SetActive(show);
            if (!show) return;

            Vector2 half = canvas.rect.size * .5f;
            Vector2 dir = Vector2.Scale(d, half).normalized;
            if (dir == Vector2.zero) dir = Vector2.right;
            arrow.anchoredPosition = new Vector2(dir.x * half.x * .72f, half.y * .12f + dir.y * half.y * .34f);
            arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        }

        // ---- construction helpers

        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = min;
            r.anchorMax = max;
            r.sizeDelta = size;
            r.anchoredPosition = position;
            return r;
        }

        Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int points, TextAnchor align)
        {
            var t = Rect(name, parent, anchor, anchor, position, size).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = points;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.02f, .1f, .22f, .75f);
            shadow.effectDistance = new Vector2(3, -3);
            return t;
        }

        static RawImage Picture(string name, Transform parent, Texture2D texture, Vector2 anchor, Vector2 position, float size)
        {
            var i = Rect(name, parent, anchor, anchor, position, Vector2.one * size).gameObject.AddComponent<RawImage>();
            i.texture = texture;
            i.raycastTarget = false;
            return i;
        }

        /// <summary>White icon from an inside/outside test over -1..1, with 4x4 supersampling for soft edges.</summary>
        static Texture2D Shape(System.Func<float, float, bool> inside)
        {
            const int n = 64, s = 4;
            var pixels = new Color32[n * n];
            for (int i = 0; i < pixels.Length; i++)
            {
                int hits = 0;
                for (int k = 0; k < s * s; k++)
                {
                    float x = (i % n + (k % s + .5f) / s) / n * 2f - 1f, y = (i / n + (k / s + .5f) / s) / n * 2f - 1f;
                    if (inside(x, y)) hits++;
                }
                pixels[i] = new Color32(255, 255, 255, (byte)(hits * 255 / (s * s)));
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(pixels);
            t.Apply(false, true);
            return t;
        }
    }
}
