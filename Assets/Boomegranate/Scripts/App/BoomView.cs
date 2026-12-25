using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>The explosion, then the question of who was holding the phone. After an undo only the question comes back.</summary>
    public sealed class BoomView : View
    {
        /// <summary>The height of the panel with the example words.</summary>
        const float Said = 216;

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

            Stage3D stage = undone ? null : Stage();
            var boom = Ui.Box(Column, "Boom", 20, cy - 150, 1040, 300);
            // Dark copies under the word make its letters look solid.
            for (int i = 7; i >= 0; i--) Ui.Label(boom, T("boom"), i * 1.5f, i * 3, 1040, 300, 210, i == 0 ? Ui.White : Ui.DarkRed, TextAnchor.MiddleCenter, true, true);
            StartCoroutine(Ask(m, undone ? .2f : 1.5f));
            if (undone) return;
            StartCoroutine(Word(boom));
            StartCoroutine(Explode(stage, new Blast(stage, stage.At(cx, cy), LiveView.Radius(H), r)));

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

        /// <summary>The word waits for the flash to fade, then pops up.</summary>
        static IEnumerator Word(RectTransform word)
        {
            word.localScale = Vector3.zero;
            yield return new WaitForSeconds(.12f);
            yield return Animate(.35f, t => word.localScale = Vector3.one * Mathf.Max(.01f, Pop(t)));
        }

        static IEnumerator Explode(Stage3D stage, Blast blast)
        {
            yield return Animate(Blast.Seconds, t => blast.At(t * Blast.Seconds));
            stage.Hide();
        }

        IEnumerator Ask(Match m, float wait)
        {
            yield return new WaitForSeconds(wait);
            int count = m.Players.Count, columns = count <= 6 ? 2 : 3, rows = (count + columns - 1) / columns;
            float cell = count <= 6 ? 140 : 124, w = (980 - (columns - 1) * 18) / columns;
            float wordTop = H - 50 - Said, top = wordTop - 40 - rows * (cell + 16);
            var group = Ui.Box(Column, "Ask", 0, 0, W, H);

            var sheet = Ui.Panel(group, 24, top - 118, W - 48, H - top + 118 - 20, Ui.DeepBlue).transform;
            Ui.Label(sheet, T("who"), 40, 20, W - 128, 84, 52, Ui.White, TextAnchor.MiddleCenter, true, true);
            for (int i = 0; i < count; i++)
            {
                var p = m.Players[i];
                Ui.Button(group, p.Name, 50 + i % columns * (w + 18), top + i / columns * (cell + 16), w, cell, Ui.Cream, Ui.Ink, 46, () => Game.GiveCard(p));
            }

            Example(Ui.Panel(group, 50, wordTop, 980, Said, Ui.Ink, 1.2f).transform, m.Card, m.Spot);
            float home = group.anchoredPosition.y;
            yield return Animate(.3f, t => group.anchoredPosition = new Vector2(group.anchoredPosition.x, home - 900 * (1 - EaseOut(t))));
        }

        /// <summary>Words that would have saved the player. They have the letters where the die wanted them.</summary>
        void Example(Transform panel, Card card, Spot spot)
        {
            var s = Game.Settings;
            bool cypriot = s.ShowCypriot && Card.Obeys(card.CypriotWord, card.Cypriot, spot);
            Ui.Label(panel, T(spot + "Said"), 34, 14, 912, 44, 32, Ui.Cream, TextAnchor.MiddleLeft, false, true);

            const float Gap = 4, Space = 36;
            var said = card.Example(spot);
            bool both = s.ShowGreek && s.ShowEnglish;
            int count = (s.ShowGreek ? said[0].Length : 0) + (s.ShowEnglish ? said[1].Length : 0);
            float size = Mathf.Min(76, (912 - (both ? Space : 0) - (count - 1) * Gap) / count), x = 34, y = cypriot ? 68 : 88;
            y += (76 - size) / 2;
            if (s.ShowGreek) x = Ui.Tiles(panel, said[0], card.Greek, spot, x, y, size, Gap) + Space;
            if (s.ShowEnglish) Ui.Tiles(panel, said[1], card.English, spot, x, y, size, Gap);
            if (cypriot) Ui.Label(panel, T("inCyprus", card.CypriotWord, Texts.Greek ? card.MeaningGreek : card.MeaningEnglish), 34, 156, 912, 48, 36, Ui.Yellow, TextAnchor.MiddleLeft, false, true);
        }
    }
}
