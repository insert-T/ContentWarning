using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Стиль отображения ESP (как в оригинальном ESPController)
    /// </summary>
    public static class ESPStyle
    {
        // ==========================================
        // ===== НАСТРОЙКИ СТИЛЯ =====
        // ==========================================
        public static int FontSize = 12;
        public static FontStyle FontStyle = FontStyle.Bold;
        public static TextAnchor TextAlignment = TextAnchor.MiddleCenter;
        public static float BackgroundAlpha = 0.55f;
        public static float DotSize = 6f;
        public static float LineThickness = 2f;
        public static float LineAlpha = 0.3f;

        // ==========================================
        // ===== КЭШ =====
        // ==========================================
        private static GUIStyle _labelStyle;
        private static Texture2D _bgTex;

        // ==========================================
        // ===== ИНИЦИАЛИЗАЦИЯ =====
        // ==========================================
        public static void Init()
        {
            if (_labelStyle != null) return;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = FontSize,
                fontStyle = FontStyle,
                alignment = TextAlignment
            };

            _bgTex = Texture2D.whiteTexture;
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

        // ==========================================
        // ===== СТИЛИЗОВАННЫЕ МЕТОДЫ РИСОВАНИЯ =====
        // ==========================================

        /// <summary>
        /// Рисует метку в стиле ESPController
        /// </summary>
        public static void DrawLabel(Vector2 screenPos, string text, Color color, bool withBackground = true)
        {
            Init();

            Color prevColor = GUI.color;

            _labelStyle.normal.textColor = color;
            Vector2 size = _labelStyle.CalcSize(new GUIContent(text));
            size.x += 8f;
            size.y += 2f;

            Rect rect = new Rect(screenPos.x - size.x / 2f, screenPos.y - size.y / 2f, size.x, size.y);

            // Фон
            if (withBackground)
            {
                GUI.color = new Color(0f, 0f, 0f, BackgroundAlpha);
                GUI.DrawTexture(rect, _bgTex);
            }

            // Текст
            GUI.color = color;
            GUI.Label(rect, text, _labelStyle);

            GUI.color = prevColor;
        }

        /// <summary>
        /// Рисует точку-маркер
        /// </summary>
        public static void DrawDot(Vector2 screenPos, Color color)
        {
            Init();

            Color prevColor = GUI.color;
            GUI.color = color;

            Rect dot = new Rect(screenPos.x - DotSize / 2f, screenPos.y - DotSize / 2f, DotSize, DotSize);
            GUI.DrawTexture(dot, _bgTex);

            GUI.color = prevColor;
        }

        /// <summary>
        /// Рисует линию от точки к тексту
        /// </summary>
        public static void DrawConnectionLine(Vector2 dotPos, Vector2 textPos, Color color)
        {
            Init();

            Color prevColor = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, LineAlpha);

            float startY = dotPos.y + DotSize / 2f;
            float endY = textPos.y - DotSize / 2f;

            if (endY > startY)
            {
                Rect lineRect = new Rect(dotPos.x - LineThickness / 2f, startY, LineThickness, endY - startY);
                GUI.DrawTexture(lineRect, _bgTex);
            }

            GUI.color = prevColor;
        }

        /// <summary>
        /// Полный стилизованный вывод (текст + точка + линия)
        /// </summary>
        public static void DrawStyled(Vector2 screenPos, string text, Color color)
        {
            // Точка
            DrawDot(screenPos, color);

            // Текст (смещаем вверх)
            Vector2 textPos = new Vector2(screenPos.x, screenPos.y - 10f);
            DrawLabel(textPos, text, color);

            // Линия соединения
            DrawConnectionLine(screenPos, textPos, color);
        }
    }
}