using UnityEngine;

namespace SkyHoops
{
    /// <summary>
    /// The 3D control stick at the bottom centre of the screen. Dragging down pulls it back towards
    /// the pilot, dragging up pushes it away. A drag can start on the stick or anywhere else on the screen.
    /// Also reads the trigger. A second camera draws the stick on top of the world.
    /// </summary>
    public class ControlStick
    {
        const int Layer = 31;
        const float MaxTilt = 27f, DeadZone = .06f;
        const float ViewHeight = .42f; // share of the screen height

        /// <summary>-1..1 each. x: right is positive. y: pushed forward is positive, pulled back is negative.</summary>
        public Vector2 Value { get; private set; }
        /// <summary>The fire button is down, or a second finger is anywhere on the screen.</summary>
        public bool Trigger { get; private set; }
        public bool Held => finger != None;

        const int None = -1, Mouse = -2;
        int finger = None;
        Vector2 grabPoint, raw, tilt, tiltVelocity;
        int width, height;

        readonly System.Func<Vector2, bool> onFireButton;
        readonly Camera camera;
        readonly Transform handle;
        readonly Transform[] boot = new Transform[Models.BootFolds];

        public ControlStick(Transform parent, Camera world, System.Func<Vector2, bool> onFireButton)
        {
            this.onFireButton = onFireButton;
            world.cullingMask &= ~(1 << Layer);

            var root = new GameObject("Control Stick").transform;
            root.SetParent(parent, false);
            Material matte = Art.Lit(Color.white, .35f), rubber = Art.Lit(Color.white, .12f);
            Art.Spawn("Base", Models.StickBase().ToMesh("Stick Base"), matte, root, Layer);
            for (int i = 0; i < boot.Length; i++)
                boot[i] = Art.Spawn("Boot Fold", Models.BootFold(i).ToMesh("Boot Fold"), rubber, root, Layer).transform;
            handle = Art.Spawn("Handle", Models.StickHandle().ToMesh("Stick Handle"), matte, root, Layer).transform;

            camera = new GameObject("Stick Camera").AddComponent<Camera>();
            camera.transform.SetParent(root, false);
            camera.transform.localPosition = new Vector3(0, 2.05f, -3.1f);
            camera.transform.LookAt(root.TransformPoint(new Vector3(0, .56f, 0)));
            camera.fieldOfView = 29f;
            camera.nearClipPlane = .5f;
            camera.farClipPlane = 10f;
            camera.clearFlags = CameraClearFlags.Depth;
            camera.cullingMask = 1 << Layer;
            camera.depth = world.depth + 1;
            camera.allowHDR = false;
            Pose();
        }

        /// <summary>Lets go of the stick, for example when the game pauses.</summary>
        public void Release()
        {
            finger = None;
            raw = Value = Vector2.zero;
            Trigger = false;
        }

        /// <param name="demo">When set, the stick is moved by this value and ignores touches.</param>
        public void Tick(float dt, Vector2? demo = null)
        {
            if (width != Screen.width || height != Screen.height) Layout();

            if (demo.HasValue)
            {
                finger = None;
                Trigger = false;
                raw = Vector2.ClampMagnitude(demo.Value, 1f);
            }
            else ReadInput();

            float m = raw.magnitude;
            if (m < DeadZone) Value = Vector2.zero;
            else
            {
                // Softer near the centre for fine aiming, still reaching full deflection.
                float live = (m - DeadZone) / (1f - DeadZone);
                Value = raw / m * (live * (.65f + .35f * live));
            }

            // Follow the finger closely; spring back when released.
            tilt = Vector2.SmoothDamp(tilt, raw, ref tiltVelocity, Held ? .03f : .09f, Mathf.Infinity, dt);
            Pose();
        }

        void Layout()
        {
            width = Screen.width;
            height = Screen.height;
            float w = Mathf.Min(1f, ViewHeight * height * 1.3f / width);
            camera.rect = new Rect((1f - w) * .5f, 0f, w, ViewHeight);
        }

        void Pose()
        {
            // Rotating +X about the pivot sends the top away from the pilot, -Z sends it right.
            handle.localRotation = Tilt(1f);
            for (int i = 0; i < boot.Length; i++)
            {
                Quaternion bend = Tilt((i + 1f) / (boot.Length + 1f));
                boot[i].localRotation = bend;
                boot[i].localPosition = bend * new Vector3(0, Models.BootHeight(i), 0);
            }
        }

        Quaternion Tilt(float share) => Quaternion.Euler(tilt.y * MaxTilt * share, 0f, -tilt.x * MaxTilt * share);

        void ReadInput()
        {
            bool found = false;
            Trigger = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                if (finger == None && t.phase == TouchPhase.Began && !onFireButton(t.position))
                    Grab(t.fingerId, t.position);
                if (t.fingerId == finger && !ended)
                {
                    found = true;
                    Drag(t.position);
                }
                else if (!ended) Trigger = true;
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            if (finger == None && Input.GetMouseButtonDown(0) && !onFireButton(Input.mousePosition))
                Grab(Mouse, Input.mousePosition);
            if (Input.GetMouseButton(0) && finger == None && Input.touchCount == 0 || Input.GetMouseButton(1) || Input.GetKey(KeyCode.Space)) Trigger = true;
            if (finger == Mouse && Input.GetMouseButton(0))
            {
                found = true;
                Drag(Input.mousePosition);
            }
#endif
            if (found) return;
            finger = None;
            raw = Vector2.zero;

#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) raw.x -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) raw.x += 1f;
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) raw.y -= 1f;
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) raw.y += 1f;
            raw = Vector2.ClampMagnitude(raw, 1f);
#endif
        }

        void Grab(int id, Vector2 at)
        {
            finger = id;
            grabPoint = at; // measured from here, so the stick never jumps when touched
        }

        void Drag(Vector2 at) => raw = Vector2.ClampMagnitude((at - grabPoint) / (height * .17f), 1f);
    }
}
