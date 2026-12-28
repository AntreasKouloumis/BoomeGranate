using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoomeGranate
{
    /// <summary>
    /// Collects corners and triangles, then makes a mesh out of them. Triangles run clockwise as seen from outside,
    /// which is the side Unity draws. Every colour sits on the corners, so most pieces need no picture.
    /// </summary>
    public sealed class Shape
    {
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        /// <summary>Where the next pieces go. Lets one mesh hold several parts.</summary>
        public Vector3 Offset = Vector3.zero;
        public Quaternion Turn = Quaternion.identity;

        int Corner(Vector3 point, Vector3 normal, Color color, float u, float v)
        {
            points.Add(Offset + Turn * point);
            normals.Add(Turn * normal);
            colors.Add(color);
            uvs.Add(new Vector2(u, v));
            return points.Count - 1;
        }

        void Triangle(int a, int b, int c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }

        /// <summary>
        /// A curved surface. Point gets two numbers from 0 to 1. The outside is on the side of cross(along u, along v).
        /// </summary>
        public Shape Surface(int nu, int nv, Func<float, float, Vector3> point, Func<float, float, Color> color)
        {
            int first = points.Count;
            const float e = .002f;
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float u = i / (float)nu, v = j / (float)nv;
                    // At a pole the surface has no direction along v, so the normal is taken right next to it.
                    float un = Mathf.Clamp(u, e * 2, 1 - e * 2);
                    // Unity gives up on very short vectors, so both directions get length 1 first.
                    Vector3 alongU = (point(un + e, v) - point(un - e, v)) * 100, alongV = (point(un, v + e) - point(un, v - e)) * 100;
                    var normal = Vector3.Cross(alongU.normalized, alongV.normalized).normalized;
                    Corner(point(u, v), normal, color(u, v), u, v);
                }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    int a = first + i * (nv + 1) + j, b = a + nv + 1;
                    Triangle(a, b, b + 1);
                    Triangle(a, b + 1, a + 1);
                }
            return this;
        }

        /// <summary>A cube with sides of 1 and rounded edges.</summary>
        public Shape Cube(float round, Color color)
        {
            const int steps = 5;
            float flat = .5f - round;
            var stops = new List<float>();
            for (int i = 0; i <= steps; i++) stops.Add(-flat - round * Mathf.Tan((1 - i / (float)steps) * Mathf.PI / 4));
            for (int i = 0; i <= steps; i++) stops.Add(flat + round * Mathf.Tan(i / (float)steps * Mathf.PI / 4));
            int n = stops.Count;
            foreach (var turn in new[] { Quaternion.identity, Quaternion.Euler(0, 90, 0), Quaternion.Euler(0, 180, 0), Quaternion.Euler(0, 270, 0), Quaternion.Euler(90, 0, 0), Quaternion.Euler(-90, 0, 0) })
            {
                int first = points.Count;
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                    {
                        // Each corner is pushed out from the inner cube, which makes the edges round.
                        var inner = new Vector3(Mathf.Clamp(stops[i], -flat, flat), Mathf.Clamp(stops[j], -flat, flat), -flat);
                        var way = (new Vector3(stops[i], stops[j], -.5f) - inner).normalized;
                        Corner(turn * (inner + way * round), turn * way, color, 0, 0);
                    }
                for (int i = 0; i < n - 1; i++)
                    for (int j = 0; j < n - 1; j++)
                    {
                        int a = first + i * n + j, b = a + n;
                        Triangle(a, a + 1, b + 1);
                        Triangle(a, b + 1, b);
                    }
            }
            return this;
        }

        /// <summary>A flat piece with round corners and soft edges. Its face looks towards smaller z. The picture on it runs from edge to edge.</summary>
        public Shape Slab(float width, float height, float depth, float corner, float soft, Color face, Color back, float inset = 0)
        {
            const int steps = 7;
            float half = depth / 2;
            int rim = 4 * (steps + 1), first = points.Count;
            // Four rings: the edge of the face, the two edges of the side, and the edge of the back.
            for (int ring = 0; ring < 4; ring++)
            {
                float cut = ring == 0 || ring == 3 ? soft : 0, z = ring == 0 ? -half : ring == 1 ? soft - half : ring == 2 ? half - soft : half;
                for (int i = 0; i < rim; i++)
                {
                    float angle = (i / (steps + 1) + i % (steps + 1) / (float)steps) * Mathf.PI / 2;
                    int quarter = i / (steps + 1);
                    float cx = (quarter == 0 || quarter == 3 ? 1 : -1) * (width / 2 - corner), cy = (quarter < 2 ? 1 : -1) * (height / 2 - corner);
                    float dx = Mathf.Cos(angle), dy = Mathf.Sin(angle), r = corner - cut;
                    var normal = ring == 0 ? new Vector3(dx * .4f, dy * .4f, -1) : ring == 3 ? new Vector3(dx * .4f, dy * .4f, 1) : new Vector3(dx, dy, 0);
                    Corner(new Vector3(cx + dx * r, cy + dy * r, z), normal.normalized, ring < 2 ? face : back, .5f, .5f);
                }
            }
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < rim; i++)
                {
                    int a = first + ring * rim + i, b = first + ring * rim + (i + 1) % rim;
                    Triangle(a, b, b + rim);
                    Triangle(a, b + rim, a + rim);
                }
            Lid(first, rim, -half, -1, width, height, face, inset);
            Lid(first + 3 * rim, rim, half, 1, width, height, back, inset);
            return this;
        }

        void Lid(int ring, int rim, float z, int side, float width, float height, Color color, float inset)
        {
            var normal = new Vector3(0, 0, side);
            var turn = Quaternion.Inverse(Turn);
            int middle = Corner(new Vector3(0, 0, z), normal, color, .5f, .5f), first = points.Count;
            for (int i = 0; i < rim; i++)
            {
                var p = turn * (points[ring + i] - Offset);
                Corner(p, normal, color, .5f + p.x / width * (1 - 2 * inset), .5f + p.y / height * (1 - 2 * inset));
            }
            for (int i = 0; i < rim; i++)
            {
                int a = first + i, b = first + (i + 1) % rim;
                if (side < 0) Triangle(middle, b, a); else Triangle(middle, a, b);
            }
        }

        /// <summary>A flat square that faces the viewer, for shadows and glows.</summary>
        public Shape Square()
        {
            var n = new Vector3(0, 0, -1);
            int a = Corner(new Vector3(-.5f, -.5f, 0), n, Color.white, 0, 0);
            Corner(new Vector3(-.5f, .5f, 0), n, Color.white, 0, 1);
            Corner(new Vector3(.5f, .5f, 0), n, Color.white, 1, 1);
            Corner(new Vector3(.5f, -.5f, 0), n, Color.white, 1, 0);
            Triangle(a, a + 1, a + 2);
            Triangle(a, a + 2, a + 3);
            return this;
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(points);
            m.SetNormals(normals);
            m.SetColors(colors);
            m.SetUVs(0, uvs);
            m.SetTriangles(triangles, 0);
            return m;
        }
    }
}
