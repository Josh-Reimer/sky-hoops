using System.Collections.Generic;
using UnityEngine;

namespace SkyHoops
{
    /// <summary>Cross-section of a lofted shape.</summary>
    public struct Ring
    {
        public Vector3 Center;
        public Vector3[] Points;
        public Color32 Color;
    }

    /// <summary>
    /// Builds vertex-coloured geometry. Only managed maths, so shapes can be checked outside Unity.
    /// Triangles are clockwise when seen from outside, as Unity expects.
    /// </summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Color32> Colors = new List<Color32>();
        public readonly List<int> Triangles = new List<int>();

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(Vertices);
            mesh.SetNormals(Normals);
            mesh.SetColors(Colors);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true); // free the CPU copy
            return mesh;
        }

        public static Ring Ellipse(Vector3 center, Vector3 right, Vector3 up, float rx, float ry, int sides, Color32 color)
        {
            var points = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2f * Mathf.PI / sides;
                points[i] = center + right * (Mathf.Cos(a) * rx) + up * (Mathf.Sin(a) * ry);
            }
            return new Ring { Center = center, Points = points, Color = color };
        }

        /// <summary>Skins a list of rings. Each segment takes the colour of the ring it starts from.</summary>
        public void Loft(IList<Ring> rings, bool smooth, bool closed = false, bool caps = true)
        {
            int n = rings[0].Points.Length, count = rings.Count;
            int segments = closed ? count : count - 1;

            // The point order may run either way round; find which way faces outward.
            float facing = 0f;
            for (int r = 0; r < segments; r++)
            {
                Ring a = rings[r], b = rings[(r + 1) % count];
                Vector3 mid = (a.Center + b.Center) * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Vector3 normal = QuadNormal(a.Points[i], a.Points[j], b.Points[j], b.Points[i]);
                    facing += Vector3.Dot(normal, (a.Points[i] + b.Points[j]) * 0.5f - mid);
                }
            }
            bool flip = facing < 0f;

            var grid = new Vector3[count, n];
            if (smooth)
            {
                for (int r = 0; r < segments; r++)
                {
                    int s = (r + 1) % count;
                    for (int i = 0; i < n; i++)
                    {
                        int j = (i + 1) % n;
                        Vector3 normal = QuadNormal(rings[r].Points[i], rings[r].Points[j], rings[s].Points[j], rings[s].Points[i]);
                        if (flip) normal = -normal;
                        grid[r, i] += normal; grid[r, j] += normal;
                        grid[s, i] += normal; grid[s, j] += normal;
                    }
                }
            }

            for (int r = 0; r < segments; r++)
            {
                int s = (r + 1) % count;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Vector3 a = rings[r].Points[i], b = rings[r].Points[j], c = rings[s].Points[j], d = rings[s].Points[i];
                    Vector3 flat = QuadNormal(a, b, c, d);
                    if (flat.sqrMagnitude < 1e-14f) continue;
                    if (flip) flat = -flat;
                    int v = Vertices.Count;
                    Color32 color = rings[r].Color;
                    Add(a, smooth ? grid[r, i] : flat, color);
                    Add(b, smooth ? grid[r, j] : flat, color);
                    Add(c, smooth ? grid[s, j] : flat, color);
                    Add(d, smooth ? grid[s, i] : flat, color);
                    Quad(v, flip);
                }
            }

            if (closed || !caps) return;
            Cap(rings[0], rings[0].Center - rings[1].Center);
            Cap(rings[count - 1], rings[count - 1].Center - rings[count - 2].Center);
        }

        void Cap(in Ring ring, Vector3 outward)
        {
            int n = ring.Points.Length;
            for (int i = 0; i < n; i++)
                Triangle(ring.Center, ring.Points[i], ring.Points[(i + 1) % n], outward, ring.Color);
        }

        /// <summary>Flat triangle, wound so that it faces the given direction.</summary>
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color32 color)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(normal, outward) < 0f)
            {
                normal = -normal;
                Vector3 t = b; b = c; c = t;
            }
            int v = Vertices.Count;
            Add(a, normal, color); Add(b, normal, color); Add(c, normal, color);
            Triangles.Add(v); Triangles.Add(v + 1); Triangles.Add(v + 2);
        }

        public void Box(Vector3 center, Vector3 size, Color32 color)
        {
            Vector3 h = size * 0.5f;
            var rings = new List<Ring>();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 c = center + new Vector3(0, h.y * s, 0);
                rings.Add(new Ring
                {
                    Center = c, Color = color,
                    Points = new[]
                    {
                        c + new Vector3(-h.x, 0, -h.z), c + new Vector3(h.x, 0, -h.z),
                        c + new Vector3(h.x, 0, h.z), c + new Vector3(-h.x, 0, h.z)
                    }
                });
            }
            Loft(rings, false);
        }

        /// <summary>Surface of revolution about +Y. profile: x = radius, y = height.</summary>
        public void Lathe(Vector3 origin, Vector2[] profile, int sides, Color32 color, bool smooth)
        {
            var rings = new List<Ring>();
            foreach (Vector2 p in profile)
                rings.Add(Ellipse(origin + new Vector3(0, p.y, 0), Vector3.right, Vector3.forward, p.x, p.x, sides, color));
            Loft(rings, smooth);
        }

        public void Ellipsoid(Vector3 center, Vector3 radii, int sides, int stacks, Color32 color, bool smooth)
        {
            var rings = new List<Ring>();
            for (int i = 0; i <= stacks; i++)
            {
                float a = Mathf.PI * i / stacks - Mathf.PI * 0.5f;
                float r = Mathf.Max(Mathf.Cos(a), 0.001f);
                rings.Add(Ellipse(center + new Vector3(0, Mathf.Sin(a) * radii.y, 0), Vector3.right, Vector3.forward,
                    r * radii.x, r * radii.z, sides, color));
            }
            Loft(rings, smooth);
        }

        static Vector3 QuadNormal(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Vector3.Cross(c - a, d - b);

        void Add(Vector3 position, Vector3 normal, Color32 color)
        {
            // Vector3.normalized zeroes vectors shorter than 1e-5, which small facets produce.
            float m = normal.magnitude;
            Vertices.Add(position);
            Normals.Add(m > 0f ? normal / m : Vector3.up);
            Colors.Add(color);
        }

        void Quad(int v, bool flip)
        {
            Triangles.Add(v); Triangles.Add(flip ? v + 2 : v + 1); Triangles.Add(flip ? v + 1 : v + 2);
            Triangles.Add(v); Triangles.Add(flip ? v + 3 : v + 2); Triangles.Add(flip ? v + 2 : v + 3);
        }
    }
}
