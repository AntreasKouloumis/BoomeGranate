using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>The ticking round. The phone is the bomb, so nothing here reacts to a short tap.</summary>
    public sealed class LiveView : View
    {
        RectTransform card, pome, spark;
        GameObject front, back, pausePanel;
        HoldButton retake;
        float cardHeight;
        bool turning;

        protected override void Build()
        {
            var m = Game.Match;

            var strip = Ui.Panel(Column, 50, 30, 980, 150, Ui.Yellow, 1.2f).transform;
            Ui.Picture(strip, m.Spot == Spot.Start ? "dieStart" : m.Spot == Spot.End ? "dieEnd" : "dieAny", 22, 15, 120, 120);
            Ui.Label(strip, T(m.Spot.ToString()), 166, 12, 790, 78, 62, Ui.Ink, TextAnchor.MiddleLeft, true, true);
            Ui.Label(strip, T(m.Spot + "Hint"), 168, 88, 790, 46, 34, Ui.Ink, TextAnchor.MiddleLeft, false, true);

            float pomeSize = Mathf.Clamp(H * .27f, 440, 640), cardTop = 214;
            cardHeight = H - cardTop - pomeSize - 210;
            card = Ui.Box(Column, "Card", 50, cardTop, 980, cardHeight);
            back = Ui.Fill(card, "Back").gameObject;
            Ui.Paint((RectTransform)back.transform, "cardBack", Ui.White);
            Letters();

            float py = cardTop + cardHeight + 60;
            pome = Ui.Box(Column, "Pome", 540 - pomeSize / 2, py, pomeSize, pomeSize);
            var fuse = Ui.Picture(pome, "fuse", pomeSize * .43f, -pomeSize * .1f, pomeSize * .3f, pomeSize * .3f).rectTransform;
            Ui.Picture(pome, "pome", 0, 0, pomeSize, pomeSize);
            float ss = pomeSize * .3f;
            spark = Ui.Picture(fuse, "spark", pomeSize * .24f - ss / 2, pomeSize * .07f - ss / 2, ss, ss).rectTransform;

            HoldButton.Make(Column, T("hold"), 50, H - 116, 480, 86, Pause);
            retake = HoldButton.Make(Column, T("retake"), 550, H - 116, 480, 86, Retake);
            if (!m.CanRetake) retake.Disable();

            PausePanel();
            Game.Sounds.Light();
            Game.Sounds.Card();
            Game.Sounds.StartClock();
            StartCoroutine(Flip());
        }

        /// <summary>Writes the letters on a front side that is still turned away.</summary>
        void Letters()
        {
            front = Ui.Fill(card, "Front").gameObject;
            Ui.Paint((RectTransform)front.transform, "panel", Ui.Cream);
            front.SetActive(false);
            Rows(Game.Match.Card, Game.Match.Spot, cardHeight);
        }

        /// <summary>One new card per round. The fuse keeps burning.</summary>
        void Retake()
        {
            if (turning || !Game.Match.CanRetake) return;
            Game.Retake();
            retake.Disable();
            front.SetActive(false);
            Destroy(front);
            Letters();
            back.SetActive(true);
            StartCoroutine(Flip());
        }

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
            if (!first) Ui.Paint(Ui.Box(front.transform, "Line", 50, y - 2, 880, 4), null, Ui.Fade(Ui.Ink, .15f));
            first = false;
            Ui.Label(front.transform, language, 50, y + 14, 400, 44, 32, Ui.Fade(Ui.Ink, .7f), TextAnchor.MiddleLeft);
            // Long groups shrink, so the three dots on each side stay on the card.
            int size = (int)Mathf.Min(h * .62f, 230, 432 / (letters.Length * .475f + .765f));
            float width = letters.Length * size * .95f, mid = y + h / 2 + 14, dot = size * .15f;
            Ui.Label(front.transform, letters, 0, mid - h * .4f, 980, h * .8f, size, color, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < 3; i++)
            {
                float away = 490 - width / 2 - 34 - (i + 1) * dot * 1.7f;
                if (spot != Spot.Start) Dot(away, mid + size * .22f, dot);
                if (spot != Spot.End) Dot(980 - away - dot, mid + size * .22f, dot);
            }
            y += h;
        }

        void Dot(float x, float y, float size) { Ui.Paint(Ui.Box(front.transform, "dot", x, y, size, size), "dot", Ui.Fade(Ui.Ink, .3f)); }

        IEnumerator Flip()
        {
            turning = true;
            yield return Animate(.14f, t => card.localScale = new Vector3(Mathf.Max(.02f, 1 - t), 1, 1));
            back.SetActive(false); front.SetActive(true);
            yield return Animate(.2f, t => card.localScale = new Vector3(Mathf.Max(.02f, EaseOut(t)), 1, 1));
            turning = false;
        }

        void Update()
        {
            var fuse = Game.Match.Fuse;
            if (fuse.Paused) return;
            float kick = 1 - EaseOut(Game.Sounds.Beat);
            pome.localScale = Vector3.one * (1 + .07f * kick);
            spark.localRotation = Quaternion.Euler(0, 0, Time.time * 260);
            spark.localScale = Vector3.one * (.85f + .25f * Mathf.PerlinNoise(Time.time * 9, 0));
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
