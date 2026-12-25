using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>Between rounds: the score and the die, then what the throw means and the pomegranate on top of the draw pile.</summary>
    public sealed class TableView : View
    {
        const float Fruit = 122, DieSize = 275, Note = 520;
        static readonly Quaternion seenFromAbove = Quaternion.AngleAxis(-28, Vector3.right);

        Stage3D stage;
        Die die;
        Bomb bomb;
        Transform cards;
        RectTransform dieTap, pileTap, paper, words;
        Button action, undo;
        GameObject question;
        float top, noteTop;
        Vector3 middle, slot;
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

            float bottom = H - 40 - 170, dieY = y + (bottom - y) / 2;
            top = y;
            noteTop = bottom - 40 - Note;
            // The die lies between the paper of the note and its words.
            paper = Ui.Box(Column, "Paper", 50, noteTop, 980, Note);
            stage = Stage();
            words = Ui.Box(Column, "Words", 50, noteTop, 980, Note);
            middle = stage.At(540, dieY);
            slot = stage.At(50 + 190, noteTop + 180);
            // The die is already on its side when the screen is built again after a rotation or a resize.
            thrown = m.Phase == Phase.Light;
            die = new Die(stage, middle, DieSize);
            dieTap = Ui.Box(Column, "Die", 540 - 190, dieY - 190, 380, 380);
            Ui.Press(dieTap, Ui.Paint(dieTap, null, Ui.Clear), RollDie);
            Game.Pile = new Vector2(540, (top + noteTop) / 2 + 100);
            pileTap = Ui.Box(Column, "Pile", 320, Game.Pile.y - 340, 440, 460);
            Ui.Press(pileTap, Ui.Paint(pileTap, null, Ui.Clear), LightFuse);
            pileTap.gameObject.SetActive(false);

            action = Ui.Button(Column, T("roll"), 50, bottom, 980, 160, Ui.Yellow, Ui.Ink, 60, () => { if (Game.Match.Phase == Phase.Roll) RollDie(); else LightFuse(); }, true);

            var ask = Sheet(T("askEnd"), T("askEndHint"));
            Ui.Button(ask, T("keep"), 140, 350, 800, 160, Ui.Yellow, Ui.Ink, 60, Back, true);
            Ui.Button(ask, T("quit"), 140, 540, 800, 130, Ui.DeepBlue, Ui.White, 44, () => { Game.Sounds.Tap(); Game.EndMatch(); });
            question = ask.parent.gameObject;
            question.SetActive(false);

            if (!thrown) return;
            ShowSpot();
            die.Lie(m.Spot, slot, DieSize);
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
            // Closer first, so everyone sees the thrown side. Then the die goes to its place in the note.
            const float Near = 440;
            yield return Animate(.3f, t => die.Lie(result, middle, Mathf.Lerp(DieSize, Near, EaseOut(t))));
            yield return new WaitForSeconds(.5f);
            ShowSpot();
            yield return Animate(.5f, t =>
            {
                Grow(Pop(t));
                paper.localScale = Vector3.one * Mathf.Max(.01f, Pop(t));
                // The words wait until the die is out of their way.
                words.localScale = Vector3.one * Mathf.Max(.01f, Pop(Mathf.Clamp01(t * 2 - 1)));
                die.Lie(result, Vector3.Lerp(middle, slot, EaseOut(t)), Mathf.Lerp(Near, DieSize, EaseOut(t)));
            });
            busy = false;
        }

        void ShowSpot()
        {
            WriteNote(Game.Match.Spot);
            BuildPile();
            dieTap.gameObject.SetActive(false);
            pileTap.gameObject.SetActive(true);
            action.GetComponentInChildren<Text>().text = T("light");
            action.interactable = true;
        }

        /// <summary>What the throw means: its name, the rule and an example word with the letters in red.</summary>
        void WriteNote(Spot spot)
        {
            Ui.Paint(paper, "panel", Ui.DeepBlue);
            Ui.Label(words, T(spot.ToString()), 370, 40, 570, 104, 84, Ui.Yellow, TextAnchor.MiddleLeft, true, true);
            Ui.Label(words, T(spot + "Rule"), 372, 152, 568, 164, 42, Ui.White, TextAnchor.UpperLeft, false, true);
            Ui.Label(words, T("example", T("exampleLetters")), 50, 332, 880, 50, 36, Ui.Cream, TextAnchor.MiddleLeft, false, true);
            string letters = T("exampleLetters");
            var examples = T(spot + "Words").Split(' ');
            const float Gap = 6, Space = 40;
            int count = examples.Sum(e => e.Length);
            float size = Mathf.Min(92, (880 - (examples.Length - 1) * Space - (count - examples.Length) * Gap) / count), x = 50;
            foreach (var example in examples) x = Ui.Tiles(words, example, letters, spot, x, 388 + (92 - size) / 2, size, Gap) + Space;
        }

        /// <summary>Five cards on the table, seen a little from above, with the pomegranate on top.</summary>
        void BuildPile()
        {
            cards = stage.Group("Pile");
            var shadow = stage.AddSpot(Ui.Fade(Ui.Ink, .5f), cards);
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
            var contact = stage.AddSpot(Ui.Fade(Ui.Ink, .75f), cards);
            contact.T.localRotation = seenFromAbove * flat;
            contact.T.localPosition = seenFromAbove * new Vector3(14, turns.Length * 12, -8);
            contact.T.localScale = new Vector3(Fruit * 2.3f, Fruit * 2.1f, 1);
            bomb = new Bomb(stage, Vector3.zero, Fruit, false);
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
