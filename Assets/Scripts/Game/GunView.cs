using UnityEngine;

namespace SkyHoops
{
    /// <summary>Draws the bullets, the muzzle flashes and the scraps of a burst balloon.</summary>
    public class GunView
    {
        const int Scraps = 14;
        const float ScrapTime = .9f;

        readonly MeshRenderer[] tracers, flashes = new MeshRenderer[2], scraps = new MeshRenderer[Scraps];
        readonly Vector3[] velocity = new Vector3[Scraps];
        float flash, scrapAge = ScrapTime;

        public GunView(Transform parent, Guns guns)
        {
            Material hot = Art.Lit(new Color(1f, .88f, .45f), 0f, 1f);
            Mesh tracer = Models.Tracer().ToMesh("Tracer"), burst = Models.MuzzleFlash().ToMesh("Muzzle Flash");
            tracers = new MeshRenderer[guns.Bullets.Length];
            for (int i = 0; i < tracers.Length; i++) tracers[i] = Hidden("Tracer", tracer, hot, parent);
            for (int i = 0; i < 2; i++) flashes[i] = Hidden("Muzzle Flash", burst, hot, parent);

            Mesh scrap = Models.BalloonScrap().ToMesh("Scrap");
            Material rubber = Art.Lit(HoopField.BalloonTint, .3f, .4f);
            for (int i = 0; i < Scraps; i++) scraps[i] = Hidden("Scrap", scrap, rubber, parent);
        }

        static MeshRenderer Hidden(string name, Mesh mesh, Material material, Transform parent)
        {
            MeshRenderer r = Art.Spawn(name, mesh, material, parent);
            r.enabled = false;
            return r;
        }

        public void Fired() => flash = .05f;

        public void Burst(Vector3 at)
        {
            scrapAge = 0f;
            for (int i = 0; i < Scraps; i++)
            {
                Vector3 outward = Random.onUnitSphere;
                scraps[i].transform.SetPositionAndRotation(at + outward * Course.BalloonRadius * .7f, Random.rotation);
                velocity[i] = outward * Random.Range(12f, 26f);
                scraps[i].enabled = true;
            }
        }

        public void Tick(Guns guns, FlightModel plane, float dt)
        {
            for (int i = 0; i < tracers.Length; i++)
            {
                Guns.Bullet b = guns.Bullets[i];
                bool live = b.Life > 0f;
                tracers[i].enabled = live;
                if (!live) continue;
                tracers[i].transform.SetPositionAndRotation(b.Position, Quaternion.LookRotation(b.Velocity));
                // Grows out of the muzzle, so that it never pokes out behind the wing.
                float travelled = (Guns.BulletLife - b.Life) * b.Velocity.magnitude;
                tracers[i].transform.localScale = new Vector3(1f, 1f, Mathf.Clamp(travelled / Models.TracerLength, .01f, 1f));
            }

            flash -= dt;
            for (int i = 0; i < 2; i++)
            {
                flashes[i].enabled = flash > 0f;
                if (flash <= 0f) continue;
                flashes[i].transform.SetPositionAndRotation(Guns.Muzzle(plane, i * 2 - 1),
                    Quaternion.LookRotation(plane.Forward) * Quaternion.Euler(0, 0, Random.value * 90f));
                flashes[i].transform.localScale = Vector3.one * Random.Range(.8f, 1.3f);
            }

            if (scrapAge >= ScrapTime) return;
            scrapAge += dt;
            for (int i = 0; i < Scraps; i++)
            {
                Transform t = scraps[i].transform;
                velocity[i] = velocity[i] * Mathf.Exp(-2f * dt) + Vector3.down * (14f * dt);
                t.position += velocity[i] * dt;
                t.Rotate(400f * dt, 270f * dt, 0f);
                t.localScale = Vector3.one * Mathf.Clamp01((ScrapTime - scrapAge) * 3f);
                scraps[i].enabled = scrapAge < ScrapTime;
            }
        }
    }
}
