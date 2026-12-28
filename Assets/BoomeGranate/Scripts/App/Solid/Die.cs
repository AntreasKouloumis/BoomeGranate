using UnityEngine;

namespace BoomeGranate
{
    /// <summary>The die. It waits at a tilt. After a throw it is seen straight from above, so only the thrown side shows.</summary>
    public sealed class Die
    {
        /// <summary>How long a throw takes. The first two landings match the two loudest knocks in the sound.</summary>
        public const float Seconds = 1;
        static readonly float[] hits = { 0, .33f, .66f, .84f }, heights = { 1.9f, .85f, .22f };
        static readonly Quaternion tilt = Quaternion.AngleAxis(-15, Vector3.right) * Quaternion.AngleAxis(19, Vector3.up) * Models.Front(Spot.Anywhere);

        readonly Transform t;
        readonly Solid shadow;
        readonly Vector3 eye;
        float size, side;
        Vector3 home, spin;
        Quaternion from, to;

        public Die(Stage3D stage, Vector3 at, float size)
        {
            eye = stage.Eye;
            shadow = stage.AddSpot(Color.black);
            t = stage.Add(Models.Die, null, .22f).T;
            home = at;
            this.size = size;
            Sway(0);
        }

        /// <summary>A slow sway before the throw.</summary>
        public void Sway(float time)
        {
            Put(Vector3.zero, .05f + .05f * Mathf.Sin(time * 2), Quaternion.Euler(5 * Mathf.Sin(time * 1.1f), 9 * Mathf.Sin(time * .8f), 0) * tilt);
        }

        /// <summary>Lies still with this side square to the viewer.</summary>
        public void Lie(Spot spot, Vector3 at, float size)
        {
            home = at;
            this.size = size;
            Put(Vector3.zero, 0, Above(spot));
        }

        Quaternion Above(Spot spot) { return Quaternion.FromToRotation(Vector3.back, eye - home) * Models.Front(spot); }

        /// <summary>Starts a throw from the way the die lies now.</summary>
        public void Throw(Spot result, System.Random random)
        {
            from = t.localRotation;
            to = Above(result);
            side = random.Next(2) == 0 ? -1 : 1;
            spin = new Vector3(-1, side * (.35f + .5f * (float)random.NextDouble()), .5f - (float)random.NextDouble()).normalized;
        }

        /// <summary>The throw at a moment from 0 to 1.</summary>
        public void Roll(float moment)
        {
            float now = moment * Seconds, lift = 0;
            for (int i = 0; i < heights.Length; i++)
                if (now >= hits[i] && now < hits[i + 1])
                {
                    float s = (now - hits[i]) / (hits[i + 1] - hits[i]);
                    lift = heights[i] * 4 * s * (1 - s);
                }
            // Three whole turns on top of the way from the old side to the new one, so it always stops on the thrown side.
            float turned = 1 - Mathf.Pow(1 - Mathf.Clamp01(now / hits[3]), 1.7f);
            var turn = Quaternion.AngleAxis(1080 * turned, spin) * Quaternion.Slerp(from, to, turned);
            Put(new Vector3(side * size * .75f * Mathf.Sin(turned * Mathf.PI), 0, 0), lift, turn);
        }

        /// <summary>Lift is the height above the table in die sizes. Up means towards the viewer and a little up the screen.</summary>
        void Put(Vector3 aside, float lift, Quaternion turn)
        {
            t.localPosition = home + aside + new Vector3(0, lift * size * .45f, -lift * size);
            t.localRotation = turn;
            t.localScale = Vector3.one * size;
            shadow.T.localPosition = home + aside + new Vector3(size * (.10f + .30f * lift), -size * (.20f + .25f * lift), size * .9f);
            shadow.T.localScale = new Vector3(1, .86f, 1) * (size * (2.3f + .5f * lift));
            shadow.Tint(Ui.Fade(Ui.Ink, .62f / (1 + lift)));
        }
    }
}
