using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>Players, rounds, fuse length and card languages.</summary>
    public sealed class SetupView : View
    {
        const float Gap = 14;
        Bomb bomb;

        protected override void Build()
        {
            var s = Game.Settings;
            float extra = Mathf.Max(0, H - 1800);
            float y = 24 + extra * .12f;

            var stage = Stage(0, y - 60, 290, 290);
            bomb = new Bomb(stage, stage.At(140, y + 104), 74);
            Ui.Label(Column, "Boomegranate", 250, y + 6, 780, 110, 88, Ui.White, TextAnchor.MiddleLeft, true, true);
            Ui.Label(Column, T("tagline"), 254, y + 120, 560, 56, 36, Ui.Cream, TextAnchor.MiddleLeft, false, true);
            Ui.Button(Column, Texts.Greek ? "English" : "Ελληνικά", 820, y + 122, 210, 78, Ui.DeepBlue, Ui.White, 32, () =>
            {
                Keep(); Texts.Greek = !Texts.Greek; s.Save(); Game.Sounds.Tap(); Game.Reopen();
            });

            y += 214 + extra * .12f;
            Heading(T("players"), y);
            y += 64;
            int cells = s.Names.Count < Match.MaxPlayers ? s.Names.Count + 1 : s.Names.Count;
            // The options sit above the start button. The player rows share the space that is left.
            float options = H - 40 - 140 - 34 - 3 * 116;
            int columns = cells <= 6 ? 1 : 2, rows = (cells + columns - 1) / columns;
            float w = columns == 1 ? 980 : 480, h = Mathf.Clamp((options - 30 - y) / rows - Gap, 104, 170);
            for (int i = 0; i < cells; i++)
            {
                float x = 50 + i % columns * (w + 20), cy = y + i / columns * (h + Gap);
                if (i < s.Names.Count) PlayerCell(i, x, cy, w, h);
                else
                {
                    var add = Ui.Button(Column, null, x, cy, w, h, Ui.DeepBlue, Ui.White, 0, () => { Keep(); s.Names.Add(""); Changed(); });
                    Ui.Paint(Ui.Box(add.transform, "icPlus", w / 2 - 28, (h - 14 - 56) / 2, 56, 56), "icPlus", Ui.White);
                }
            }

            y = options;
            OptionLabel(T("rounds"), y);
            Ui.IconButton(Column, "icMinus", 380, y, 104, Ui.DeepBlue, Ui.White, () => { s.Rounds = Mathf.Max(Settings.MinRounds, s.Rounds - 1); Changed(); });
            Ui.Label(Column, s.Rounds.ToString(), 494, y, 160, 96, 64, Ui.White, TextAnchor.MiddleCenter, true);
            Ui.IconButton(Column, "icPlus", 664, y, 104, Ui.DeepBlue, Ui.White, () => { s.Rounds = Mathf.Min(Settings.MaxRounds, s.Rounds + 1); Changed(); });

            y += 116;
            OptionLabel(T("fuse"), y);
            for (int i = 0; i < Settings.Fuses.Length; i++)
            {
                int option = i;
                Choice(T("seconds", Settings.Fuses[i].x, Settings.Fuses[i].y), 380 + i * 220, y, s.FuseOption == i, () => { s.FuseOption = option; Changed(); });
            }

            y += 116;
            OptionLabel(T("cards"), y);
            // Greek or English always stays on, because Cypriot letters are not checked for every die face.
            Choice(T("greek"), 380, y, s.ShowGreek, () => { s.ShowGreek = !s.ShowGreek; if (!s.ShowGreek) s.ShowEnglish = true; Changed(); });
            Choice(T("cypriot"), 600, y, s.ShowCypriot, () => { s.ShowCypriot = !s.ShowCypriot; Changed(); });
            Choice(T("english"), 820, y, s.ShowEnglish, () => { s.ShowEnglish = !s.ShowEnglish; if (!s.ShowEnglish) s.ShowGreek = true; Changed(); });

            Ui.Button(Column, T("rules"), 50, H - 180, 340, 140, Ui.DeepBlue, Ui.White, 40, () => { Keep(); Game.Sounds.Tap(); Game.Show<RulesView>(); });
            Ui.Button(Column, T("play"), 410, H - 180, 620, 140, Ui.Yellow, Ui.Ink, 56, () => { Keep(); Game.Sounds.Tap(); Game.NewMatch(); }, true);

            if (Game.Unfinished != null) AskToCarryOn(Game.Unfinished);
        }

        void Update() { bomb.Sway(Time.time); }

        void AskToCarryOn(Match m)
        {
            var p = Sheet(T("unfinished"), T("round", m.Round, m.Rounds) + "\n" + string.Join(", ", m.Players.Select(q => q.Name)));
            Ui.Button(p, T("resume"), 140, 350, 800, 160, Ui.Yellow, Ui.Ink, 60, () => { Game.Sounds.Tap(); Game.CarryOn(); }, true);
            Ui.Button(p, T("newGame"), 140, 540, 800, 130, Ui.DeepBlue, Ui.White, 44, () => { Game.Sounds.Tap(); Game.ForgetUnfinished(); });
        }

        void PlayerCell(int i, float x, float y, float w, float h)
        {
            var s = Game.Settings;
            var field = Ui.NameField(Column, s.Names[i], T("player", i + 1), x, y, w, h, w > 500 ? (int)Mathf.Min(54, h * .385f) : 40, name => { if (i < s.Names.Count) s.Names[i] = name; s.Save(); });
            if (s.Names.Count <= Match.MinPlayers) return;
            var hit = Ui.Box(field.transform, "Remove", w - 100, 0, 100, h);
            Ui.Press(hit, Ui.Paint(hit, null, Ui.Clear), () => { Keep(); s.Names.RemoveAt(i); Changed(); });
            Ui.Paint(Ui.Box(hit, "icClose", 30, h / 2 - 22, 44, 44), "icClose", Ui.Fade(Ui.Ink, .5f));
        }

        void Heading(string words, float y) { Ui.Label(Column, words, 54, y, 600, 52, 40, Ui.White, TextAnchor.MiddleLeft); }

        void OptionLabel(string words, float y) { Ui.Label(Column, words, 54, y, 310, 90, 40, Ui.White, TextAnchor.MiddleLeft, false, true); }

        void Choice(string words, float x, float y, bool on, UnityEngine.Events.UnityAction pressed)
        {
            Ui.Button(Column, words, x, y, 210, 104, on ? Ui.Cream : Ui.DeepBlue, on ? Ui.Ink : Ui.White, 34, pressed);
        }

        /// <summary>Stores a name that is still being typed when another button is tapped.</summary>
        void Keep()
        {
            var fields = Column.GetComponentsInChildren<InputField>();
            for (int i = 0; i < fields.Length && i < Game.Settings.Names.Count; i++) Game.Settings.Names[i] = fields[i].text.Trim();
        }

        void Changed()
        {
            Game.Settings.Save();
            Game.Sounds.Tap();
            Game.Reopen();
        }
    }
}
