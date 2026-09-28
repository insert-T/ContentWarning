using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Fluent-style ESP drawing primitives.
    /// Public API intentionally preserved for compatibility with existing callers.
    /// </summary>
    public static class ESPStyle
    {
        public static int FontSize = 12;
        public static FontStyle FontStyle = FontStyle.Bold;
        public static TextAnchor TextAlignment = TextAnchor.MiddleCenter;

        public static float BackgroundAlpha = 0.72f;
        public static float DotSize = 5f;
        public static float LineThickness = 1.25f;
        public static float LineAlpha = 0.42f;

        // Palette designed to match the Fluent UI theme.
        public static Color Accent = new Color(0.20f, 0.68f, 1.00f, 1f);
        public static Color Panel = new Color(0.035f, 0.045f, 0.060f, 1f);
        public static Color Text = new Color(0.93f, 0.97f, 1.00f, 1f);

        private static GUIStyle _labelStyle;
        private static Texture2D _bgTex;
        private static int _cachedFontSize = -1;
        private static FontStyle _cachedFontStyle;
        private static TextAnchor _cachedAlignment;

        public static void Init()
        {
            EnsureResources();
            RefreshStyleIfNeeded();
        }

        public static GUIStyle GetLabelStyle()
        {
            Init();
            return _labelStyle;
        }

        public static Texture2D GetBackgroundTexture()
        {
            Init();
            return _bgTex;
        }

        // Used by ESPRenderer.SetTextSize().
        public static void SetFontSize(int size)
        {
            FontSize = Mathf.Clamp(size, 8, 32);
            RefreshStyleIfNeeded(true);
        }

        public static void DrawLabel(Vector2 screenPos, string text, Color color, bool withBackground = true)
        {
            if (string.IsNullOrEmpty(text))
                return;

            Init();

            Color previous = GUI.color;
            try
            {
                GUIContent content = new GUIContent(text);
                Vector2 size = _labelStyle.CalcSize(content);
                size.x += 10f;
                size.y = Mathf.Max(size.y + 3f, FontSize + 5f);

                Rect rect = new Rect(
                    screenPos.x - size.x * 0.5f,
                    screenPos.y - size.y * 0.5f,
                    size.x,
                    size.y);

                if (withBackground)
                {
                    GUI.color = new Color(Panel.r, Panel.g, Panel.b, BackgroundAlpha);
                    GUI.DrawTexture(rect, _bgTex, ScaleMode.StretchToFill);
                }

                _labelStyle.normal.textColor = color;
                GUI.color = color;
                GUI.Label(rect, content, _labelStyle);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        public static void DrawDot(Vector2 screenPos, Color color)
        {
            Init();

            Color previous = GUI.color;
            GUI.color = color;

            float size = Mathf.Max(1f, DotSize);
            GUI.DrawTexture(
                new Rect(screenPos.x - size * 0.5f, screenPos.y - size * 0.5f, size, size),
                _bgTex,
                ScaleMode.StretchToFill);

            GUI.color = previous;
        }

        /// <summary>
        /// Draws a real 2D connector between arbitrary screen-space points.
        /// The previous implementation only supported one vertical direction.
        /// </summary>
        public static void DrawConnectionLine(Vector2 dotPos, Vector2 textPos, Color color)
        {
            Init();

            Vector2 delta = textPos - dotPos;
            float length = delta.magnitude;
            if (length < 0.5f)
                return;

            Color previousColor = GUI.color;
            Matrix4x4 previousMatrix = GUI.matrix;

            GUI.color = new Color(color.r, color.g, color.b, color.a * LineAlpha);

            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(angle, dotPos);

            GUI.DrawTexture(
                new Rect(dotPos.x, dotPos.y - LineThickness * 0.5f, length, LineThickness),
                _bgTex,
                ScaleMode.StretchToFill);

            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        public static void DrawStyled(Vector2 screenPos, string text, Color color)
        {
            DrawDot(screenPos, color);

            if (string.IsNullOrEmpty(text))
                return;

            Vector2 textPos = new Vector2(
                screenPos.x,
                screenPos.y - Mathf.Max(10f, FontSize + 2f));

            DrawConnectionLine(screenPos, textPos, color);
            DrawLabel(textPos, text, color);
        }

        private static void EnsureResources()
        {
            if (_bgTex == null)
                _bgTex = Texture2D.whiteTexture;
        }

        private static void RefreshStyleIfNeeded(bool force = false)
        {
            if (!force &&
                _labelStyle != null &&
                _cachedFontSize == FontSize &&
                _cachedFontStyle == FontStyle &&
                _cachedAlignment == TextAlignment)
                return;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = FontSize,
                fontStyle = FontStyle,
                alignment = TextAlignment,
                richText = false,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(2, 2, 1, 1),
                margin = new RectOffset(0, 0, 0, 0)
            };

            _cachedFontSize = FontSize;
            _cachedFontStyle = FontStyle;
            _cachedAlignment = TextAlignment;
        }
    }
}
