using UnityEngine;

namespace Boomegranate
{
    public sealed class RulesView : View
    {
        protected override void Build()
        {
            Ui.IconButton(Column, "icBack", 50, 30, 120, Ui.DeepBlue, Ui.White, Back);
            Ui.Label(Column, T("rules"), 200, 30, 830, 106, 64, Ui.White, TextAnchor.MiddleLeft, true, true);

            float paper = H - 180 - 40;
            var p = Ui.Panel(Column, 50, 180, 980, paper, Ui.Cream).transform;
            float step = Mathf.Min(210, (paper - 420) / 5), y = 40;
            for (int i = 1; i <= 5; i++, y += step)
            {
                Ui.Label(p, i.ToString(), 36, y, 100, step - 20, 72, Ui.Red, TextAnchor.UpperCenter, true);
                Ui.Label(p, T("rule" + i), 150, y + 12, 780, step - 24, 42, Ui.Ink, TextAnchor.UpperLeft, false, true);
            }
            Ui.Panel(p, 40, y + 4, 900, 4, Ui.Fade(Ui.Ink, .2f)).type = UnityEngine.UI.Image.Type.Simple;
            Ui.Label(p, T("agree"), 50, y + 28, 880, 60, 44, Ui.Red, TextAnchor.MiddleLeft, false, true);
            Ui.Label(p, T("agreeList"), 50, y + 98, 880, 230, 42, Ui.Ink, TextAnchor.UpperLeft, false, true);
        }

        public override void Back() { Game.Sounds.Tap(); Game.Show<SetupView>(); }
    }
}
