using UnityEngine;

namespace SkyHoops
{
    /// <summary>Keeps a fixed pool of hoops ahead of the plane. Hoops are reused, never destroyed.</summary>
    public class HoopField
    {
        const int Ahead = 5;

        class View { public Transform T; public MeshRenderer R; public Hoop Hoop; public float Grow; }

        readonly View[] ring = new View[Ahead];
        readonly View spent; // the hoop just flown through, playing its burst
        readonly Material next, gold, second, later;
        int head;
        float burst = 1f;
        Course course;

        public Hoop Current => ring[head].Hoop;

        public HoopField(Transform parent)
        {
            Mesh mesh = Models.Hoop().ToMesh("Hoop");
            next = Art.Lit(new Color(1f, .42f, .08f), .3f, .7f);
            gold = Art.Lit(new Color(1f, .80f, .16f), .5f, .7f);
            second = Art.Lit(new Color(1f, .72f, .52f), .2f, .6f);
            later = Art.Lit(new Color(.96f, .97f, 1f), .2f, .6f);
            for (int i = 0; i < Ahead; i++) ring[i] = Make(mesh, parent);
            spent = Make(mesh, parent);
            spent.R.enabled = false;
        }

        View Make(Mesh mesh, Transform parent)
        {
            var r = Art.Spawn("Hoop", mesh, later, parent);
            return new View { R = r, T = r.transform };
        }

        public void Restart(Course newCourse, Vector3 from, float heading)
        {
            course = newCourse;
            course.StartFrom(from, heading);
            for (int i = 0; i < Ahead; i++) Place(ring[i]);
            head = 0;
            Paint();
        }

        /// <summary>Lays the hoops out again in front of a plane that has strayed too far.</summary>
        public void Realign(Vector3 from, float heading) => Restart(course, from, heading);

        public void Advance(bool celebrate)
        {
            View done = ring[head];
            if (celebrate)
            {
                spent.Hoop = done.Hoop;
                spent.T.SetPositionAndRotation(done.T.position, done.T.rotation);
                spent.R.sharedMaterial = done.Hoop.Gold ? gold : next;
                spent.R.enabled = true;
                burst = 0f;
            }
            Place(done);
            head = (head + 1) % Ahead;
            Paint();
        }

        void Place(View v)
        {
            v.Hoop = course.Next();
            v.T.SetPositionAndRotation(v.Hoop.Position, Quaternion.LookRotation(v.Hoop.Normal));
            v.Grow = 0f;
            v.T.localScale = Vector3.one * .01f;
        }

        void Paint()
        {
            for (int i = 0; i < Ahead; i++)
            {
                View v = ring[(head + i) % Ahead];
                v.R.sharedMaterial = v.Hoop.Gold ? gold : i == 0 ? next : i == 1 ? second : later;
            }
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < Ahead; i++)
            {
                View v = ring[i];
                if (v.Grow < 1f) v.Grow = Mathf.Min(1f, v.Grow + dt * 2f);
                float pulse = i == head ? 1f + .025f * Mathf.Sin(Time.time * 6f) : 1f;
                v.T.localScale = Vector3.one * (v.Hoop.Radius * Mathf.SmoothStep(.01f, 1f, v.Grow) * pulse);
                v.T.Rotate(0, 0, 25f * dt, Space.Self);
            }
            if (burst < 1f)
            {
                burst = Mathf.Min(1f, burst + dt * 2.2f);
                float size = 1f + burst * 1.4f;
                // Widens while the tube itself flattens away to nothing.
                spent.T.localScale = new Vector3(size, size, 1f - burst) * spent.Hoop.Radius;
                spent.R.enabled = burst < 1f;
            }
        }
    }
}
