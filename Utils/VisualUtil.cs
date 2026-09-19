using ContentWarning;
using Insightware;
using Photon.Pun;
using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Цвет в привычной шкале 0-255 (как в большинстве референсов ESP-цветов),
    /// автоматически приводится к диапазону 0-1, который ожидает UnityEngine.Color.
    /// В прежней версии значения вроде (180, 0, 255, 1) передавались в Color напрямую
    /// и обрезались до почти белого — сейчас это исправлено.
    /// </summary>
    // Добавьте этот класс где-нибудь в проекте
    public class RGBAColor
    {
        public float r, g, b, a;

        public RGBAColor(float r, float g, float b, float a = 1f)
        {
            this.r = r / 255f;
            this.g = g / 255f;
            this.b = b / 255f;
            this.a = a;
        }

        public RGBAColor(Color color)
        {
            this.r = color.r;
            this.g = color.g;
            this.b = color.b;
            this.a = color.a;
        }

        public Color GetColor()
        {
            return new Color(r, g, b, a);
        }

        public void SetColor(Color color)
        {
            r = color.r;
            g = color.g;
            b = color.b;
            a = color.a;
        }
    }

    public static class VisualUtil
    {
        private static readonly GUIContent SharedContent = new GUIContent();
        private static Texture2D lineTexture;

        static VisualUtil()
        {
            lineTexture = new Texture2D(1, 1);
            lineTexture.SetPixel(0, 0, Color.white);
            lineTexture.Apply();
        }

        public static void DrawLine(Vector2 start, Vector2 end, Color color, float width = 1f)
        {
            Matrix4x4 matrix = GUI.matrix;
            Color old = GUI.color;

            GUI.color = color;

            float angle = Vector3.Angle(end - start, Vector2.right);

            if (start.y > end.y)
                angle = -angle;

            GUIUtility.RotateAroundPivot(angle, start);

            GUI.DrawTexture(
                new Rect(start.x, start.y, (end - start).magnitude, width),
                lineTexture);

            GUI.matrix = matrix;
            GUI.color = old;
        }

        public static void DrawBox(Rect rect, Color color, float thickness = 1f)
        {
            DrawLine(
                new Vector2(rect.x, rect.y),
                new Vector2(rect.x + rect.width, rect.y),
                color,
                thickness);

            DrawLine(
                new Vector2(rect.x, rect.y),
                new Vector2(rect.x, rect.y + rect.height),
                color,
                thickness);

            DrawLine(
                new Vector2(rect.x + rect.width, rect.y),
                new Vector2(rect.x + rect.width, rect.y + rect.height),
                color,
                thickness);

            DrawLine(
                new Vector2(rect.x, rect.y + rect.height),
                new Vector2(rect.x + rect.width, rect.y + rect.height),
                color,
                thickness);
        }

        public static void DrawFilledRect(Rect rect, Color color)
        {
            Color old = GUI.color;

            GUI.color = color;

            GUI.DrawTexture(rect, lineTexture);

            GUI.color = old;
        }

        public static void DrawHealthBar(
    Vector2 top,
    float height,
    float percent)
        {
            float width = 4f;

            Rect bg = new Rect(
                top.x - 8,
                top.y,
                width,
                height);

            DrawFilledRect(bg, Color.black);

            Rect hp = new Rect(
                top.x - 8,
                top.y + (1f - percent) * height,
                width,
                height * percent);

            Color c =
                Color.Lerp(Color.red, Color.green, percent);

            DrawFilledRect(hp, c);
        }

        public static void DrawCornerBox(Rect rect, Color color)
        {
            float w = rect.width;
            float h = rect.height;

            float lx = w / 4f;
            float ly = h / 4f;

            // left top
            DrawLine(
                new Vector2(rect.x, rect.y),
                new Vector2(rect.x + lx, rect.y),
                color);

            DrawLine(
                new Vector2(rect.x, rect.y),
                new Vector2(rect.x, rect.y + ly),
                color);

            // right top
            DrawLine(
                new Vector2(rect.x + w - lx, rect.y),
                new Vector2(rect.x + w, rect.y),
                color);

            DrawLine(
                new Vector2(rect.x + w, rect.y),
                new Vector2(rect.x + w, rect.y + ly),
                color);

            // left bottom
            DrawLine(
                new Vector2(rect.x, rect.y + h - ly),
                new Vector2(rect.x, rect.y + h),
                color);

            DrawLine(
                new Vector2(rect.x, rect.y + h),
                new Vector2(rect.x + lx, rect.y + h),
                color);

            // right bottom
            DrawLine(
                new Vector2(rect.x + w - lx, rect.y + h),
                new Vector2(rect.x + w, rect.y + h),
                color);

            DrawLine(
                new Vector2(rect.x + w, rect.y + h - ly),
                new Vector2(rect.x + w, rect.y + h),
                color);
        }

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















