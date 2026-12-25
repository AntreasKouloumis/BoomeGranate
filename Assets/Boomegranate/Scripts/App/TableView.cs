using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>Between rounds: the score, the die, then the pomegranate on top of the draw pile.</summary>
    public sealed class TableView : View
    {
        RectTransform die, pome;
        Image dieFace;
        Text title, hint;
        Button action, undo;
        GameObject question;
        float dieY;
        bool busy;

        protected override void Build()
        {
            var m = Game.Match;
            Ui.IconButton(Column, "icClose", 50, 30, 110, Ui.DeepBlue, Ui.White, Back);
            float header = m.CanUndo ? 620 : 850;
            if (m.CanUndo) undo = Ui.Button(Column, T("undo"), 820, 46, 210, 78, Ui.DeepBlue, Ui.White, 32, () => { if (!busy) Game.Undo(); });
            Ui.Label(Column, T("round", m.Round, m.Rounds), 180, 30, header, 62, 48, Ui.White, TextAnchor.MiddleLeft, true, true);
            Ui.Label(Column, m.Starter == null ? T("youngest") : T("starts", m.Starter.Name), 180, 92, header, 52, 38, Ui.Cream, TextAnchor.MiddleLeft, false, true);

            int count = m.Players.Count, columns = count <= 4 ? 2 : 3;
            float w = (980 - (columns - 1) * 16) / columns, y = 180;
            for (int i = 0; i < count; i++)
            {
                var p = m.Players[i];
                bool starts = p == m.Starter;
                var cell = Ui.Panel(Column, 50 + i % columns * (w + 16), y + i / columns * 96, w, 82, starts ? Ui.Yellow : Ui.DeepBlue, 1.8f).transform;
                Ui.Label(cell, p.Name, 26, 0, w - 116, 82, 36, starts ? Ui.Ink : Ui.White, TextAnchor.MiddleLeft, false, true);
                Ui.Label(cell, p.Cards.Count.ToString(), w - 90, 0, 70, 82, 42, starts ? Ui.Ink : Ui.Yellow, TextAnchor.MiddleRight, true);
            }
            y += (count + columns - 1) / columns * 96;

            float bottom = H - 40 - 170;
            dieY = y + (bottom - y - 130) / 2;
            title = Ui.Label(Column, "", 50, bottom - 170, 980, 90, 72, Ui.White, TextAnchor.MiddleCenter, true, true);
            hint = Ui.Label(Column, "", 50, bottom - 82, 980, 56, 38, Ui.Cream, TextAnchor.MiddleCenter, false, true);

            pome = Ui.Box(Column, "Pile", 540, dieY - 230, 440, 460);
            for (int i = 2; i >= 0; i--)
            {
                var card = Ui.Picture(pome, "cardBack", 60, 20, 320, 427).rectTransform;
                card.localRotation = Quaternion.Euler(0, 0, i * 5 - 4);
            }
            Ui.Picture(pome, "fuse", 200, -58, 130, 130);
            Ui.Picture(pome, "pome", 60, 40, 320, 320);
            Ui.Press(pome, Ui.Paint(pome, null, Ui.Clear), LightFuse);
            pome.gameObject.SetActive(false);

            die = Ui.Box(Column, "Die", 540 - 190, dieY - 190, 380, 380);
            dieFace = Ui.Paint(die, "dieAny", Ui.White);
            Ui.Press(die, dieFace, RollDie);

            action = Ui.Button(Column, T("roll"), 50, bottom, 980, 160, Ui.Yellow, Ui.Ink, 60, () => { if (Game.Match.Phase == Phase.Roll) RollDie(); else LightFuse(); }, true);

            var ask = Sheet(T("askEnd"), T("askEndHint"));
            Ui.Button(ask, T("keep"), 140, 350, 800, 160, Ui.Yellow, Ui.Ink, 60, Back, true);
            Ui.Button(ask, T("quit"), 140, 540, 800, 130, Ui.DeepBlue, Ui.White, 44, () => { Game.Sounds.Tap(); Game.EndMatch(); });
            question = ask.parent.gameObject;
            question.SetActive(false);

            // Reopened after a rotation or a resize with the die already thrown.
            if (m.Phase == Phase.Light) ShowSpot();
        }

        static string Face(Spot s) { return s == Spot.Start ? "dieStart" : s == Spot.End ? "dieEnd" : "dieAny"; }

        void RollDie()
        {
            if (busy || Game.Match.Phase != Phase.Roll) return;
            busy = true;
            var spot = Game.Match.Roll();
            if (undo) undo.gameObject.SetActive(false);
            Game.Sounds.Die();
            action.interactable = false;
            StartCoroutine(Rolling(spot));
        }

        IEnumerator Rolling(Spot result)
        {
            int face = 0;
            float next = 0, home = die.anchoredPosition.y;
            yield return Animate(.9f, t =>
            {
                if (t >= next && t < .85f) { dieFace.sprite = Ui.Art(Face((Spot)(face++ % 3))); next = t + .05f + t * .12f; }
                if (t >= .85f) dieFace.sprite = Ui.Art(Face(result));
                float e = EaseOut(t);
                die.localRotation = Quaternion.Euler(0, 0, 720 * (1 - e));
                die.anchoredPosition = new Vector2(540, home + Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3)) * 150 * (1 - t));
            });
            yield return new WaitForSeconds(.25f);
            float x0 = 540, x1 = 300;
            StartCoroutine(Animate(.3f, t => die.anchoredPosition = new Vector2(Mathf.Lerp(x0, x1, EaseOut(t)), home)));
            ShowSpot();
            yield return Animate(.35f, t => pome.localScale = Vector3.one * Pop(t));
            busy = false;
        }

        void ShowSpot()
        {
            var spot = Game.Match.Spot;
            dieFace.sprite = Ui.Art(Face(spot));
            if (!busy) die.anchoredPosition = new Vector2(300, die.anchoredPosition.y);
            title.text = T(spot.ToString());
            hint.text = T(spot + "Hint");
            pome.gameObject.SetActive(true);
            action.GetComponentInChildren<Text>().text = T("light");
            action.interactable = true;
        }

        void LightFuse()
        {
            if (busy || Game.Match.Phase != Phase.Light) return;
            Game.LightFuse();
        }

        /// <summary>Asks before a game with a score is thrown away. A second press closes the question.</summary>
        public override void Back()
        {
            Game.Sounds.Tap();
            if (Game.Match.Round == 1) Game.EndMatch();
            else question.SetActive(!question.activeSelf);
        }
    }
}
