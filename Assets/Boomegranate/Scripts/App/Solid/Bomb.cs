using UnityEngine;

namespace Boomegranate
{
    /// <summary>The pomegranate with its fuse. Unlit it only sways; lit it ticks, turns and throws sparks.</summary>
    public sealed class Bomb
    {
        const int Bits = 18;
        static readonly Color hot = new Color(1, .72f, .30f);

        readonly Stage3D stage;
        readonly Transform body;
        readonly Solid shadow;
        Solid spark, glow;
        Solid[] bits;
        Vector3 at;
        float radius;

        public Bomb(Stage3D stage, Vector3 at, float radius, bool shade = true)
        {
            this.stage = stage;
            if (shade) shadow = stage.AddSpot(Ui.Fade(Ui.Ink, .55f), false);
            body = stage.Group("Bomb");
            stage.Add(Models.Pomegranate, body, .55f);
            Move(at, radius);
            Sway(0);
        }

        public void Move(Vector3 to, float size)
        {
            at = to; radius = size;
            body.localPosition = at;
            body.localScale = Vector3.one * radius;
            if (shadow == null) return;
            // The light comes from the top left, so the shadow falls to the bottom right.
            shadow.T.localPosition = at + new Vector3(radius * .22f, -radius * .30f, radius * 1.1f);
            shadow.T.localScale = new Vector3(radius * 3.3f, radius * 3.1f, 1);
        }

        public void Sway(float time)
        {
            body.localRotation = Quaternion.Euler(-14 + 3 * Mathf.Sin(time * 1.3f), 16 * Mathf.Sin(time * .9f), 3 * Mathf.Sin(time * 1.1f));
        }

        public void Light()
        {
            glow = stage.AddSpot(hot, true);
            spark = stage.Add(Models.Spark);
            bits = new Solid[Bits];
            for (int i = 0; i < Bits; i++) bits[i] = stage.Add(Models.Ball);
        }

        /// <summary>Kick is 1 at a tick and falls to 0. Half seconds alternate between a tick and a tock, and the fruit rocks with them.</summary>
        public void Burn(float time, float kick, bool tock)
        {
            body.localScale = Vector3.one * radius * (1 + .075f * kick);
            body.localRotation = Quaternion.Euler(-14, time * 40, (tock ? -5 : 5) * kick);

            var tip = at + body.localRotation * Models.FuseTip * (radius * (1 + .075f * kick));
            float flicker = .8f + .4f * Mathf.PerlinNoise(time * 11, 0);
            spark.Place(tip, radius * .27f * flicker);
            spark.T.localRotation = Quaternion.Euler(time * 290, time * 410, time * 170);
            spark.Tint(Color.white, 1);
            glow.Place(tip + new Vector3(0, 0, -radius * .3f), radius * (1.7f + .5f * flicker));
            glow.Tint(Ui.Fade(hot, .55f * flicker), 1);
            stage.Light(tip, radius * 1.5f, hot * (1.1f * flicker));

            for (int i = 0; i < Bits; i++)
            {
                // Every bit flies for half a second, then starts again in a new direction.
                float run = time * 2 + i / (float)Bits, age = run - Mathf.Floor(run);
                var way = Models.Spread((i * 7 + (int)Mathf.Floor(run) * 5) % 31, 31);
                bits[i].Place(tip + way * (radius * (.15f + .75f * age)) + Vector3.down * (radius * .55f * age * age), radius * .034f * (1 - age));
                bits[i].Tint(Color.Lerp(new Color(1, .95f, .6f), new Color(1, .42f, .10f), age), 1);
            }
        }
    }
}
