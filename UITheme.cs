using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Единая тема оформления мода: приглушённые тона вместо ярких, один акцентный
    /// цвет, и красный/зелёный оставлены только для переключателей вкл/выкл — больше
    /// нигде в интерфейсе. Стили кэшируются один раз вместо `new GUIStyle(...)` в
    /// каждом окне.
    /// </summary>
    public static class UITheme
    {
        // --- Палитра ---
        public static readonly Color Background = new Color(0.11f, 0.11f, 0.13f, 0.97f);
        public static readonly Color Accent = new Color(0.42f, 0.58f, 0.68f);      // приглушённый сине-серый
        public static readonly Color TextHeader = new Color(0.92f, 0.92f, 0.94f);
        public static readonly Color TextMuted = new Color(0.68f, 0.68f, 0.72f);

        public static readonly Color ToggleOn = new Color(0.36f, 0.62f, 0.40f);    // приглушённый зелёный
        public static readonly Color ToggleOff = new Color(0.62f, 0.32f, 0.32f);   // приглушённый красный

        // --- Кэш стилей и текстур ---
        private static GUIStyle headerStyle;
        private static GUIStyle labelStyle;
        private static GUIStyle sectionStyle;
        private static Texture2D windowBg;

        private static Texture2D SolidTexture(Color color)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }

        /// <summary>Вызывать один раз перед первой отрисовкой (например, в начале OnGUI).</summary>
        public static void EnsureInitialized()
        {
            if (headerStyle != null) return;

            windowBg = SolidTexture(Background);

            headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = TextHeader }
            };

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = TextMuted }
            };

            sectionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Accent }
            };
        }

        public static GUIStyle Header { get { EnsureInitialized(); return headerStyle; } }
        public static GUIStyle Label { get { EnsureInitialized(); return labelStyle; } }
        public static GUIStyle Section { get { EnsureInitialized(); return sectionStyle; } }

        /// <summary>Единый стиль окна: тёмный ровный фон вместо стандартного серого скина Unity.</summary>
        public static GUIStyle Window()
        {
            EnsureInitialized();
            var style = new GUIStyle(GUI.skin.window);
            style.normal.background = windowBg;
            style.onNormal.background = windowBg;
            return style;
        }

        /// <summary>
        /// Кнопка-переключатель: зелёная когда включено, красная когда выключено.
        /// Единственное место в интерфейсе, где допустим красный/зелёный.
        /// </summary>
        public static bool DrawToggleButton(string label, bool value, float height = 26f)
        {
            Color prev = GUI.color;
            GUI.color = value ? ToggleOn : ToggleOff;
            bool clicked = GUILayout.Button($"{label}: {(value ? "ON" : "OFF")}", GUILayout.Height(height));
            GUI.color = prev;
            return clicked ? !value : value;
        }

        public static void SectionLabel(string text) => GUILayout.Label(text, Section);
    }
}
