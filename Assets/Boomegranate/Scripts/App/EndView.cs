using System.Collections;
using System.Linq;
using UnityEngine;

namespace Boomegranate
{
    /// <summary>The winner and the final table.</summary>
    public sealed class EndView : View
    {
        protected override void Build()
        {
            var m = Game.Match;
            var leaders = m.Leaders();
            var names = string.Join(", ", leaders.Select(p => p.Name));

            var rain = Ui.Box(Column, "Rain", 0, 0, W, H);
            var r = new System.Random();
            // Seeds wait well above the column, because the camera hole leaves a visible strip up there.
            for (int i = 0; i < 26; i++) StartCoroutine(Fall(Ui.Picture(rain, "seed", r.Next(0, 1040), -300, 44, 44).rectTransform, (float)r.NextDouble() * 3, 2.4f + (float)r.NextDouble() * 1.6f));

            Ui.Label(Column, leaders.Count == 1 ? T("wins", names) : T("tie", names), 50, 104, 980, 200, 96, Ui.White, TextAnchor.MiddleCenter, true, true);
            Ui.Label(Column, T("fewest", m.Rounds), 50, 310, 980, 60, 40, Ui.Cream, TextAnchor.MiddleCenter, false, true);

            var table = m.Standings();
            float space = H - 420 - 270, row = Mathf.Min(116, space / table.Count);
            for (int i = 0; i < table.Count; i++)
            {
                bool best = leaders.Contains(table[i]);
                var line = Ui.Panel(Column, 50, 420 + i * row, 980, row - 14, best ? Ui.Yellow : Ui.DeepBlue, 1.6f).transform;
                Ui.Label(line, table[i].Name, 40, 0, 640, row - 14, 46, best ? Ui.Ink : Ui.White, TextAnchor.MiddleLeft, false, true);
                Ui.Label(line, table[i].Cards.Count.ToString(), 740, 0, 200, row - 14, 54, best ? Ui.Ink : Ui.Yellow, TextAnchor.MiddleRight, true);
            }

            Ui.Button(Column, T("undo"), 820, 20, 210, 78, Ui.DeepBlue, Ui.White, 32, Game.Undo);
            Ui.Button(Column, T("setup"), 50, H - 200, 440, 160, Ui.DeepBlue, Ui.White, 42, Back);
            Ui.Button(Column, T("again"), 510, H - 200, 520, 160, Ui.Yellow, Ui.Ink, 50, () => { Game.Sounds.Tap(); Game.NewMatch(); }, true);
            Game.Sounds.Win();
        }

        IEnumerator Fall(RectTransform seed, float delay, float seconds)
        {
            var from = seed.anchoredPosition;
            yield return new WaitForSeconds(delay);
            while (true)
                yield return Animate(seconds, t =>
                {
                    seed.anchoredPosition = from + new Vector2(Mathf.Sin(t * 9) * 26, -t * (H + 600));
                    seed.localRotation = Quaternion.Euler(0, 0, t * 400);
                });
        }

        public override void Back() { Game.Sounds.Tap(); Game.EndMatch(); }
    }
}
