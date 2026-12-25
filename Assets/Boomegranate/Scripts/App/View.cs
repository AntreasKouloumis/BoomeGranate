using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>
    /// One full screen. Column is a 1080-unit wide strip inside the safe area; H is its height.
    /// Animations run as coroutines on the view, so they end when the view is closed.
    /// </summary>
    public abstract class View : MonoBehaviour
    {
        protected Game Game;
        protected RectTransform Column;
        protected float H;
        public const float W = 1080;
        Stage3D stage;

        public void Open(Game game, RectTransform column, float height)
        {
            Game = game; Column = column; H = height;
            Build();
        }

        protected abstract void Build();

        /// <summary>A 3D scene over a part of the column. The next interface pieces go on top of it.</summary>
        protected Stage3D Stage(float x, float y, float width, float height) { return stage = new Stage3D(Column, x, y, width, height); }

        /// <summary>A 3D scene over the whole screen, also beyond the safe area.</summary>
        protected Stage3D Stage()
        {
            var size = Game.Cover;
            return Stage(W / 2 - size.x / 2, H / 2 - size.y / 2, size.x, size.y);
        }

        public void Close() { if (stage != null) stage.Close(); }

        /// <summary>Android back button or Escape.</summary>
        public virtual void Back() { }

        protected static string T(string key, params object[] args) { return args.Length == 0 ? Texts.Get(key) : Texts.Get(key, args); }

        /// <summary>A dark sheet over the whole screen with a title and a hint. The buttons start 350 units down. Its parent is the object to hide.</summary>
        protected RectTransform Sheet(string title, string hint)
        {
            // Wider and taller than the column, so it covers the whole screen on any shape.
            var shade = Ui.Box(Column, "Sheet", -1000, -400, W + 2000, H + 800);
            Ui.Paint(shade, null, Ui.Fade(Ui.Ink, .92f)).raycastTarget = true;
            var p = Ui.Box(shade, "Panel", 1000, 400 + H / 2 - 460, W, 920);
            Ui.Label(p, title, 50, 0, 980, 140, 110, Ui.White, TextAnchor.MiddleCenter, true, true);
            Ui.Label(p, hint, 120, 160, 840, 130, 42, Ui.Cream, TextAnchor.MiddleCenter, false, true);
            return p;
        }

        protected static IEnumerator Animate(float seconds, Action<float> step)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) { step(t / seconds); yield return null; }
            step(1);
        }

        protected static float EaseOut(float t) { return 1 - (1 - t) * (1 - t) * (1 - t); }

        /// <summary>Overshoots to about 1.1, then settles at 1.</summary>
        protected static float Pop(float t) { t -= 1; return 1 + 2.70158f * t * t * t + 1.70158f * t * t; }
    }

    /// <summary>Fires after the finger stays down for a moment, so a passing hand cannot trigger it.</summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float Seconds = .6f;
        Action held;
        RectTransform bar;
        float barWidth, down = -1;

        public static HoldButton Make(Transform parent, string words, float x, float y, float w, float h, Action held)
        {
            var box = Ui.Box(parent, "Hold", x, y, w, h);
            Ui.Paint(box, "panel", Ui.DeepBlue, 1.6f).raycastTarget = true;
            var b = box.gameObject.AddComponent<HoldButton>();
            b.held = held; b.barWidth = w - 48;
            b.bar = Ui.Box(box, "Bar", 24, h - 16, 0, 8);
            b.bar.pivot = new Vector2(0, .5f);
            b.bar.anchoredPosition = new Vector2(24, 12 - h);
            Ui.Paint(b.bar, null, Ui.Yellow);
            Ui.Label(box, words, 20, 0, w - 40, h - 10, 36, Ui.White, TextAnchor.MiddleCenter, false, true);
            return b;
        }

        /// <summary>Greys the button out. It stays on screen but does nothing.</summary>
        public void Disable()
        {
            enabled = false;
            down = -1;
            bar.sizeDelta = new Vector2(0, bar.sizeDelta.y);
            foreach (var g in GetComponentsInChildren<Graphic>()) g.color = Ui.Fade(g.color, g.color.a * .35f);
        }

        public void OnPointerDown(PointerEventData e) { down = 0; }
        public void OnPointerUp(PointerEventData e) { down = -1; }
        public void OnPointerExit(PointerEventData e) { down = -1; }

        void Update()
        {
            if (down >= 0) down += Time.unscaledDeltaTime;
            bar.sizeDelta = new Vector2(barWidth * Mathf.Clamp01(down / Seconds), bar.sizeDelta.y);
            if (down < Seconds) return;
            down = -1;
            held();
        }
    }
}
