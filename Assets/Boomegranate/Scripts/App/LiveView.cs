using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>The ticking round. The phone is the bomb, so nothing here reacts to a short tap.</summary>
    public sealed class LiveView : View
    {
        const float Flight = .55f, CardTop = 214;

        Stage3D stage;
        PlayCard card;
        RectTransform slot;
        Bomb bomb;
        Vector3 bombHome, bombStart;
        float radius, clock, cardHeight;
        HoldButton retake;
        bool turning;
        GameObject pausePanel;

        protected override void Build()
        {
            var m = Game.Match;

            var strip = Ui.Panel(Column, 50, 30, 980, 150, Ui.Yellow, 1.2f).transform;
            Ui.Picture(strip, m.Spot == Spot.Start ? "dieStart" : m.Spot == Spot.End ? "dieEnd" : "dieAny", 22, 15, 120, 120);
            Ui.Label(strip, T(m.Spot.ToString()), 166, 12, 790, 78, 62, Ui.Ink, TextAnchor.MiddleLeft, true, true);
            Ui.Label(strip, T(m.Spot + "Hint"), 168, 88, 790, 46, 34, Ui.Ink, TextAnchor.MiddleLeft, false, true);

            float pomeSize = PomeSize(H);
            cardHeight = H - CardTop - pomeSize - 210;
            radius = Radius(H);
            stage = Stage();
            slot = Ui.Box(Column, "Card", 50, CardTop, 980, cardHeight);
            Deal();

            float py = CardTop + cardHeight + 60;
            bombHome = stage.At(540, py + pomeSize * .6f);
            // The fruit starts in front of the card, so the two never cut through each other.
            bombStart = stage.At(Game.Pile.x, Game.Pile.y - 140, -170);
            bomb = new Bomb(stage, bombStart, 122);
            bomb.Light();
            bomb.Burn(0, 0, false);

            HoldButton.Make(Column, T("hold"), 50, H - 116, 480, 86, Pause);
            retake = HoldButton.Make(Column, T("retake"), 550, H - 116, 480, 86, Retake);
            if (!m.CanRetake) retake.Disable();

            PausePanel();
            Game.Sounds.Light();
            Game.Sounds.Card();
            Game.Sounds.StartClock();
        }

        void Deal()
        {
            card = new PlayCard(stage, stage.At(540, CardTop + cardHeight / 2), stage.At(Game.Pile.x, Game.Pile.y, 60), 980, cardHeight, Column.GetComponentInParent<Canvas>().scaleFactor);
            Rows(Game.Match.Card, Game.Match.Spot, cardHeight);
            StartCoroutine(Flip(card));
        }

        /// <summary>One new card per round. The fuse keeps burning.</summary>
        void Retake()
        {
            if (turning || !Game.Match.CanRetake) return;
            Game.Retake();
            retake.Disable();
            StartCoroutine(Return(card));
            Deal();
        }

        static IEnumerator Return(PlayCard old)
        {
            old.PickUp();
            yield return Animate(.5f, old.Leave);
            old.Remove();
        }

        public static float PomeSize(float h) { return Mathf.Clamp(h * .27f, 440, 640); }

        /// <summary>The radius of the pomegranate without its crown.</summary>
        public static float Radius(float h) { return PomeSize(h) * .375f; }

        void Rows(Card c, Spot spot, float height)
        {
            var s = Game.Settings;
            int full = (s.ShowGreek ? 1 : 0) + (s.ShowEnglish ? 1 : 0);
            float unit = (height - 40) / (full + (s.ShowCypriot ? .62f : 0)), y = 20;
            bool first = true;
            if (s.ShowGreek) Row(c.Greek, T("greek"), spot, ref y, unit, Ui.Ink, ref first);
            if (s.ShowCypriot) Row(c.Cypriot, T("cypriot"), spot, ref y, unit * .62f, Ui.Red, ref first);
            if (s.ShowEnglish) Row(c.English, T("english"), spot, ref y, unit, Ui.Ink, ref first);
        }

        /// <summary>The letters, with dots on the side where the rest of the word goes.</summary>
        void Row(string letters, string language, Spot spot, ref float y, float h, Color color, ref bool first)
        {
            if (!first) Ui.Paint(Ui.Box(card.Front, "Line", 50, y - 2, 880, 4), null, Ui.Fade(Ui.Ink, .15f));
            first = false;
            Ui.Label(card.Front, language, 50, y + 14, 400, 44, 32, Ui.Fade(Ui.Ink, .7f), TextAnchor.MiddleLeft);
            // Long groups shrink, so the three dots on each side stay on the card.
            int size = (int)Mathf.Min(h * .62f, 230, 432 / (letters.Length * .475f + .765f));
            float width = letters.Length * size * .95f, mid = y + h / 2 + 14, dot = size * .15f;
            Ui.Label(card.Front, letters, 0, mid - h * .4f, 980, h * .8f, size, color, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < 3; i++)
            {
                float away = 490 - width / 2 - 34 - (i + 1) * dot * 1.7f;
                if (spot != Spot.Start) Dot(away, mid + size * .22f, dot);
                if (spot != Spot.End) Dot(980 - away - dot, mid + size * .22f, dot);
            }
            y += h;
        }

        void Dot(float x, float y, float size) { Ui.Paint(Ui.Box(card.Front, "dot", x, y, size, size), "dot", Ui.Fade(Ui.Ink, .3f)); }

        IEnumerator Flip(PlayCard c)
        {
            turning = true;
            yield return Animate(.8f, c.Come);
            c.Rest(slot);
            turning = false;
        }

        void Update()
        {
            var fuse = Game.Match.Fuse;
            if (fuse.Paused) return;
            clock += Time.deltaTime;
            float go = Mathf.Clamp01(clock / Flight);
            if (go < 1 || clock - Time.deltaTime < Flight)
                bomb.Move(Vector3.Lerp(bombStart, bombHome, EaseOut(go)) + new Vector3(0, 0, -200 * Mathf.Sin(go * Mathf.PI)), Mathf.Lerp(122, radius, EaseOut(go)));
            bomb.Burn(clock, 1 - EaseOut(Game.Sounds.Beat), Game.Sounds.Tock);
            if (Game.Match.Burn(Time.deltaTime)) { Game.Sounds.StopClock(); Game.Show<BoomView>(); }
        }

        void PausePanel()
        {
            var p = Sheet(T("paused"), T("pausedHint"));
            Ui.Button(p, T("resume"), 140, 350, 800, 160, Ui.Yellow, Ui.Ink, 60, Resume, true);
            Ui.Button(p, T("redo"), 140, 540, 800, 130, Ui.DeepBlue, Ui.White, 44, () => { Game.Sounds.StopClock(); Game.Sounds.Tap(); Game.Match.CancelRound(); Game.Show<TableView>(); });
            Ui.Button(p, T("quit"), 140, 700, 800, 130, Ui.DeepBlue, Ui.White, 44, () => { Game.Sounds.StopClock(); Game.Sounds.Tap(); Game.EndMatch(); });
            pausePanel = p.parent.gameObject;
            pausePanel.SetActive(false);
        }

        void Pause()
        {
            var fuse = Game.Match.Fuse;
            if (fuse == null || fuse.Paused || fuse.Out) return;
            fuse.Paused = true;
            Game.Sounds.PauseClock();
            pausePanel.SetActive(true);
        }

        void Resume()
        {
            Game.Match.Fuse.Paused = false;
            pausePanel.SetActive(false);
            Game.Sounds.ResumeClock();
        }

        public override void Back() { Pause(); }

        /// <summary>A phone call or a switch to another app stops the fuse.</summary>
        void OnApplicationPause(bool away) { if (away && pausePanel) Pause(); }
    }
}
