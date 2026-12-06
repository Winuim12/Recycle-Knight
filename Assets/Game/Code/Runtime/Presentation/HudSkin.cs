using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Shared look for the in-game HUD: dark translucent slate panels with notched pixel corners,
    // a leaf-green accent, shadowed warm text and beveled bars. Every fill honours PixelUITheme.Opacity.
    public static class HudSkin
    {
        public static readonly Color Fill = new Color32(18, 32, 38, 228);
        public static readonly Color Border = new Color32(7, 13, 15, 255);
        public static readonly Color Rim = new Color32(132, 204, 166, 110);
        public static readonly Color Accent = new Color32(118, 200, 112, 255);
        public static readonly Color Gold = new Color32(250, 210, 102, 255);
        public static readonly Color Text = new Color32(242, 238, 224, 255);
        public static readonly Color TextDim = new Color32(166, 190, 182, 255);
        public static readonly Color Track = new Color32(9, 15, 17, 255);
        public static readonly Color Health = new Color32(226, 70, 74, 255);
        public static readonly Color Armor = new Color32(84, 160, 224, 255);
        public static readonly Color BadgeFill = new Color32(34, 58, 62, 255);
        // Icon badges use a light parchment disc so the darker icons (monster, bag) stay readable.
        public static readonly Color IconBadgeFill = new Color32(226, 218, 194, 255);
        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, .35f);
        private static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();

        public static void Box(Rect r, Color c) => PixelUITheme.Fill(r, c);

        // Rectangle with its four corner pixels cut away (cut is in screen units).
        public static void Notched(Rect r, float cut, Color c)
        {
            Box(new Rect(r.x + cut, r.y, r.width - cut * 2, r.height), c);
            Box(new Rect(r.x, r.y + cut, cut, r.height - cut * 2), c);
            Box(new Rect(r.xMax - cut, r.y + cut, cut, r.height - cut * 2), c);
        }

        public static void Panel(Rect r, float s, bool accent = true)
        {
            float px = Mathf.Max(1f, Mathf.Round(s)), cut = 3f * px, edge = 2f * px;
            Notched(new Rect(r.x + px, r.y + 3f * px, r.width, r.height), cut, ShadowColor);
            Notched(r, cut, Border);
            var inner = new Rect(r.x + edge, r.y + edge, r.width - edge * 2, r.height - edge * 2);
            Notched(inner, cut - px, Fill);
            Box(new Rect(inner.x + cut, inner.y, inner.width - cut * 2, px), Rim);
            if (accent) Box(new Rect(inner.x + cut, inner.y + px, inner.width - cut * 2, 2f * px), Accent);
        }

        public static void Divider(Rect r, float s) =>
            Box(new Rect(r.x, r.y, r.width, Mathf.Max(1f, Mathf.Round(s))), new Color(Rim.r, Rim.g, Rim.b, .25f));

        public static void Circle(Rect r, Color c)
        {
            c.a *= PixelUITheme.Opacity;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, 0f, r.width * .5f);
        }

        public static void Badge(Rect r, HudArt.Icon icon, float s)
        {
            float px = Mathf.Max(1f, Mathf.Round(s));
            Circle(r, Border);
            Circle(new Rect(r.x + px, r.y + px, r.width - px * 2, r.height - px * 2), IconBadgeFill);
            float pad = r.width * .15f;
            HudArt.Draw(new Rect(r.x + pad, r.y + pad, r.width - pad * 2, r.height - pad * 2), icon);
        }

        private static GUIStyle Style(int size, bool bold, TextAnchor anchor, bool wrap)
        {
            int key = size * 64 + (bold ? 32 : 0) + (wrap ? 16 : 0) + (int)anchor;
            if (!styles.TryGetValue(key, out var style) || style == null)
            {
                style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = anchor,
                    wordWrap = wrap, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), richText = false
                };
                styles[key] = style;
            }
            return style;
        }

        public static float TextHeight(string text, float width, float size, bool bold = false) =>
            Style(Mathf.Max(8, Mathf.RoundToInt(size)), bold, TextAnchor.UpperLeft, true)
                .CalcHeight(new GUIContent(GameLocalization.Resolve(text)), width);

        // Localized label with a one-pixel drop shadow.
        public static void Label(Rect r, string text, float size, Color color, bool bold = false,
            TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false, float s = 1f)
        {
            if (string.IsNullOrEmpty(text)) return;
            LabelRaw(r, GameLocalization.Resolve(text), size, color, bold, anchor, wrap, s);
        }

        // Same as Label for text that is already localized (for example a partially revealed line).
        public static void LabelRaw(Rect r, string shown, float size, Color color, bool bold = false,
            TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false, float s = 1f)
        {
            if (string.IsNullOrEmpty(shown)) return;
            var style = Style(Mathf.Max(8, Mathf.RoundToInt(size)), bold, anchor, wrap);
            float px = Mathf.Max(1f, Mathf.Round(s));
            var old = GUI.color;
            style.normal.textColor = new Color(0f, 0f, 0f, .7f * color.a);
            GUI.Label(new Rect(r.x + px, r.y + px, r.width, r.height), shown, style);
            style.normal.textColor = color;
            GUI.Label(r, shown, style);
            GUI.color = old;
        }

        // Auto-sized floating tag (world prompts such as "BUS STOP" or "E — Talk to Châu").
        public static Rect Tag(Vector2 centre, string text, float size, float s, float screenWidth)
        {
            string shown = GameLocalization.Resolve(text);
            if (string.IsNullOrEmpty(shown)) return default;
            float px = Mathf.Max(1f, Mathf.Round(s));
            float w = Style(Mathf.Max(8, Mathf.RoundToInt(size)), true, TextAnchor.MiddleCenter, false).CalcSize(new GUIContent(shown)).x + 28f * px;
            float h = Mathf.Round(size * 1.15f + 16f * px);
            var r = new Rect(Mathf.Round(Mathf.Clamp(centre.x - w * .5f, 4f, Mathf.Max(4f, screenWidth - w - 4f))), Mathf.Round(centre.y - h * .5f), w, h);
            Panel(r, s);
            LabelRaw(new Rect(r.x, r.y + px, r.width, r.height), shown, size, Text, true, TextAnchor.MiddleCenter, false, s);
            return r;
        }

        public static float TextWidth(string text, float size, bool bold = false) =>
            Style(Mathf.Max(8, Mathf.RoundToInt(size)), bold, TextAnchor.MiddleLeft, false)
                .CalcSize(new GUIContent(GameLocalization.Resolve(text))).x;

        // Dark skinned button; returns true when clicked.
        public static bool Button(Rect r, string text, float size, float s = 1f)
        {
            float px = Mathf.Max(1f, Mathf.Round(s));
            bool hover = r.Contains(Event.current.mousePosition);
            Notched(r, 2f * px, Border);
            var inner = new Rect(r.x + px * 2, r.y + px * 2, r.width - px * 4, r.height - px * 4);
            Notched(inner, px, hover ? (Color)new Color32(46, 78, 76, 255) : (Color)new Color32(30, 52, 56, 255));
            Box(new Rect(inner.x + px * 2, inner.y, inner.width - px * 4, px), Rim);
            Box(new Rect(inner.x + px * 2, inner.yMax - px * 2, inner.width - px * 4, px * 2), hover ? Gold : Accent);
            Label(r, text, size, Text, true, TextAnchor.MiddleCenter, false, s);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        // Beveled bar with tick marks and a centred value.
        public static void Bar(Rect r, float fraction, Color fill, float s, string value = null, int ticks = 10)
        {
            float px = Mathf.Max(1f, Mathf.Round(s));
            Notched(r, px, Border);
            var inner = new Rect(r.x + px, r.y + px, r.width - px * 2, r.height - px * 2);
            Box(inner, Track);
            float width = Mathf.Round(inner.width * Mathf.Clamp01(fraction));
            if (width > 0f)
            {
                var f = new Rect(inner.x, inner.y, width, inner.height);
                Box(f, fill);
                Box(new Rect(f.x, f.y, f.width, Mathf.Max(px, Mathf.Round(inner.height * .3f))), Color.Lerp(fill, Color.white, .35f));
                Box(new Rect(f.x, f.yMax - px, f.width, px), Color.Lerp(fill, Color.black, .35f));
            }
            for (int i = 1; i < ticks; i++)
                Box(new Rect(Mathf.Round(inner.x + inner.width * i / ticks), inner.y, px, inner.height), new Color(0f, 0f, 0f, .22f));
            if (value != null) Label(r, value, Mathf.Max(9f, r.height * .62f), Text, true, TextAnchor.MiddleCenter, false, s);
        }

        // Pointer texture for the minimap player marker (points up; rotate with GUIUtility).
        private static Texture2D arrow;
        public static Texture2D Arrow
        {
            get
            {
                if (arrow != null) return arrow;
                const int size = 32;
                arrow = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var tip = new Vector2(16f, 30f); var left = new Vector2(4f, 3f); var right = new Vector2(28f, 3f); var notch = new Vector2(16f, 10f);
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + .5f, y + .5f);
                    float d = Mathf.Min(Inside(p, tip, right, notch), Inside(p, tip, notch, left));
                    Color c = d < -2.2f ? (Color)new Color32(88, 234, 250, 255) : d < .6f ? (Color)new Color32(250, 252, 245, 255) : new Color(0, 0, 0, 0);
                    arrow.SetPixel(x, y, c);
                }
                arrow.Apply();
                return arrow;
            }
        }
        // Signed distance-like value: negative inside the triangle (clockwise a,b,c in texture space).
        private static float Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float Edge(Vector2 u, Vector2 v) { var e = v - u; var n = new Vector2(-e.y, e.x).normalized; return Vector2.Dot(p - u, n); }
            return Mathf.Max(Edge(a, b), Mathf.Max(Edge(b, c), Edge(c, a)));
        }
    }
}
