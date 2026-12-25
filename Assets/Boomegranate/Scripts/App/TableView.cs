using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>Between rounds: the score, the die, then the pomegranate on top of the draw pile.</summary>
    public sealed class TableView : View
    {
        const float Fruit = 122;
        static readonly Quaternion seenFromAbove = Quaternion.AngleAxis(-28, Vector3.right);

        Stage3D stage;
        Die die;
        Bomb bomb;
        Transform cards;
        RectTransform dieTap, pileTap;
        Text title, hint;
        Button action, undo;
        GameObject question;
        float dieY;
        bool busy, thrown;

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
            stage = Stage();
            // The die is already on its side when the screen is built again after a rotation or a resize.
            thrown = m.Phase == Phase.Light;
            die = new Die(stage, stage.At(thrown ? 290 : 540, dieY), 275, thrown ? m.Spot : Spot.Anywhere);
            dieTap = Ui.Box(Column, "Die", 540 - 190, dieY - 190, 380, 380);
            Ui.Press(dieTap, Ui.Paint(dieTap, null, Ui.Clear), RollDie);
            pileTap = Ui.Box(Column, "Pile", 540, dieY - 230, 440, 460);
            Ui.Press(pileTap, Ui.Paint(pileTap, null, Ui.Clear), LightFuse);
            pileTap.gameObject.SetActive(false);
            title = Ui.Label(Column, "", 50, bottom - 170, 980, 90, 72, Ui.White, TextAnchor.MiddleCenter, true, true);
            hint = Ui.Label(Column, "", 50, bottom - 82, 980, 56, 38, Ui.Cream, TextAnchor.MiddleCenter, false, true);

            action = Ui.Button(Column, T("roll"), 50, bottom, 980, 160, Ui.Yellow, Ui.Ink, 60, () => { if (Game.Match.Phase == Phase.Roll) RollDie(); else LightFuse(); }, true);

            var ask = Sheet(T("askEnd"), T("askEndHint"));
            Ui.Button(ask, T("keep"), 140, 350, 800, 160, Ui.Yellow, Ui.Ink, 60, Back, true);
            Ui.Button(ask, T("quit"), 140, 540, 800, 130, Ui.DeepBlue, Ui.White, 44, () => { Game.Sounds.Tap(); Game.EndMatch(); });
            question = ask.parent.gameObject;
            question.SetActive(false);

            if (thrown) ShowSpot();
        }

        void RollDie()
        {
            if (busy || Game.Match.Phase != Phase.Roll) return;
            busy = thrown = true;
            var spot = Game.Match.Roll();
            if (undo) undo.gameObject.SetActive(false);
            Game.Sounds.Die();
            action.interactable = false;
            StartCoroutine(Rolling(spot));
        }

        IEnumerator Rolling(Spot result)
        {
            die.Throw(result, new System.Random());
            yield return Animate(1, die.Roll);
            yield return new WaitForSeconds(.15f);
            StartCoroutine(Animate(.35f, t => die.Move(stage.At(Mathf.Lerp(540, 290, EaseOut(t)), dieY))));
            ShowSpot();
            yield return Animate(.4f, t => Grow(Pop(t)));
            busy = false;
        }

        void ShowSpot()
        {
            var spot = Game.Match.Spot;
            title.text = T(spot.ToString());
            hint.text = T(spot + "Hint");
            BuildPile();
            dieTap.gameObject.SetActive(false);
            pileTap.gameObject.SetActive(true);
            action.GetComponentInChildren<Text>().text = T("light");
            action.interactable = true;
        }

        /// <summary>Five cards on the table, seen a little from above, with the pomegranate on top.</summary>
        void BuildPile()
        {
            cards = stage.Group("Pile");
            var shadow = stage.AddSpot(Ui.Fade(Ui.Ink, .5f), false, cards);
            shadow.T.localPosition = new Vector3(20, -45, 230);
            shadow.T.localScale = new Vector3(620, 420, 1);
            var flat = Quaternion.Euler(-90, 0, 0);
            float[] turns = { 9, -6, 4, -11, 2 };
            for (int i = 0; i < turns.Length; i++)
            {
                var card = stage.AddCard(cards, 300, 400, 10, 26);
                card.localRotation = seenFromAbove * Quaternion.AngleAxis(turns[i], Vector3.up) * flat;
                card.localPosition = seenFromAbove * new Vector3(0, i * 12, 0);
            }
            var contact = stage.AddSpot(Ui.Fade(Ui.Ink, .75f), false, cards);
            contact.T.localRotation = seenFromAbove * flat;
            contact.T.localPosition = seenFromAbove * new Vector3(14, turns.Length * 12, -8);
            contact.T.localScale = new Vector3(Fruit * 2.3f, Fruit * 2.1f, 1);
            bomb = new Bomb(stage, Vector3.zero, Fruit, false);
            Game.Pile = new Vector2(760, dieY + 110);
            Grow(1);
        }

        void Grow(float size)
        {
            size = Mathf.Max(.01f, size);
            cards.localPosition = stage.At(Game.Pile.x, Game.Pile.y);
            cards.localScale = Vector3.one * size;
            bomb.Move(cards.localPosition + seenFromAbove * new Vector3(0, 48 + Fruit * .84f, 0) * size, Fruit * size);
        }

        void Update()
        {
            if (!thrown) die.Sway(Time.time);
            if (bomb != null) bomb.Sway(Time.time);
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
