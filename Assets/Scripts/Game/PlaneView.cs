using UnityEngine;

namespace SkyHoops
{
    /// <summary>The visible aircraft, plus the camera that chases it.</summary>
    public class PlaneView
    {
        readonly Transform root, propeller;
        const int TrailPoints = 9;
        const float TrailSpacing = 1.1f; // about 10 m in all; the camera is 15 m back
        readonly LineRenderer[] trails = new LineRenderer[2];
        readonly Vector3[][] history = new Vector3[2][];
        readonly Camera camera;
        Vector3 lookDirection = Vector3.forward;
        float cameraRoll, shake, spin;

        public PlaneView(Transform parent, Camera camera)
        {
            this.camera = camera;
            Material paint = Art.Lit(Color.white, .3f);
            root = Art.Spawn("Plane", Models.Plane().ToMesh("Plane"), paint, parent).transform;
            propeller = Art.Spawn("Propeller", Models.Propeller().ToMesh("Propeller"), paint, root).transform;
            propeller.localPosition = new Vector3(0, 0, 2.9f);

            Material vapour = Art.Load("Trail");
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Wingtip Trail");
                go.transform.SetParent(parent, false);
                var t = trails[i] = go.AddComponent<LineRenderer>();
                t.sharedMaterial = vapour;
                t.positionCount = TrailPoints;
                t.startWidth = .16f;
                t.endWidth = .02f;
                t.startColor = new Color(1, 1, 1, .55f);
                t.endColor = new Color(1, 1, 1, 0);
                t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t.receiveShadows = false;
                history[i] = new Vector3[TrailPoints];
            }
        }

        /// <summary>
        /// Fixed-length trails. TrailRenderer is timed, so after a slow frame it can reach the camera and fill the screen.
        /// </summary>
        void DrawTrails(bool reset)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector3[] p = history[i];
                Vector3 tip = root.TransformPoint(i == 0 ? -4.8f : 4.8f, .13f, 0);
                if (reset) for (int k = 0; k < p.Length; k++) p[k] = tip;
                else if ((tip - p[1]).sqrMagnitude > TrailSpacing * TrailSpacing)
                    for (int k = p.Length - 1; k > 0; k--) p[k] = p[k - 1];
                p[0] = tip;
                trails[i].SetPositions(p);
            }
        }

        public bool Visible
        {
            set
            {
                root.gameObject.SetActive(value);
                foreach (LineRenderer t in trails) t.enabled = value;
            }
        }

        public void Shake(float amount) => shake = amount;

        public void Snap(FlightModel f)
        {
            lookDirection = f.Forward;
            cameraRoll = shake = 0f;
            Tick(f, 0f);
            DrawTrails(true);
        }

        public void Tick(FlightModel f, float dt)
        {
            root.SetPositionAndRotation(f.Position, Quaternion.Euler(-f.Pitch, f.Yaw, f.Roll));
            DrawTrails(false);
            spin = Mathf.Repeat(spin + 1900f * dt, 360f);
            propeller.localRotation = Quaternion.Euler(0, 0, spin);

            lookDirection = Vector3.Slerp(f.Forward, lookDirection, Mathf.Exp(-5f * dt)).normalized;
            cameraRoll = FlightModel.Damp(cameraRoll, f.Roll * .28f, 5f, dt);
            shake = FlightModel.Damp(shake, 0f, 4f, dt);

            Vector3 at = f.Position - lookDirection * 15f + Vector3.up * 3.4f;
            Vector3 target = f.Position + lookDirection * 14f - Vector3.up * 3.4f;
            Quaternion look = Quaternion.LookRotation(target - at) * Quaternion.Euler(0, 0, cameraRoll);
            if (shake > .01f)
                look *= Quaternion.Euler(Mathf.Sin(Time.time * 61f) * shake, Mathf.Sin(Time.time * 47f) * shake, 0);
            camera.transform.SetPositionAndRotation(at, look);
        }
    }
}
