using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Цвет в привычной шкале 0-255 (как в большинстве референсов ESP-цветов),
    /// автоматически приводится к диапазону 0-1, который ожидает UnityEngine.Color.
    /// В прежней версии значения вроде (180, 0, 255, 1) передавались в Color напрямую
    /// и обрезались до почти белого — сейчас это исправлено.
    /// </summary>
    public class RGBAColor
    {
        public float r, g, b, a;

        public RGBAColor(Color color)
        {
            r = color.r; g = color.g; b = color.b; a = color.a;
        }

        /// <param name="r255">Красный, 0-255</param>
        /// <param name="g255">Зелёный, 0-255</param>
        /// <param name="b255">Синий, 0-255</param>
        /// <param name="a">Альфа, 0-1</param>
        public RGBAColor(float r255, float g255, float b255, float a)
        {
            this.r = Mathf.Clamp01(r255 / 255f);
            this.g = Mathf.Clamp01(g255 / 255f);
            this.b = Mathf.Clamp01(b255 / 255f);
            this.a = a;
        }

        public Color GetColor() => new Color(r, g, b, a);
    }

    public static class VisualUtil
    {
        private static readonly GUIContent SharedContent = new GUIContent();

        public static void DrawString(Vector2 position, string label, RGBAColor color, bool centered = true, bool alignMiddle = false)
        {
            Color oldColor = GUI.color;
            GUI.color = color.GetColor();
            DrawStringInternal(position, label, centered);
            GUI.color = oldColor;
        }

        public static void DrawString(Vector2 position, string label, bool centered = true, bool alignMiddle = false)
        {
            DrawStringInternal(position, label, centered);
        }

        private static void DrawStringInternal(Vector2 position, string label, bool centered)
        {
            SharedContent.text = label;
            Vector2 size = GUI.skin.label.CalcSize(SharedContent);
            Vector2 upperLeft = centered ? position - size / 2f : position;
            GUI.Label(new Rect(upperLeft, size), SharedContent);
        }
    }
}
