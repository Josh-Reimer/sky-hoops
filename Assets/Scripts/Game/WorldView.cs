using UnityEngine;

namespace SkyHoops
{
    /// <summary>Endless sea with islands and clouds. A fixed grid of objects is reused as the plane moves.</summary>
    public class WorldView
    {
        const int Size = 7; // cells per side

        class Slot { public int X = int.MinValue, Z; public MeshRenderer Land, Cloud; public MeshFilter LandMesh, CloudMesh; }

        readonly Slot[] slots = new Slot[Size * Size];
        readonly Mesh[] islands = new Mesh[Island.Variants], clouds = new Mesh[3];
        readonly Transform sea;
        int centreX = int.MinValue, centreZ;

        public WorldView(Transform parent)
        {
            for (int i = 0; i < islands.Length; i++) islands[i] = Island.Build(i).ToMesh("Island");
            for (int i = 0; i < clouds.Length; i++) clouds[i] = Models.Cloud(i).ToMesh("Cloud");

            Material land = Art.Lit(Color.white), cloud = Art.Lit(Color.white, 0f, .6f);
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i] = new Slot();
                s.Land = Art.Spawn("Island", islands[0], land, parent);
                s.Cloud = Art.Spawn("Cloud", clouds[0], cloud, parent);
                s.LandMesh = s.Land.GetComponent<MeshFilter>();
                s.CloudMesh = s.Cloud.GetComponent<MeshFilter>();
            }

            var quad = new MeshBuilder();
            const float r = 2000f;
            var white = new Color32(255, 255, 255, 255);
            quad.Triangle(new Vector3(-r, 0, -r), new Vector3(-r, 0, r), new Vector3(r, 0, r), Vector3.up, white);
            quad.Triangle(new Vector3(-r, 0, -r), new Vector3(r, 0, r), new Vector3(r, 0, -r), Vector3.up, white);
            sea = Art.Spawn("Sea", quad.ToMesh("Sea"), Art.Load("Sea"), parent).transform;
        }

        public void Tick(Vector3 focus)
        {
            sea.localPosition = new Vector3(focus.x, 0, focus.z);

            int cx = WorldLayout.CellOf(focus.x), cz = WorldLayout.CellOf(focus.z);
            if (cx == centreX && cz == centreZ) return;
            centreX = cx;
            centreZ = cz;
            for (int z = cz - Size / 2; z <= cz + Size / 2; z++)
                for (int x = cx - Size / 2; x <= cx + Size / 2; x++)
                {
                    // Each cell always maps to the same slot, so only cells that scrolled into range change.
                    Slot s = slots[Wrap(z) * Size + Wrap(x)];
                    if (s.X == x && s.Z == z) continue;
                    s.X = x;
                    s.Z = z;
                    s.Land.enabled = WorldLayout.TryIsland(x, z, out Vector3 at, out int variant);
                    s.LandMesh.sharedMesh = islands[variant];
                    s.Land.transform.localPosition = at;
                    s.Cloud.transform.localPosition = WorldLayout.Cloud(x, z, out variant);
                    s.CloudMesh.sharedMesh = clouds[variant];
                }
        }

        static int Wrap(int v) => (v % Size + Size) % Size;
    }
}
