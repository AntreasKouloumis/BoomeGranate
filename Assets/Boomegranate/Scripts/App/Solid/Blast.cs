using UnityEngine;

namespace Boomegranate
{
    /// <summary>
    /// The explosion: a flash, a shock wave, a ball of fire that turns to smoke, the broken skin and a shower of seeds.
    /// Every piece follows a fixed path, so the whole blast is one function of time.
    /// </summary>
    public sealed class Blast
    {
        public const float Seconds = 2.1f;
        const int Seeds = 110, Puffs = 26;
        const float Fall = 2600;

        struct Piece { public Solid Solid; public Vector3 From, Speed, Axis; public Quaternion Turn; public float Spin, Size, Delay; }

        readonly Stage3D stage;
        readonly Piece[] shells = new Piece[Models.Shells], seeds = new Piece[Seeds], puffs = new Piece[Puffs];
        readonly Solid flash, glow, ring, core;
        readonly Vector3 at;
        readonly float radius;

        public Blast(Stage3D stage, Vector3 at, float radius, System.Random random)
        {
            this.stage = stage; this.at = at; this.radius = radius;
            System.Func<float, float, float> any = (a, b) => a + (b - a) * (float)random.NextDouble();
            var tilt = Quaternion.Euler(-14, any(0, 360), 0);

            for (int i = 0; i < shells.Length; i++)
            {
                Vector3 middle;
                var mesh = Models.Shell(i, out middle);
                var way = (tilt * middle).normalized;
                // The front pieces come at the viewer, the others fly past the edges.
                shells[i] = new Piece
                {
                    Solid = stage.Add(mesh, null, .4f), From = tilt * middle * radius, Turn = tilt, Size = radius, Axis = Models.Spread(random.Next(40), 40), Spin = any(260, 620),
                    Speed = new Vector3(way.x * any(900, 1500), way.y * any(700, 1200) + 620, way.z * any(900, 1700) - 250)
                };
            }
            for (int i = 0; i < Seeds; i++)
            {
                var way = Models.Spread(i, Seeds);
                float fast = any(.35f, 1);
                seeds[i] = new Piece
                {
                    Solid = stage.Add(Models.Seed, null, .9f), From = way * radius * .6f, Turn = Quaternion.FromToRotation(Vector3.up, way), Size = radius * any(.13f, .24f), Axis = Models.Spread(random.Next(40), 40), Spin = any(300, 1100),
                    Speed = new Vector3(way.x * 2100, way.y * 1900 + 500, way.z * 1500 - 300) * fast
                };
                seeds[i].Solid.Tint(Color.Lerp(Color.white, new Color(1, .75f, .75f), any(0, 1)));
            }
            for (int i = 0; i < Puffs; i++)
            {
                var way = Models.Spread(i, Puffs);
                puffs[i] = new Piece
                {
                    Solid = stage.Add(Models.Puff, null, 0), Speed = new Vector3(way.x, way.y, way.z * .6f) * radius * any(1.1f, 2.5f), Size = radius * any(.55f, 1.05f),
                    Axis = Models.Spread(random.Next(40), 40), Spin = any(-70, 70), Delay = any(0, .10f)
                };
            }
            core = stage.Add(Models.Ball, null, 0);
            ring = stage.Add(Models.Ring, null, 0);
            ring.T.localRotation = Quaternion.Euler(any(-32, 32), any(-32, 32), 0);
            glow = stage.AddSpot(Color.white, true);
            flash = stage.AddSpot(Color.white, true);
            At(0);
        }

        static float Out(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }

        /// <summary>The blast at a moment in seconds.</summary>
        public void At(float time)
        {
            foreach (var p in shells) Throw(p, time);
            foreach (var p in seeds) Throw(p, time);
            foreach (var p in puffs) Burn(p, time - p.Delay);

            float c = time / .30f;
            core.Visible = c < 1;
            core.Place(at, radius * (1 + 1.5f * Out(c)) * Mathf.Sqrt(Mathf.Clamp01(1 - c)));
            core.Tint(new Color(1, .97f, .80f), 1);

            float r = time / .45f;
            ring.Visible = r < 1;
            ring.T.localPosition = at;
            // The ring gets thinner as it grows, because only its radius keeps its size.
            ring.T.localScale = new Vector3(1, 1, 1 - Mathf.Clamp01(r) * .7f) * (radius * (1 + 5.5f * Out(r)));
            ring.Tint(Color.Lerp(new Color(1, .96f, .78f), Ui.Yellow, r), 1);

            Shine(flash, time / .22f, 26, 1.0f, new Color(1, .95f, .80f));
            Shine(glow, time / .75f, 11, .9f, new Color(1, .55f, .16f));
            stage.Light(at, radius * 5, new Color(1, .62f, .25f) * (2.2f * Mathf.Clamp01(1 - time / .7f)));
        }

        void Throw(Piece p, float time)
        {
            p.Solid.T.localPosition = at + p.From + p.Speed * time + new Vector3(0, -Fall / 2 * time * time, 0);
            p.Solid.T.localScale = Vector3.one * p.Size;
            p.Solid.T.localRotation = Quaternion.AngleAxis(p.Spin * time, p.Axis) * p.Turn;
        }

        /// <summary>White hot, then yellow, orange, red and dark smoke. Each cloud swells fast and shrinks away.</summary>
        void Burn(Piece p, float age)
        {
            float life = age / .95f;
            p.Solid.Visible = life > 0 && life < 1;
            if (life <= 0 || life >= 1) return;
            float swell = life < .22f ? Out(life / .22f) : 1 - Mathf.Pow((life - .22f) / .78f, 1.8f);
            p.Solid.Place(at + p.Speed * Out(age / .7f) + new Vector3(0, radius * .9f * life * life, 0), p.Size * swell);
            p.Solid.T.localRotation = Quaternion.AngleAxis(p.Spin * age * 3, p.Axis);
            Color a = new Color(1, .96f, .72f), b = new Color(1, .70f, .20f), c = new Color(.93f, .30f, .13f), d = new Color(.36f, .13f, .20f);
            var color = life < .16f ? Color.Lerp(a, b, life / .16f) : life < .38f ? Color.Lerp(b, c, (life - .16f) / .22f) : Color.Lerp(c, d, (life - .38f) / .34f);
            p.Solid.Tint(color, Mathf.Clamp01(1 - life / .42f));
        }

        void Shine(Solid s, float k, float size, float strength, Color color)
        {
            s.Visible = k < 1;
            s.Place(at + new Vector3(0, 0, -radius * 2.2f), radius * size);
            s.Tint(Ui.Fade(color, strength * Mathf.Clamp01(1 - k) * Mathf.Clamp01(1 - k)), 1);
        }
    }
}
