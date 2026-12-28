using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BoomeGranate
{
    /// <summary>The 3D pieces of the game. Each mesh is made once, the first time it is needed.</summary>
    public static class Models
    {
        static readonly Dictionary<string, Mesh> made = new Dictionary<string, Mesh>();
        static readonly Color Pith = new Color(1, .93f, .80f), Light = new Color(.93f, .20f, .32f), Blush = new Color(.88f, .33f, .22f),
            Rope = new Color(.91f, .82f, .66f), Dash = new Color(.66f, .68f, .65f);

        const float Tau = Mathf.PI * 2;
        /// <summary>Where the fuse of a pomegranate with radius 1 ends.</summary>
        public static readonly Vector3 FuseTip = new Vector3(.62f, 1.66f, -.10f);

        static Mesh Get(string name, Func<Shape> make)
        {
            Mesh m;
            if (made.TryGetValue(name, out m) && m) return m;
            return made[name] = make().ToMesh(name);
        }

        /// <summary>Makes one mesh per frame while the players type their names, so the explosion starts without a hitch.</summary>
        public static IEnumerator Prepare()
        {
            Vector3 middle;
            for (int i = 0; i < Shells; i++) { Shell(i, out middle); yield return null; }
            foreach (var next in new Func<Mesh>[] { () => Seed, () => Puff, () => Ball, () => Ring, () => Spark, () => Bead, () => Die }) { next(); yield return null; }
        }

        // ---------- the pomegranate ----------

        /// <summary>The skin at an angle down from the crown and an angle around. Six soft ribs, a neck on top and a dimple below.</summary>
        static Vector3 Skin(float down, float around)
        {
            float s = Mathf.Sin(down), c = Mathf.Cos(down), r = 1 + .028f * Mathf.Cos(around * 6) * s * s;
            float y = c * .93f + .13f * Mathf.Exp(-down * down / .07f) + .07f * Mathf.Exp(-(Mathf.PI - down) * (Mathf.PI - down) / .05f);
            return new Vector3(r * s * Mathf.Cos(around), y, r * s * Mathf.Sin(around));
        }

        static Color SkinColor(float down, float around)
        {
            // Slow waves make lighter and darker patches. They repeat around the fruit, so there is no seam.
            float patch = Mathf.Sin(around * 2 + down * 3) * Mathf.Sin(around * 3 - down * 4 + 1) * .5f + Mathf.Sin(around * 5 + Mathf.Sin(down * 7) * 2) * Mathf.Sin(down * 9 + 2) * .3f;
            var c = Color.Lerp(Ui.Red, patch > 0 ? Light : Ui.DarkRed, Mathf.Abs(patch) * .55f);
            c = Color.Lerp(c, Ui.DarkRed, Mathf.Clamp01((down - 1.7f) / 1.5f) * .6f);
            return Color.Lerp(c, Blush, Mathf.Clamp01(1 - down / .55f) * .7f);
        }

        /// <summary>Whole fruit with its crown and an unlit fuse. The radius is 1.</summary>
        public static Mesh Pomegranate
        {
            get
            {
                return Get("Pomegranate", () => Fuse(Crown(new Shape().Surface(40, 72,
                    (u, v) => Skin(u * Mathf.PI, -v * Tau), (u, v) => SkinColor(u * Mathf.PI, -v * Tau)))));
            }
        }

        static Shape Crown(Shape shape)
        {
            for (int i = 0; i < 6; i++)
            {
                float turn = (i + .5f) / 6 * Tau, tall = i % 2 == 0 ? .50f : .42f;
                Vector3 way = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)), side = new Vector3(-way.z, 0, way.x);
                shape.Surface(9, 12, (u, v) =>
                {
                    // One pointed leaf: wide at the neck, bent outwards, with a flat oval cut.
                    float w = .155f * Mathf.Pow(Mathf.Max(0, 1 - u), .75f) * (1 + .5f * u), thick = .045f * (1 - u) + .002f, a = v * Tau;
                    var middle = way * (.15f + .02f * u + .27f * u * u) + Vector3.up * (.90f + tall * u);
                    var face = (way - Vector3.up * u * .8f).normalized;
                    return middle + side * (w * Mathf.Cos(a)) + face * (thick * Mathf.Sin(a) - w * .35f * Mathf.Cos(a) * Mathf.Cos(a));
                }, (u, v) => Color.Lerp(Color.Lerp(Ui.Red, Blush, .35f), v < .5f ? Light : Ui.DarkRed, .25f + .5f * u));
            }
            return shape;
        }

        static Vector3 FusePath(float t)
        {
            Vector3 a = new Vector3(0, .86f, 0), b = new Vector3(-.12f, 1.62f, .05f), c = new Vector3(.34f, 1.22f, -.05f);
            float s = 1 - t;
            return a * (s * s * s) + b * (3 * s * s * t) + c * (3 * s * t * t) + FuseTip * (t * t * t);
        }

        static Shape Fuse(Shape shape)
        {
            return shape.Surface(72, 12, (u, v) =>
            {
                var way = (FusePath(u + .01f) - FusePath(u - .01f)).normalized;
                var side = Vector3.Cross(way, Vector3.forward).normalized;
                var up = Vector3.Cross(side, way);
                // The last ring closes the tube.
                float a = -v * Tau, r = u > .995f ? .001f : .056f + .006f * Mathf.Sin(a * 2 + u * 60);
                return FusePath(u) + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r;
            }, (u, v) => Mathf.Sin(-v * Tau * 2 + u * 60) > -.1f ? Rope : Ui.Ink);
        }

        // ---------- the explosion ----------

        public const int Shells = 11;

        /// <summary>One broken piece of the skin with pith and seeds on the inside. Its middle is at the centre of the mesh.</summary>
        public static Mesh Shell(int index, out Vector3 middle)
        {
            // One cap with the crown, five pieces around the upper half and five around the lower half.
            float top = index == 0 ? 0 : index <= 5 ? .62f : 1.62f, bottom = index == 0 ? .62f : index <= 5 ? 1.62f : 3.05f;
            float from = index == 0 ? 0 : (index % 5 + (index > 5 ? .5f : 0)) * Tau / 5, width = index == 0 ? Tau : Tau / 5;
            var center = Skin((top + bottom) / 2, from + width / 2) * (index == 0 ? .8f : .9f);
            if (index == 0) center = new Vector3(0, .9f, 0);
            middle = center;
            return Get("Shell" + index, () =>
            {
                var shape = new Shape { Offset = center * -1 };
                // Zigzag edges, the same on both sides of a crack.
                Func<float, float, float> down = (u, a) => Mathf.Lerp(top + (top > 0 ? Jag(a * 5) * .13f : 0), bottom + Jag(a * 5) * .13f, u);
                Func<float, float, float> around = (u, v) => from + v * width + (index == 0 ? 0 : Jag(u * 3 + from) * .12f);
                Func<float, float, float, Vector3> at = (u, v, depth) => { float a = around(u, v); return Skin(Mathf.Max(0, down(u, a)), a) * depth; };
                shape.Surface(8, 12, (u, v) => at(u, 1 - v, 1), (u, v) => SkinColor(down(u, around(u, 1 - v)), around(u, 1 - v)));
                shape.Surface(8, 12, (u, v) => at(u, v, .84f), (u, v) => Pith);
                shape.Surface(3, 20, (u, v) => at(1, 1 - v, 1 - .16f * u), (u, v) => Color.Lerp(Ui.Red, Pith, u * 2));
                if (index == 0)
                {
                    Crown(shape);
                    for (int i = 0; i < 14; i++) { shape.Offset = at(i % 2 == 0 ? .55f : .85f, i / 14f, .80f) - center; SeedOn(shape, .075f, 6, 7); }
                    return shape;
                }
                shape.Surface(3, 20, (u, v) => at(0, v, 1 - .16f * u), (u, v) => Color.Lerp(Ui.Red, Pith, u * 2));
                shape.Surface(3, 12, (u, v) => at(1 - v, 0, 1 - .16f * u), (u, v) => Color.Lerp(Ui.Red, Pith, u * 2));
                shape.Surface(3, 12, (u, v) => at(v, 1, 1 - .16f * u), (u, v) => Color.Lerp(Ui.Red, Pith, u * 2));
                for (int i = 0; i < 12; i++)
                {
                    shape.Offset = at(.18f + i / 4 * .32f, .16f + i % 4 * .22f + i / 4 % 2 * .08f, .80f) - center;
                    SeedOn(shape, .075f, 6, 7);
                }
                return shape;
            });
        }

        /// <summary>A zigzag between -1 and 1 that repeats every 2.</summary>
        static float Jag(float x) { return Mathf.Abs(Mathf.Repeat(x, 2) - 1) * 2 - 1; }

        static void SeedOn(Shape shape, float size, int nu, int nv)
        {
            shape.Surface(nu, nv, (u, v) =>
            {
                float down = u * Mathf.PI, a = -v * Tau, r = Mathf.Sin(down) * (1 - .32f * Mathf.Cos(down));
                return new Vector3(r * Mathf.Cos(a) * .8f, Mathf.Cos(down) * 1.12f, r * Mathf.Sin(a) * .8f) * size;
            }, (u, v) => Color.Lerp(Light, Ui.Red, u));
        }

        /// <summary>One juicy seed, about 1 from top to bottom.</summary>
        public static Mesh Seed { get { return Get("Seed", () => { var s = new Shape(); SeedOn(s, .46f, 9, 10); return s; }); } }

        /// <summary>A smooth ball with radius 1, for the white heart of the explosion.</summary>
        public static Mesh Ball { get { return Get("Ball", () => Blob(new Shape(), 24, 40, 0)); } }

        /// <summary>A rough little ball for the bits that fly off the spark.</summary>
        public static Mesh Bead { get { return Get("Bead", () => Blob(new Shape(), 4, 6, 0)); } }

        /// <summary>A ball with bumps, so a cloud of them does not look like marbles.</summary>
        public static Mesh Puff { get { return Get("Puff", () => Blob(new Shape(), 18, 26, .07f)); } }

        static Shape Blob(Shape shape, int nu, int nv, float bumps)
        {
            return shape.Surface(nu, nv, (u, v) =>
            {
                float down = u * Mathf.PI, a = -v * Tau, s = Mathf.Sin(down);
                float r = 1 + bumps * s * (Mathf.Sin(a * 3 + down * 2) + Mathf.Sin(a * 4 - down * 3) * .6f + Mathf.Cos(down * 5) * .5f);
                return new Vector3(s * Mathf.Cos(a), Mathf.Cos(down), s * Mathf.Sin(a)) * r;
            }, (u, v) => Color.white);
        }

        /// <summary>The shock wave: a thin ring with radius 1 that faces the viewer.</summary>
        public static Mesh Ring
        {
            get
            {
                return Get("Ring", () => new Shape().Surface(96, 8, (u, v) =>
                {
                    float a = u * Tau, b = v * Tau, r = 1 + .045f * Mathf.Cos(b);
                    return new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), .045f * Mathf.Sin(b));
                }, (u, v) => Color.white));
            }
        }

        /// <summary>The spark at the end of the fuse: a ball of spikes with radius 1. It shows its colours without shading.</summary>
        public static Mesh Spark
        {
            get
            {
                return Get("Spark", () =>
                {
                    var shape = new Shape();
                    Spikes(shape, 16, .30f, 1, new Color(1, .48f, .11f));
                    Spikes(shape, 13, .34f, .68f, Ui.Yellow);
                    shape.Turn = Quaternion.identity;
                    return shape.Surface(8, 10, (u, v) =>
                    {
                        float down = u * Mathf.PI, a = -v * Tau;
                        return new Vector3(Mathf.Sin(down) * Mathf.Cos(a), Mathf.Cos(down), Mathf.Sin(down) * Mathf.Sin(a)) * .40f;
                    }, (u, v) => Color.white);
                });
            }
        }

        static void Spikes(Shape shape, int count, float wide, float tall, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                shape.Turn = Quaternion.FromToRotation(Vector3.up, Spread(i, count));
                shape.Surface(2, 6, (u, v) =>
                {
                    float a = v * Tau, r = wide * .5f * (1 - u);
                    return new Vector3(r * Mathf.Cos(a), tall * (.15f + .85f * u), r * Mathf.Sin(a));
                }, (u, v) => color);
            }
        }

        /// <summary>Direction i of count, spread evenly over a ball.</summary>
        public static Vector3 Spread(int i, int count)
        {
            float y = 1 - (i + .5f) * 2 / count, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f;
            return new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a));
        }

        // ---------- the die, the cards and the flat spots ----------

        /// <summary>The turn that brings a side of the die to the front.</summary>
        public static Quaternion Front(Spot spot)
        {
            return spot == Spot.Start ? Quaternion.identity : spot == Spot.End ? Quaternion.Euler(0, 90, 0) : Quaternion.Euler(-90, 0, 0);
        }

        /// <summary>A die with sides of 1. Each picture is on two opposite sides, and its blocks stand out so little that they do not show from the side.</summary>
        public static Mesh Die
        {
            get
            {
                return Get("Die", () =>
                {
                    var shape = new Shape().Cube(.13f, Ui.Cream);
                    foreach (var spot in new[] { Spot.Start, Spot.End, Spot.Anywhere })
                        for (int back = 0; back < 2; back++)
                        {
                            shape.Turn = Quaternion.Inverse(Front(spot)) * Quaternion.Euler(0, back * 180, 0);
                            for (int i = 0; i < 3; i++)
                            {
                                bool block = spot == Spot.Anywhere || i == (spot == Spot.Start ? 0 : 2);
                                shape.Offset = shape.Turn * new Vector3((i - 1) * .25f, block ? 0 : -.165f, -.5f);
                                if (block) shape.Slab(.21f, .385f, .028f, .06f, .01f, Ui.Red, Ui.Red);
                                else shape.Slab(.178f, .06f, .022f, .028f, .008f, Dash, Dash);
                            }
                        }
                    return shape;
                });
            }
        }

        /// <summary>A blank card. The letters go on the side that looks towards smaller z.</summary>
        public static Mesh Card(float width, float height, float depth, float corner)
        {
            return Get("Card" + width + "x" + height, () => new Shape().Slab(width, height, depth, corner, depth * .3f, Ui.Cream, Ui.Cream));
        }

        /// <summary>The printed back of a card, a hair above the blank card.</summary>
        public static Mesh CardBack(float width, float height, float depth, float corner)
        {
            return Get("CardBack" + width + "x" + height, () =>
            {
                float edge = corner * .8f;
                return new Shape { Offset = new Vector3(0, 0, depth / 2), Turn = Quaternion.Euler(0, 180, 0) }
                    .Slab(width - edge * 2, height - edge * 2, depth * .12f, corner * .55f, depth * .04f, Color.white, Color.white, .07f);
            });
        }

        public static Mesh Square { get { return Get("Square", () => new Shape().Square()); } }
    }
}
