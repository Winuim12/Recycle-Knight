using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Shared light, pixel-beveled menu styling. Original game art remains separate.
    public static class PixelUITheme
    {
        public static readonly Color PanelColor = new Color32(198, 198, 198, 255);
        public static readonly Color Ink = new Color32(24, 24, 24, 255);
        private static readonly Color Edge = new Color32(32, 32, 32, 255);
        private static readonly Color Shadow = new Color32(85, 85, 85, 255);
        private static readonly Color SlotColor = new Color32(139, 139, 139, 255);
        private static GUIStyle buttonStyle;
        private static GUIStyle selectedButtonStyle;
        private static GUIStyle scrollTrack, scrollThumb;
        public static GUIStyle ScrollTrack
        {
            get
            {
                if (scrollTrack == null)
                {
                    scrollTrack = new GUIStyle(GUI.skin.verticalScrollbar) { fixedWidth = 18, border = new RectOffset(4,4,4,4) };
                    scrollTrack.normal.background = ButtonBackground(true, false);
                }
                return scrollTrack;
            }
        }
        public static GUIStyle ScrollThumb
        {
            get
            {
                if (scrollThumb == null)
                {
                    scrollThumb = new GUIStyle(GUI.skin.verticalScrollbarThumb) { border = new RectOffset(4,4,4,4) };
                    scrollThumb.normal.background = ButtonBackground(false, false);
                    scrollThumb.hover.background = scrollThumb.active.background = ButtonBackground(false, true);
                }
                return scrollThumb;
            }
        }
        // Extra panel opacity (HudOcclusion); 1 leaves every existing caller unchanged.
        public static float Opacity = 1f;
        public static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color; color.a *= Opacity; GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = old;
        }
        private static Rect Inset(Rect r, float amount) => new Rect(r.x + amount, r.y + amount, Mathf.Max(0, r.width - amount * 2), Mathf.Max(0, r.height - amount * 2));
        private static void Bevel(Rect r, bool inset, Color face, float thickness)
        {
            Fill(r, face);
            Color top = inset ? Shadow : Color.white, bottom = inset ? Color.white : Shadow;
            Fill(new Rect(r.x, r.y, r.width, thickness), top);
            Fill(new Rect(r.x, r.y, thickness, r.height), top);
            Fill(new Rect(r.x, r.yMax - thickness, r.width, thickness), bottom);
            Fill(new Rect(r.xMax - thickness, r.y, thickness, r.height), bottom);
        }
        public static void Panel(Rect r)
        {
            Fill(r, Edge); Bevel(Inset(r, 2), false, PanelColor, 4);
        }
        public static void Slot(Rect r) => Bevel(r, true, SlotColor, 3);
        public static void Progress(Rect r, float fraction)
        {
            Slot(r); var inner = Inset(r, 4); float width = Mathf.Clamp01(fraction) * inner.width;
            if (width <= 0) return;
            var fill = new Rect(inner.x, inner.y, width, inner.height);
            Fill(fill, new Color32(146, 190, 98, 255));
            Fill(new Rect(fill.x, fill.y, fill.width, Mathf.Min(2, fill.height)), new Color32(199, 229, 150, 255));
            Fill(new Rect(fill.x, fill.yMax - Mathf.Min(2, fill.height), fill.width, Mathf.Min(2, fill.height)), new Color32(73, 112, 47, 255));
        }
        private static readonly System.Collections.Generic.Dictionary<int, GUIStyle> fitStyles = new System.Collections.Generic.Dictionary<int, GUIStyle>();
        // Single-line label that shrinks its font until the localized text fits the width.
        // Vietnamese strings are often longer and carry stacked diacritics, so nothing wraps or gets clipped.
        public static void FitLabel(Rect rect, string text, int maxSize, bool bold = true, TextAnchor anchor = TextAnchor.MiddleLeft, int minSize = 9)
        {
            if (string.IsNullOrEmpty(text)) return;
            string shown = GameLocalization.Resolve(text);
            int key = (bold ? 1 : 0) * 32 + (int)anchor;
            if (!fitStyles.TryGetValue(key, out var style) || style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = anchor,
                    wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(1, 1, 0, 0) };
                style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = Ink;
                fitStyles[key] = style;
            }
            var content = new GUIContent(shown);
            int size = Mathf.Max(minSize, maxSize);
            style.fontSize = size;
            while (size > minSize && style.CalcSize(content).x > rect.width) style.fontSize = --size;
            GUI.Label(rect, content, style);
        }
        public static GUIStyle Label(int size, bool bold = false, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, wordWrap = true, alignment = anchor };
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = Ink;
            return style;
        }
        private static Texture2D ButtonBackground(bool pressed, bool highlighted, bool selected = false)
        {
            const int size = 12;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            Color face = selected ? new Color32(139, 139, 139, 255) : highlighted ? new Color32(220, 220, 220, 255) : PanelColor;
            Color bright = pressed ? Shadow : Color.white, dark = pressed ? Color.white : Shadow;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                Color c = face;
                if (x < 3 || y >= size - 3) c = bright;
                if (x >= size - 3 || y < 3) c = dark;
                if (x == 0 || y == 0 || x == size - 1 || y == size - 1) c = highlighted ? new Color32(73, 73, 73, 255) : Edge;
                texture.SetPixel(x, y, c);
            }
            texture.Apply(); return texture;
        }
        public static bool Button(Rect rect, string label, int size = 16, bool selected = false)
        {
            if (buttonStyle == null)
            {
                buttonStyle = new GUIStyle(GUI.skin.button) { border = new RectOffset(4, 4, 4, 4), padding = new RectOffset(8, 8, 4, 4), alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold };
                buttonStyle.normal.background = ButtonBackground(false, false);
                buttonStyle.hover.background = buttonStyle.focused.background = ButtonBackground(false, true);
                buttonStyle.active.background = ButtonBackground(true, true);
                buttonStyle.normal.textColor = buttonStyle.hover.textColor = buttonStyle.active.textColor = buttonStyle.focused.textColor = Ink;
            }
            if(selected&&selectedButtonStyle==null)
            {
                selectedButtonStyle=new GUIStyle(buttonStyle){contentOffset=new Vector2(2,2)};
                selectedButtonStyle.normal.background=selectedButtonStyle.hover.background=
                    selectedButtonStyle.focused.background=selectedButtonStyle.active.background=ButtonBackground(true,false,true);
            }
            var style=selected?selectedButtonStyle:buttonStyle;
            // Keep labels on one line: shrink the font (down to 70%) before allowing a wrap.
            // Vietnamese labels such as "Tắt tiếng" are longer than their English source.
            var content = new GUIContent(GameLocalization.Resolve(label));
            float room = rect.width - style.padding.horizontal;
            int fit = size, minimum = Mathf.Max(10, Mathf.RoundToInt(size * .7f));
            style.wordWrap = false;
            style.fontSize = fit;
            while (fit > minimum && style.CalcSize(content).x > room) style.fontSize = --fit;
            style.wordWrap = style.CalcSize(content).x > room;
            return GUI.Button(rect, content, style);
        }
    }
}
