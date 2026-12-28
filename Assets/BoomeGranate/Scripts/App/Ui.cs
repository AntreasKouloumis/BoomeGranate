using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BoomeGranate
{
    /// <summary>
    /// Builds every interface element in code. Positions are measured from the top left corner
    /// of the parent in canvas units (1080 wide), so a layout reads like coordinates on paper.
    /// </summary>
    public static class Ui
    {
        public static readonly Color Ink = Hex(0x12283B), Cream = Hex(0xFFF3DF), Red = Hex(0xC8163A), DarkRed = Hex(0x8E0B2B),
            Yellow = Hex(0xFFC43D), Blue = Hex(0x17618F), DeepBlue = Hex(0x0B3F62), White = Color.white, Clear = new Color(1, 1, 1, 0);

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static Font display, text;

        static Color Hex(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }
        public static Color Fade(Color c, float a) { c.a = a; return c; }

        static Font Display { get { return display ? display : display = Resources.Load<Font>("BoomeGranate/Fonts/BoomDisplay"); } }
        static Font Body { get { return text ? text : text = Resources.Load<Font>("BoomeGranate/Fonts/BoomText"); } }

        public static Sprite Art(string name)
        {
            Sprite s;
            if (sprites.TryGetValue(name, out s) && s) return s;
            var t = Resources.Load<Texture2D>("BoomeGranate/Art/" + name);
            // The two stretchable shapes keep their 48 px corners.
            var border = name == "panel" || name == "button" ? new Vector4(48, 48, 48, 48) : Vector4.zero;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, border);
            sprites[name] = s;
            return s;
        }

        public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(.5f, .5f);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
            return r;
        }

        /// <summary>A box that covers its parent.</summary>
        public static RectTransform Fill(Transform parent, string name)
        {
            var r = Box(parent, name, 0, 0, 0, 0);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        public static Image Paint(RectTransform box, string art, Color color, float corner = 1)
        {
            var i = box.gameObject.AddComponent<Image>();
            if (art != null)
            {
                i.sprite = Art(art);
                if (i.sprite.border != Vector4.zero) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = corner; }
            }
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        public static Image Picture(Transform parent, string art, float x, float y, float w, float h)
        {
            return Paint(Box(parent, art, x, y, w, h), art, White);
        }

        public static Image Panel(Transform parent, float x, float y, float w, float h, Color color, float corner = 1)
        {
            return Paint(Box(parent, "Panel", x, y, w, h), "panel", color, corner);
        }

        public static Text Label(Transform parent, string words, float x, float y, float w, float h, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, bool big = false, bool shrink = false)
        {
            var t = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            t.font = big ? Display : Body;
            t.text = words;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = shrink ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
            if (shrink) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = size; }
            return t;
        }

        /// <summary>A word in letter tiles. The letters of the card are red. Returns where the word ends.</summary>
        public static float Tiles(Transform parent, string word, string letters, Spot spot, float x, float y, float size, float gap)
        {
            int first = spot == Spot.End ? word.Length - letters.Length : word.IndexOf(letters, StringComparison.Ordinal);
            for (int i = 0; i < word.Length; i++, x += size + gap)
            {
                bool given = i >= first && i < first + letters.Length;
                var tile = Panel(parent, x, y, size, size, given ? Red : Cream, 230 / size).transform;
                Label(tile, word[i].ToString(), 0, 0, size, size, Mathf.RoundToInt(size * .6f), given ? White : Ink, TextAnchor.MiddleCenter, true).horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            return x - gap;
        }

        public static Button Button(Transform parent, string words, float x, float y, float w, float h, Color color, Color ink, int size,
            UnityAction pressed, bool big = false)
        {
            var box = Box(parent, "Button", x, y, w, h);
            var b = Press(box, Paint(box, "button", color), pressed);
            // The button art has a lip at the bottom, so the label is centred on the face above it.
            if (words != null) Label(box, words, 24, 0, w - 48, h - 14, size, ink, TextAnchor.MiddleCenter, big, true);
            return b;
        }

        public static Button IconButton(Transform parent, string icon, float x, float y, float size, Color color, Color ink, UnityAction pressed)
        {
            var b = Button(parent, null, x, y, size, size, color, ink, 0, pressed);
            float s = size * .5f;
            Paint(Box(b.transform, icon, (size - s) / 2, (size - 14 - s) / 2, s, s), icon, ink);
            return b;
        }

        /// <summary>Makes any painted box tappable.</summary>
        public static Button Press(RectTransform box, Image image, UnityAction pressed)
        {
            image.raycastTarget = true;
            var b = box.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            var c = b.colors;
            c.pressedColor = new Color(.82f, .82f, .82f);
            c.disabledColor = new Color(1, 1, 1, .4f);
            c.fadeDuration = .05f;
            b.colors = c;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            if (pressed != null) b.onClick.AddListener(pressed);
            return b;
        }

        public static InputField NameField(Transform parent, string value, string hint, float x, float y, float w, float h, int size, Action<string> changed)
        {
            var box = Box(parent, "Name", x, y, w, h);
            var back = Paint(box, "panel", Cream, 1.6f);
            back.raycastTarget = true;
            var ghost = Label(box, hint, 30, 0, w - 110, h, size, Fade(Ink, .55f), TextAnchor.MiddleLeft);
            var words = Label(box, "", 30, 0, w - 110, h, size, Ink, TextAnchor.MiddleLeft);
            words.horizontalOverflow = HorizontalWrapMode.Overflow;
            var f = box.gameObject.AddComponent<InputField>();
            f.targetGraphic = back;
            f.textComponent = words;
            f.placeholder = ghost;
            f.characterLimit = 12;
            f.lineType = InputField.LineType.SingleLine;
            f.customCaretColor = true;
            f.caretColor = Red;
            f.selectionColor = Fade(Yellow, .6f);
            var nav = f.navigation; nav.mode = Navigation.Mode.None; f.navigation = nav;
            f.text = value;
            f.onEndEdit.AddListener(s => changed(s.Trim()));
            return f;
        }
    }
}
