using UnityEngine;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>
    /// The big card of a round. In the air its letters are part of the 3D card. At rest they are plain interface text
    /// in the same place, which keeps them sharp.
    /// </summary>
    public sealed class PlayCard
    {
        const float Depth = 18;

        readonly Transform card;
        readonly RectTransform face;
        readonly Vector3 home, start;
        /// <summary>The letters go in here.</summary>
        public readonly RectTransform Front;

        /// <summary>Home is the middle of the resting card and start is the draw pile. Pixels is the screen pixels per interface unit.</summary>
        public PlayCard(Stage3D stage, Vector3 home, Vector3 start, float width, float height, float pixels)
        {
            // The front lies exactly on the interface, so the letters do not jump when they move there.
            this.home = home + new Vector3(0, 0, Depth / 2);
            this.start = start;
            card = stage.AddCard(null, width, height, Depth, 48);
            var letters = new GameObject("Letters", typeof(Canvas), typeof(CanvasScaler));
            letters.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            letters.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = pixels;
            face = letters.GetComponent<RectTransform>();
            face.SetParent(card, false);
            face.sizeDelta = new Vector2(width, height);
            face.localPosition = new Vector3(0, 0, -Depth / 2 - 1);
            Front = Ui.Fill(face, "Front");
            Come(0);
        }

        /// <summary>The card leaves the pile face down, comes up and turns over until the letters face the players.</summary>
        public void Come(float t)
        {
            float go = 1 - Mathf.Pow(1 - Mathf.Clamp01(t * 1.25f), 3), over = t * t * (3 - 2 * t), arc = Mathf.Sin(t * Mathf.PI);
            card.localPosition = Vector3.Lerp(start, home, go) + new Vector3(0, 0, -160 * arc);
            card.localRotation = Quaternion.Euler(0, 16 * arc, -8 * arc) * Quaternion.AngleAxis(Mathf.Lerp(-118, -360, over), Vector3.right);
            card.localScale = Vector3.one * Mathf.Lerp(.31f, 1, go);
        }

        public void Rest(Transform slot) { Front.SetParent(slot, false); }

        public void PickUp() { Front.SetParent(face, false); }

        /// <summary>A returned card flies off over the left edge.</summary>
        public void Leave(float t)
        {
            card.localPosition = home + new Vector3(-1900 * t * t, 700 * t, -420 * Mathf.Sin(t * Mathf.PI) - 60 * t);
            card.localRotation = Quaternion.Euler(-25 * t, -75 * t, 38 * t);
        }

        public void Remove() { Object.Destroy(card.gameObject); }
    }
}
