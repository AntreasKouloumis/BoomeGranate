using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>The explosion, then the question of who was holding the phone. After an undo only the question comes back.</summary>
    public sealed class BoomView : View
    {
        const int Seeds = 44;

        protected override void Build()
        {
            var m = Game.Match;
            var stains = Ui.Box(Column, "Stains", 0, 0, W, H);
            var r = new System.Random();
            float cx = W / 2, cy = H * .3f;
            bool undone = m.Fuse == null;

            Stain(stains, "splatA", cx, cy, 1500, r.Next(360), Ui.Red, 0);
            Stain(stains, "splatB", 160, H * .78f, 620, r.Next(360), Ui.DarkRed, .05f);
            Stain(stains, "splatA", 940, H * .7f, 520, r.Next(360), Ui.Red, .08f);

            var boom = Ui.Label(Column, T("boom"), 20, cy - 150, 1040, 300, 210, Ui.White, TextAnchor.MiddleCenter, true, true).rectTransform;
            StartCoroutine(Ask(m, undone ? .2f : 1.5f));
            if (undone) return;
            StartCoroutine(Animate(.35f, t => boom.localScale = Vector3.one * Mathf.Max(.01f, Pop(t))));

            var shells = new[] { Ui.Picture(stains, "halfA", cx - 210, cy - 210, 420, 420).rectTransform, Ui.Picture(stains, "halfA", cx - 210, cy - 210, 420, 420).rectTransform };
            StartCoroutine(Fly(shells[0], new Vector2(-620, 1700), 300, 1.6f));
            StartCoroutine(Fly(shells[1], new Vector2(620, 1800), -340, 1.6f));
            for (int i = 0; i < Seeds; i++)
            {
                float size = 26 + (float)r.NextDouble() * 44, angle = (float)r.NextDouble() * Mathf.PI * 2, speed = 500 + (float)r.NextDouble() * 1500;
                var seed = Ui.Picture(stains, "seed", cx - size / 2, cy - size / 2, size, size).rectTransform;
                StartCoroutine(Fly(seed, new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 500), r.Next(-700, 700), 1.7f));
            }

            Game.Sounds.Boom();
            Game.StartCoroutine(Game.Shake());
        }

        void Stain(RectTransform parent, string art, float x, float y, float size, float angle, Color color, float delay)
        {
            var s = Ui.Paint(Ui.Box(parent, art, x - size / 2, y - size / 2, size, size), art, color).rectTransform;
            s.localRotation = Quaternion.Euler(0, 0, angle);
            s.localScale = Vector3.zero;
            StartCoroutine(Splash(s, delay));
        }

        static IEnumerator Splash(RectTransform s, float delay)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            yield return Animate(.18f, t => s.localScale = Vector3.one * EaseOut(t));
        }

        static IEnumerator Fly(RectTransform thing, Vector2 speed, float spin, float seconds)
        {
            var from = thing.anchoredPosition;
            yield return Animate(seconds, t =>
            {
                float s = t * seconds;
                thing.anchoredPosition = from + speed * s + new Vector2(0, -1900 * s * s);
                thing.localRotation = Quaternion.Euler(0, 0, spin * s);
            });
            thing.gameObject.SetActive(false);
        }

        IEnumerator Ask(Match m, float wait)
        {
            yield return new WaitForSeconds(wait);
            int count = m.Players.Count, columns = count <= 6 ? 2 : 3, rows = (count + columns - 1) / columns;
            float cell = count <= 6 ? 140 : 124, w = (980 - (columns - 1) * 18) / columns;
            float wordTop = H - 40 - 150, top = wordTop - 40 - rows * (cell + 16);
            var group = Ui.Box(Column, "Ask", 0, 0, W, H);

            var sheet = Ui.Panel(group, 24, top - 118, W - 48, H - top + 118 - 20, Ui.DeepBlue).transform;
            Ui.Label(sheet, T("who"), 40, 20, W - 128, 84, 52, Ui.White, TextAnchor.MiddleCenter, true, true);
            for (int i = 0; i < count; i++)
            {
                var p = m.Players[i];
                Ui.Button(group, p.Name, 50 + i % columns * (w + 18), top + i / columns * (cell + 16), w, cell, Ui.Cream, Ui.Ink, 46, () => Game.GiveCard(p));
            }

            // The Cypriot word that hides this card's letters, as a small extra.
            if (Game.Settings.ShowCypriot)
            {
                var word = Ui.Panel(group, 50, wordTop, 980, 140, Ui.Ink, 1.2f).transform;
                Ui.Label(word, T("inCyprus"), 34, 14, 912, 44, 30, Ui.Cream, TextAnchor.MiddleLeft, false, true);
                Ui.Label(word, m.Card.CypriotWord + ": " + (Texts.Greek ? m.Card.MeaningGreek : m.Card.MeaningEnglish), 34, 58, 912, 66, 46, Ui.Yellow, TextAnchor.MiddleLeft, false, true);
            }
            float home = group.anchoredPosition.y;
            yield return Animate(.3f, t => group.anchoredPosition = new Vector2(group.anchoredPosition.x, home - 900 * (1 - EaseOut(t))));
        }
    }
}
