using UnityEngine;
using System.Text;

namespace ContentWarning
{
    /// <summary>
    /// "Void Violet" — единственная тема мода, максимально детализированная под IMGUI.
    /// Идея: unity-шный GUIStyle не умеет ни тени, ни скругления, ни свечение сами по себе —
    /// поэтому всё это запечено вручную в процедурные текстуры (градиент + скругление +
    /// светящаяся окантовка + зерно), а не через "background = сплошной цвет" как раньше.
    ///
    /// Публичные методы (DrawToggleButton, SectionLabel, Window()) имеют те же сигнатуры,
    /// что и раньше — старый код мода не потребует правок. Новые методы (HeaderLabel,
    /// BodyLabel, Divider, DrawButton) — опциональные апгрейды для мест, где хочется больше
    /// "не-юнити" вида. Кнопки (DrawButton и DrawToggleButton) — прямоугольные, плоские,
    /// без скруглений и свечения; состояние читается только по цвету рамки/заливки/текста
    /// (один и тот же tint через GUI.color), без текста ON/OFF.
    /// </summary>
    public static class UITheme
    {
        // --- Палитра "Void Violet" ---
        public static readonly Color BgTop = new Color(0.075f, 0.058f, 0.105f, 0.90f);
        public static readonly Color BgBottom = new Color(0.035f, 0.028f, 0.052f, 0.90f);

        public static readonly Color Accent = new Color(0.58f, 0.42f, 0.82f);      // сиреневый акцент
        public static readonly Color AccentGlow = new Color(0.70f, 0.55f, 0.92f);  // светлее, для свечения кромки
        public static readonly Color AccentDim = new Color(0.30f, 0.24f, 0.42f);   // приглушённый, для рамок разделов

        public static readonly Color TextHeader = new Color(0.94f, 0.91f, 0.98f);
        public static readonly Color TextMuted = new Color(0.62f, 0.57f, 0.70f);

        public static readonly Color ToggleOn = new Color(0.42f, 0.70f, 0.58f);    // приглушённый тёмный тил
        public static readonly Color ToggleOff = new Color(0.72f, 0.35f, 0.44f);   // приглушённая роза

        // --- Кэш ---
        private static GUIStyle panelStyle;
        private static GUIStyle headerStyle;
        private static GUIStyle labelStyle;
        private static GUIStyle sectionStyle;
        private static Texture2D panelBg;
        private static Texture2D dividerTex;
        private static Texture2D flatButtonTex;
        private static GUIStyle buttonLabelStyle;
        private static bool initialized;

        // ============================================================
        //  Процедурная генерация текстур
        // ============================================================

        /// <summary>
        /// Скруглённый прямоугольник с окантовкой и мягким свечением по краю рамки.
        /// В отличие от плоской заливки, край не режется резко — альфа плавно спадает,
        /// имитируя bloom вокруг тонкой линии.
        /// </summary>
        private static Texture2D RoundedGlowRect(int size, int radius, Color fillTop, Color fillBottom,
            Color border, int borderWidth, Color glow, int glowSpread, float grain = 0f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float t = (float)y / (size - 1); // 0 = верх, 1 = низ (для вертикального градиента)
                Color fill = Color.Lerp(fillTop, fillBottom, t);

                for (int x = 0; x < size; x++)
                {
                    int cx = Mathf.Min(x, size - 1 - x);
                    int cy = Mathf.Min(y, size - 1 - y);
                    float d; // расстояние (в пикселях) до края скруглённого контура, >=0 внутри

                    if (cx < radius && cy < radius)
                    {
                        float dx = radius - cx;
                        float dy = radius - cy;
                        d = radius - Mathf.Sqrt(dx * dx + dy * dy);
                    }
                    else
                    {
                        d = Mathf.Min(cx, cy);
                    }

                    if (d < -glowSpread)
                    {
                        pixels[y * size + x] = new Color(0, 0, 0, 0);
                        continue;
                    }

                    Color c;
                    float alpha;

                    if (d >= 0)
                    {
                        // внутри фигуры
                        alpha = Mathf.Clamp01(d + 0.75f); // сглаживание внутреннего края
                        c = (d < borderWidth) ? border : fill;

                        // лёгкое зерно только по заливке, не по рамке — иначе рамка "шумит"
                        if (grain > 0f && d >= borderWidth)
                        {
                            float n = (Mathf.PerlinNoise(x * 0.9f, y * 0.9f) - 0.5f) * grain;
                            c.r = Mathf.Clamp01(c.r + n);
                            c.g = Mathf.Clamp01(c.g + n);
                            c.b = Mathf.Clamp01(c.b + n);
                        }
                    }
                    else
                    {
                        // снаружи фигуры — зона свечения, спадающая к нулю
                        float glowT = 1f - Mathf.Clamp01(-d / glowSpread);
                        alpha = glowT * glowT * 0.55f;
                        c = glow;
                    }

                    c.a *= alpha;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>Горизонтальная линия-разделитель с затуханием к обоим концам.</summary>
        private static Texture2D FadingLine(int width, Color color)
        {
            var tex = new Texture2D(width, 1, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[width];
            for (int x = 0; x < width; x++)
            {
                float t = (float)x / (width - 1);
                float fade = 1f - Mathf.Abs(t - 0.5f) * 2f; // треугольная огибающая
                Color c = color;
                c.a *= Mathf.Clamp01(fade);
                pixels[x] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // ============================================================
        //  Инициализация
        // ============================================================

        public static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            // Панель окна: 64x64, угол скругления 14px, тонкая окантовка 2px с bloom-свечением 6px,
            // едва заметное зерно (0.015) — убирает ощущение "плоской заливки движка".
            panelBg = RoundedGlowRect(
                size: 64, radius: 14,
                fillTop: BgTop, fillBottom: BgBottom,
                border: AccentDim, borderWidth: 2,
                glow: AccentGlow, glowSpread: 6,
                grain: 0.015f);

            dividerTex = FadingLine(128, AccentDim);

            // Кнопки: один плоский прямоугольник без скруглений и свечения. Заливка — средне-серая,
            // рамка — белая; итоговый цвет (акцент / зелёный / красный) задаётся не отдельной
            // текстурой на каждое состояние, а тонированием через GUI.color при отрисовке —
            // так рамка+заливка+текст всегда красятся одним и тем же цветом синхронно.
            flatButtonTex = RoundedGlowRect(32, 0,
                new Color(0.55f, 0.55f, 0.55f, 1f), new Color(0.55f, 0.55f, 0.55f, 1f),
                Color.white, 1, Color.clear, 0, 0f);

            headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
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
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Accent }
            };

            // Текст кнопки всегда фиксированного светлого цвета — не тонируется вместе с
            // рамкой/заливкой, иначе на красном/зелёном фоне буквы теряют контраст и "тонут".
            // Только рамка и заливка меняют цвет по состоянию, текст остаётся читаемым всегда.
            buttonLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(6, 6, 0, 0),
                normal = { textColor = TextHeader }
            };

            panelStyle = new GUIStyle(GUI.skin.window)
            {
                border = new RectOffset(20, 20, 20, 20), // 9-slice: углы (14 радиус + запас) не тянутся
                padding = new RectOffset(14, 14, 22, 12),
                normal = { background = panelBg, textColor = TextHeader },
                onNormal = { background = panelBg, textColor = TextHeader },
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };
        }

        public static GUIStyle Header { get { EnsureInitialized(); return headerStyle; } }
        public static GUIStyle Label { get { EnsureInitialized(); return labelStyle; } }
        public static GUIStyle Section { get { EnsureInitialized(); return sectionStyle; } }

        /// <summary>Единый стиль окна: запечённый градиент + скруглённые углы + светящаяся кромка.</summary>
        public static GUIStyle Window()
        {
            EnsureInitialized();
            return panelStyle;
        }

        // ============================================================
        //  Апгрейд-хелперы поверх обычных GUILayout — дают заметно
        //  более "дизайнерский" вид без переписывания всего окна.
        // ============================================================

        /// <summary>Заголовок с псевдо-тенью (двойная отрисовка со сдвигом) и тонкой светящейся
        /// линией под текстом. Замена GUILayout.Label(text, UITheme.Header).</summary>
        public static void HeaderLabel(string text)
        {
            EnsureInitialized();
            var rect = GUILayoutUtility.GetRect(new GUIContent(text), headerStyle);

            var shadowRect = rect;
            shadowRect.x += 1; shadowRect.y += 1;
            var shadowStyle = new GUIStyle(headerStyle) { normal = { textColor = new Color(0, 0, 0, 0.45f) } };
            GUI.Label(shadowRect, text, shadowStyle);
            GUI.Label(rect, text, headerStyle);

            var lineRect = GUILayoutUtility.GetRect(rect.width, 6f);
            lineRect.width = Mathf.Min(rect.width, 140f);
            GUI.DrawTexture(lineRect, dividerTex, ScaleMode.StretchToFill, true);
        }

        /// <summary>Обычный текст, слегка разряженный по буквам (трекинг) — читается менее "дефолтно".</summary>
        public static void BodyLabel(string text)
        {
            EnsureInitialized();
            GUILayout.Label(Tracked(text, 1), labelStyle);
        }

        /// <summary>Заголовок раздела с маленьким акцентным маркером слева вместо голого текста.</summary>
        /// <summary>
        /// Заголовок раздела с маленьким акцентным маркером слева вместо голого текста.
        /// Все элементы выравниваются по центру внутри одного Rect.
        /// </summary>
        /// <summary>
        /// Заголовок раздела с маленьким акцентным маркером слева вместо голого текста.
        /// Все элементы выравниваются по центру внутри одного Rect.
        /// </summary>
        /// <summary>
        /// Заголовок раздела с маленьким акцентным маркером слева вместо голого текста.
        /// Все элементы выравниваются по центру внутри одного Rect.
        /// </summary>
        /// <summary>
        /// Заголовок раздела с маленьким акцентным маркером слева.
        /// </summary>
        public static void SectionLabel(string text)
        {
            EnsureInitialized();

            if (string.IsNullOrEmpty(text))
            {
                GUILayout.Space(4f);
                return;
            }

            // Используем обычный GUIStyle с увеличенным шрифтом
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 13;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = Accent;
            titleStyle.padding = new RectOffset(4, 4, 2, 2);

            // Просто рисуем текст с маркером
            GUILayout.BeginHorizontal();

            // Маленький квадратик-маркер
            GUI.color = Accent;
            GUILayout.Box("", GUILayout.Width(6), GUILayout.Height(14));
            GUI.color = Color.white;

            GUILayout.Space(4);

            // Сам текст
            GUILayout.Label(text, titleStyle);

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Тонкая линия под заголовком
            GUI.color = AccentDim;
            GUILayout.Box("", GUILayout.Height(1), GUILayout.ExpandWidth(true));
            GUI.color = Color.white;

            GUILayout.Space(2);
        }

        /// <summary>Тонкая затухающая по краям горизонтальная линия — вместо GUILayout.Space между блоками.</summary>
        public static void Divider(float height = 10f)
        {
            EnsureInitialized();
            var rect = GUILayoutUtility.GetRect(1f, height, GUILayout.ExpandWidth(true));
            var lineRect = new Rect(rect.x, rect.y + height * 0.5f - 0.5f, rect.width, 1f);
            GUI.DrawTexture(lineRect, dividerTex, ScaleMode.StretchToFill, true);
        }

        /// <summary>
        /// Общая логика нажимаемой кнопки: honest hover/press через GUIUtility.hotControl
        /// (стандартный IMGUI-паттерн), а не просто "MouseDown внутри Rect" — благодаря этому
        /// кнопка не "кликается" повторно, если увести мышь в сторону перед отпусканием.
        /// Рамка, заливка и текст красятся одним и тем же tint через GUI.color — состояние
        /// (акцент / вкл / выкл) читается только по цвету, без лишних эффектов.
        /// </summary>
        private static bool DrawButtonCore(Rect rect, string label, Color tint)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            bool hover = rect.Contains(e.mousePosition);
            bool clicked = false;

            switch (e.type)
            {
                case EventType.MouseDown:
                    if (hover && e.button == 0) { GUIUtility.hotControl = id; e.Use(); }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id)
                    {
                        GUIUtility.hotControl = 0;
                        e.Use();
                        if (hover) clicked = true;
                    }
                    break;
            }

            bool pressed = GUIUtility.hotControl == id && hover;
            float brightness = pressed ? 0.7f : (hover ? 1.2f : 1f);
            Color drawTint = new Color(tint.r * brightness, tint.g * brightness, tint.b * brightness, tint.a);

            if (e.type == EventType.Repaint)
            {
                Color prev = GUI.color;
                GUI.color = drawTint;
                GUI.DrawTexture(rect, flatButtonTex, ScaleMode.StretchToFill, true);
                GUI.color = prev; // текст красим отдельно — фиксированным цветом, без тонирования
                var textRect = new Rect(rect.x + 4f, rect.y, rect.width - 8f, rect.height);
                GUI.Label(textRect, label, buttonLabelStyle);
            }

            return clicked;
        }

        /// <summary>
        /// Обычная прямоугольная кнопка-действие на акцентном цвете. Замена GUILayout.Button(label)
        /// там, где раньше была стандартная серая юнити-кнопка.
        /// </summary>
        public static bool DrawButton(string label, float height = 20f)
        {
            EnsureInitialized();
            GUILayout.Space(3f);
            Rect rect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                GUILayout.Height(height), GUILayout.ExpandWidth(true));
            return DrawButtonCore(rect, label, Accent);
        }

        /// <summary>
        /// Тумблер: та же прямоугольная кнопка, что и DrawButton — меняется только цвет
        /// (ToggleOn/ToggleOff), текст остаётся просто подписью без "ON/OFF". Сигнатура не
        /// изменилась — можно оставить вызов там же, где был раньше.
        /// </summary>
        public static bool DrawToggleButton(string label, bool value, float height = 20f)
        {
            EnsureInitialized();
            GUILayout.Space(3f);
            Rect rect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                GUILayout.Height(height), GUILayout.ExpandWidth(true));

            bool clicked = DrawButtonCore(rect, label, value ? ToggleOn : ToggleOff);
            return clicked ? !value : value;
        }

        // ============================================================
        //  Утилита трекинга букв — единственный доступный в IMGUI способ
        //  подвинуть letter-spacing без кастомного шрифта/шейдера.
        // ============================================================
        private static string Tracked(string text, int spaces)
        {
            if (spaces <= 0 || string.IsNullOrEmpty(text)) return text;
            var sb = new StringBuilder(text.Length * (spaces + 1));
            for (int i = 0; i < text.Length; i++)
            {
                sb.Append(text[i]);
                if (i < text.Length - 1) sb.Append(' ', spaces);
            }
            return sb.ToString();
        }
    }
}