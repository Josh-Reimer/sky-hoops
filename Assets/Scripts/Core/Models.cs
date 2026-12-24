using System.Collections.Generic;
using UnityEngine;

namespace SkyHoops
{
    /// <summary>Every model in the game, generated in code so there are no art files to import.</summary>
    public static class Models
    {
        static readonly Color32 Red = new Color32(214, 48, 42, 255), White = new Color32(244, 244, 240, 255);
        static readonly Color32 Navy = new Color32(34, 52, 84, 255), Rubber = new Color32(38, 39, 43, 255);
        static readonly Color32 Steel = new Color32(168, 174, 182, 255), Dark = new Color32(54, 57, 64, 255);

        // ---------------------------------------------------------------- aircraft (nose = +Z)

        public static MeshBuilder Plane()
        {
            var mb = new MeshBuilder();
            // z, half width, half height, centre height
            float[,] f =
            {
                { -4.0f, .07f, .16f, .26f }, { -3.2f, .20f, .30f, .20f }, { -1.8f, .42f, .52f, .08f },
                { -0.4f, .58f, .70f, .0f }, { 1.0f, .62f, .70f, .0f }, { 2.2f, .58f, .60f, .0f }, { 2.9f, .44f, .45f, .0f }
            };
            var body = new List<Ring>();
            for (int i = 0; i < f.GetLength(0); i++)
                body.Add(MeshBuilder.Ellipse(new Vector3(0, f[i, 3], f[i, 0]), Vector3.right, Vector3.up,
                    f[i, 1], f[i, 2], 12, i == 2 || i == 5 ? White : Red));
            mb.Loft(body, true);

            mb.Ellipsoid(new Vector3(0, .58f, .15f), new Vector3(.42f, .52f, 1.15f), 12, 8, Navy, true);

            for (int side = -1; side <= 1; side += 2)
            {
                var wing = new List<Ring>
                {
                    Airfoil(new Vector3(side * .3f, -.28f, .75f), Vector3.up, 1.75f, .13f, Red),
                    Airfoil(new Vector3(side * 3.4f, .0f, .62f), Vector3.up, 1.35f, .09f, White),
                    Airfoil(new Vector3(side * 4.4f, .09f, .56f), Vector3.up, 1.2f, .07f, Red),
                    Airfoil(new Vector3(side * 4.8f, .13f, .40f), Vector3.up, .7f, .03f, Red)
                };
                mb.Loft(wing, false);
                mb.Loft(new List<Ring>
                {
                    Airfoil(new Vector3(side * .08f, .28f, -3.2f), Vector3.up, .95f, .06f, White),
                    Airfoil(new Vector3(side * 1.65f, .32f, -3.4f), Vector3.up, .6f, .03f, White)
                }, false);

                // Landing gear with wheel spats.
                mb.Box(new Vector3(side * .75f, -.75f, .95f), new Vector3(.08f, .7f, .16f), Steel);
                mb.Ellipsoid(new Vector3(side * .8f, -1.12f, .95f), new Vector3(.15f, .24f, .42f), 8, 6, White, true);
            }
            for (int side = -1; side <= 1; side += 2) // wing guns
                mb.Loft(new List<Ring>
                {
                    MeshBuilder.Ellipse(new Vector3(side * 1.9f, -.02f, .7f), Vector3.right, Vector3.up, .1f, .1f, 8, Dark),
                    MeshBuilder.Ellipse(new Vector3(side * 1.9f, -.02f, 1.3f), Vector3.right, Vector3.up, .055f, .055f, 8, Steel),
                    MeshBuilder.Ellipse(new Vector3(side * 1.9f, -.02f, 1.75f), Vector3.right, Vector3.up, .055f, .055f, 8, Steel)
                }, false);
            mb.Loft(new List<Ring>
            {
                Airfoil(new Vector3(0, .3f, -3.05f), Vector3.right, 1.25f, .06f, Red),
                Airfoil(new Vector3(0, 1.55f, -3.62f), Vector3.right, .7f, .03f, White)
            }, false);
            return mb;
        }

        /// <summary>Chordwise section. "front" is a quarter back from the leading edge.</summary>
        static Ring Airfoil(Vector3 front, Vector3 thick, float chord, float half, Color32 color)
        {
            float[] z = { .3f, .15f, -.15f, -.7f, -.15f, .15f };
            float[] t = { 0f, .85f, 1f, 0f, -.7f, -.6f };
            var points = new Vector3[z.Length];
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < z.Length; i++)
            {
                points[i] = front + Vector3.forward * (z[i] * chord) + thick * (t[i] * half);
                sum += points[i];
            }
            return new Ring { Center = sum / z.Length, Points = points, Color = color };
        }

        public static MeshBuilder Propeller()
        {
            var mb = new MeshBuilder();
            mb.Loft(new List<Ring>
            {
                MeshBuilder.Ellipse(new Vector3(0, 0, -.05f), Vector3.right, Vector3.up, .4f, .4f, 10, White),
                MeshBuilder.Ellipse(new Vector3(0, 0, .25f), Vector3.right, Vector3.up, .3f, .3f, 10, White),
                MeshBuilder.Ellipse(new Vector3(0, 0, .55f), Vector3.right, Vector3.up, .02f, .02f, 10, White)
            }, true);
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Box(new Vector3(0, s * .75f, .12f), new Vector3(.17f, 1.2f, .05f), Dark);
                mb.Box(new Vector3(0, s * 1.42f, .12f), new Vector3(.17f, .16f, .05f), new Color32(250, 205, 60, 255));
            }
            return mb;
        }

        // ---------------------------------------------------------------- hoop (faces +Z, radius 1)

        public static MeshBuilder Hoop()
        {
            const int segments = 48;
            var mb = new MeshBuilder();
            var rings = new List<Ring>();
            for (int i = 0; i < segments; i++)
            {
                float a = i * 2f * Mathf.PI / segments;
                Vector3 radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                // Alternate bands; the material tint colours the white ones.
                Color32 color = i / 3 % 2 == 0 ? new Color32(255, 255, 255, 255) : new Color32(190, 190, 190, 255);
                // Tube sits outside radius 1 so the opening is exactly the scoring radius.
                rings.Add(MeshBuilder.Ellipse(radial * 1.07f, radial, Vector3.forward, .07f, .07f, 8, color));
            }
            mb.Loft(rings, true, true);
            return mb;
        }

        // ---------------------------------------------------------------- balloons and bullets

        /// <summary>Balloon of radius 1 with a white band, a knot and a string.</summary>
        public static MeshBuilder Balloon()
        {
            Color32 skin = new Color32(255, 255, 255, 255), band = new Color32(150, 150, 150, 255);
            var mb = new MeshBuilder();
            var rings = new List<Ring>();
            const int stacks = 16;
            for (int i = 0; i <= stacks; i++)
            {
                float a = Mathf.PI * (i / (float)stacks - .5f);
                float r = Mathf.Max(Mathf.Cos(a), .001f), y = Mathf.Sin(a);
                if (y < 0f) { y *= 1.22f; r *= 1f + y * .12f; } // tapers towards the knot
                rings.Add(MeshBuilder.Ellipse(new Vector3(0, y, 0), Vector3.right, Vector3.forward, r, r, 20,
                    i == 8 || i == 9 ? band : skin));
            }
            mb.Loft(rings, true);
            mb.Lathe(new Vector3(0, -1.36f, 0), new[] { new Vector2(.13f, 0), new Vector2(.03f, .16f) }, 10, skin, false);
            mb.Box(new Vector3(0, -2.05f, 0), new Vector3(.025f, 1.4f, .025f), band);
            return mb;
        }

        /// <summary>Curled scrap of rubber, visible from both sides.</summary>
        public static MeshBuilder BalloonScrap()
        {
            var mb = new MeshBuilder();
            Vector3 a = new Vector3(-.8f, 0, -.5f), b = new Vector3(.9f, .1f, -.3f), c = new Vector3(.1f, .5f, .9f);
            foreach (Vector3 face in new[] { Vector3.up, Vector3.down })
                mb.Triangle(a, b, c, face, new Color32(255, 255, 255, 255));
            return mb;
        }

        public const float TracerLength = 5f;

        /// <summary>Streak of light trailing behind a bullet at the origin.</summary>
        public static MeshBuilder Tracer()
        {
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, 0, -TracerLength * .5f), new Vector3(.24f, .24f, TracerLength), new Color32(255, 255, 255, 255));
            return mb;
        }

        /// <summary>Four-pointed star that flares forward.</summary>
        public static MeshBuilder MuzzleFlash()
        {
            var mb = new MeshBuilder();
            Color32 white = new Color32(255, 255, 255, 255);
            mb.Ellipsoid(new Vector3(0, 0, .5f), new Vector3(.2f, .2f, .75f), 8, 6, white, true);
            mb.Box(new Vector3(0, 0, .15f), new Vector3(.95f, .1f, .12f), white);
            mb.Box(new Vector3(0, 0, .15f), new Vector3(.1f, .95f, .12f), white);
            return mb;
        }

        public static MeshBuilder Cloud(int variant)
        {
            var mb = new MeshBuilder();
            var random = new System.Random(variant * 31 + 3);
            const int puffs = 6;
            for (int i = 0; i < puffs; i++)
            {
                float t = i / (puffs - 1f) * 2f - 1f;
                float r = Mathf.Lerp(15f, 7f, Mathf.Abs(t)) * (0.85f + 0.3f * (float)random.NextDouble());
                var at = new Vector3(t * 30f, r * 0.25f, ((float)random.NextDouble() - .5f) * 18f);
                mb.Ellipsoid(at, new Vector3(r * 1.25f, r * .72f, r), 9, 6, new Color32(255, 255, 255, 255), true);
            }
            return mb;
        }

        // ---------------------------------------------------------------- control stick (pivot at origin, pilot at -Z)

        /// <summary>Fixed floor mount: plate, bolts and the collar that holds the boot.</summary>
        public static MeshBuilder StickBase()
        {
            var mb = new MeshBuilder();
            mb.Lathe(new Vector3(0, -.13f, 0), new[] { new Vector2(.60f, 0), new Vector2(.60f, .05f), new Vector2(.56f, .08f) }, 32, Dark, false);
            mb.Lathe(Vector3.zero, new[] { new Vector2(.46f, -.05f), new Vector2(.45f, .02f), new Vector2(.40f, .03f) }, 32, Steel, false);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + .5f) * Mathf.PI / 4f;
                mb.Lathe(new Vector3(Mathf.Cos(a) * .51f, -.05f, Mathf.Sin(a) * .51f),
                    new[] { new Vector2(.028f, 0), new Vector2(.022f, .022f) }, 6, Steel, false);
            }
            return mb;
        }

        public const int BootFolds = 6;
        public static float BootHeight(int fold) => .03f + fold * .052f;

        /// <summary>One pleat of the rubber boot. The game tilts each one a bit more than the last.</summary>
        public static MeshBuilder BootFold(int fold)
        {
            float r = Mathf.Lerp(.38f, .10f, Mathf.Pow(fold / (BootFolds - 1f), .8f));
            var mb = new MeshBuilder();
            var profile = new List<Vector2>();
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.PI * (i / 6f - .5f);
                profile.Add(new Vector2(r - .035f + Mathf.Cos(a) * .045f, Mathf.Sin(a) * .036f));
            }
            mb.Lathe(Vector3.zero, profile.ToArray(), 24, Rubber, true);
            return mb;
        }

        /// <summary>Shaft and moulded pistol grip with trigger, thumb button and trim hat.</summary>
        public static MeshBuilder StickHandle()
        {
            var mb = new MeshBuilder();
            mb.Lathe(Vector3.zero, new[] { new Vector2(.055f, .0f), new Vector2(.05f, .62f) }, 14, Steel, true);
            mb.Lathe(Vector3.zero, new[] { new Vector2(.085f, .50f), new Vector2(.085f, .58f), new Vector2(.07f, .60f) }, 14, Dark, false);

            // height, half width, half depth, forward offset
            float[,] g =
            {
                { .57f, .115f, .135f, -.005f }, { .60f, .135f, .165f, -.01f }, { .635f, .125f, .15f, -.01f },
                { .70f, .095f, .125f, .00f }, { .755f, .092f, .112f, .005f }, { .80f, .097f, .125f, .01f },
                { .855f, .093f, .112f, .015f }, { .90f, .098f, .126f, .02f }, { .955f, .096f, .114f, .028f },
                { 1.01f, .104f, .130f, .035f }, { 1.07f, .122f, .150f, .045f }, { 1.13f, .138f, .165f, .05f },
                { 1.19f, .138f, .162f, .05f }, { 1.23f, .118f, .140f, .045f }, { 1.25f, .07f, .09f, .04f }
            };
            var grip = new List<Ring>();
            for (int i = 0; i < g.GetLength(0); i++)
                grip.Add(MeshBuilder.Ellipse(new Vector3(0, g[i, 0], g[i, 3]), Vector3.right, Vector3.forward,
                    g[i, 1], g[i, 2], 24, Rubber));
            mb.Loft(grip, true);

            // Trigger on the far side, guarded.
            mb.Loft(new List<Ring>
            {
                MeshBuilder.Ellipse(new Vector3(0, .98f, .175f), Vector3.right, Vector3.forward, .028f, .03f, 8, Red),
                MeshBuilder.Ellipse(new Vector3(0, 1.04f, .215f), Vector3.right, Vector3.forward, .03f, .03f, 8, Red),
                MeshBuilder.Ellipse(new Vector3(0, 1.10f, .205f), Vector3.right, Vector3.forward, .03f, .03f, 8, Red)
            }, true);

            // Controls on the pilot's side of the head: red button, and a hat switch on top.
            Button(mb, new Vector3(-.052f, 1.165f, -.092f), .036f, .05f, Red);
            Button(mb, new Vector3(.055f, 1.165f, -.090f), .030f, .045f, new Color32(240, 180, 50, 255));
            mb.Lathe(new Vector3(0, 1.24f, .04f), new[] { new Vector2(.055f, 0), new Vector2(.05f, .015f), new Vector2(.022f, .02f),
                new Vector2(.022f, .045f), new Vector2(.042f, .05f), new Vector2(.036f, .07f) }, 12, Steel, false);
            return mb;
        }

        static void Button(MeshBuilder mb, Vector3 at, float radius, float length, Color32 color)
        {
            Vector3 up = new Vector3(0, .94f, .34f), axis = new Vector3(0, .34f, -.94f);
            mb.Loft(new List<Ring>
            {
                MeshBuilder.Ellipse(at, Vector3.right, up, radius * 1.35f, radius * 1.35f, 14, Steel),
                MeshBuilder.Ellipse(at + axis * (length * .5f), Vector3.right, up, radius * 1.3f, radius * 1.3f, 14, Steel),
                MeshBuilder.Ellipse(at + axis * (length * .52f), Vector3.right, up, radius, radius, 14, color),
                MeshBuilder.Ellipse(at + axis * length, Vector3.right, up, radius * .85f, radius * .85f, 14, color)
            }, false);
        }
    }
}
