using System.Collections.Generic;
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
    /// "не-юнити" вида.
    ///
    /// АНИМАЦИИ: IMGUI не умеет твины сам по себе, поэтому весь анимационный слой сделан
    /// вручную поверх — per-control состояния (hover/press/click-pulse/цвет) кэшируются в
    /// статических словарях по control id и сглаживаются по Time.deltaTime на каждый Repaint.
    /// В рантайме (не в редакторе) OnGUI и так вызывается каждый кадр, так что доп. Repaint()
    /// не нужен — анимации просто "тикают" сами. Всё это включено по умолчанию и не требует
    /// правок в старом коде. Единственное опциональное дополнение — вызов
    /// UITheme.NotifyWindowOpened() в момент открытия окна мода: он запускает каскадную
    /// анимацию появления — каждая следующая строка (заголовок/лейбл/кнопка/разделитель)
    /// плавно проявляется (fade + лёгкий slide вверх) с небольшой задержкой относительно
    /// предыдущей, так что всё меню красиво "выстраивается" сверху вниз, а не хлопает разом.
    /// Без этого вызова всё рисуется как обычно, без входной анимации.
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
        private static Texture2D hoverGlowTex;   // мягкий блюрный ореол вокруг кнопки при наведении
        private static GUIStyle buttonLabelStyle;
        private static bool initialized;

        // ============================================================
        //  Анимационное состояние (per-control, живёт между кадрами)
        // ============================================================

        private class ButtonAnim
        {
            public float hoverT;     // 0..1, сглаженное наведение
            public float pressT;     // 0..1, сглаженное нажатие
            public float clickPulse; // 1 сразу после клика, гаснет к 0 — даёт "пружинку" и вспышку
            public Color tint;       // текущий (анимированный) цвет — кросс-фейдит между состояниями тумблера
            public bool tintInit;
        }

        private static readonly Dictionary<int, ButtonAnim> buttonAnims = new Dictionary<int, ButtonAnim>();

        private static ButtonAnim GetAnim(int id)
        {
            if (!buttonAnims.TryGetValue(id, out var a))
            {
                a = new ButtonAnim();
                buttonAnims[id] = a;
            }
            return a;
        }

        // Появление панели: NotifyWindowOpened() запускает таймер, PanelOpenProgress() отдаёт
        // сглаженный 0..1 прогресс. Пока метод ни разу не вызван — прогресс всегда 1 (без анимации,
        // полностью обратная совместимость со старым кодом).
        private static float panelOpenStartTime = -1f;
        private const float PanelFadeDuration = 0.22f;

        /// <summary>Вызвать один раз в момент открытия окна мода — включает мягкое появление
        /// (fade + лёгкий сдвиг) всего содержимого, нарисованного через методы этого класса.</summary>
        public static void NotifyWindowOpened()
        {
            panelOpenStartTime = Time.realtimeSinceStartup;
        }

        /// <summary>Сбросить анимацию появления (например, при закрытии окна), чтобы при
        /// следующем открытии fade-in снова проигрался с нуля.</summary>
        public static void NotifyWindowClosed()
        {
            panelOpenStartTime = -1f;
        }

        public static float PanelOpenProgress()
        {
            if (panelOpenStartTime < 0f) return 1f;
            float t = Mathf.Clamp01((Time.realtimeSinceStartup - panelOpenStartTime) / PanelFadeDuration);
            return t * t * (3f - 2f * t); // smoothstep
        }

        /// <summary>Дельта времени, ограниченная сверху — защищает анимации от рывка после лагов/паузы.</summary>
        private static float SafeDelta => Mathf.Min(Time.deltaTime, 0.05f);

        /// <summary>Мягкая "дышащая" пульсация 0..1 для акцентных элементов (маркеры, окантовки).</summary>
        private static float Breathe(float speed = 2.1f, float min = 0.78f, float max = 1f)
        {
            float s = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * speed);
            return Mathf.Lerp(min, max, s);
        }

        // Каскадная анимация появления: каждый следующий элемент (строка) стартует чуть позже
        // предыдущего, поэтому меню не "хлопает" всем содержимым разом, а красиво
        // "выстраивается" сверху вниz. Индекс элемента считается по порядку вызовов внутри
        // одного и того же прохода IMGUI (Layout/Repaint/и т.д.) — этот порядок в IMGUI всегда
        // одинаковый кадр к кадру, так что счётчик стабилен.
        private static int entranceIndex;
        private static int entranceFrame = -1;
        private static EventType entrancePassType = EventType.Ignore;
        private const float EntranceStagger = 0.045f;  // задержка между соседними элементами
        private const float EntranceMaxDelay = 0.35f;  // не даём нижним элементам ждать вечно

        private static float PanelElapsed()
        {
            if (panelOpenStartTime < 0f) return 999f; // не отслеживается -> считаем что всё уже открыто
            return Time.realtimeSinceStartup - panelOpenStartTime;
        }

        /// <summary>Начинает блок появления: плавный slide (через GUILayout.Space) + fade с
        /// каскадной задержкой по порядку элементов, и возвращает множитель альфы, который
        /// надо применить к GUI.color на время отрисовки элемента.</summary>
        private static float BeginEntrance()
        {
            Event e = Event.current;
            if (e.type != entrancePassType || Time.frameCount != entranceFrame)
            {
                entrancePassType = e.type;
                entranceFrame = Time.frameCount;
                entranceIndex = 0;
            }
            int myIndex = entranceIndex++;

            float delay = Mathf.Min(myIndex * EntranceStagger, EntranceMaxDelay);
            float t = Mathf.Clamp01((PanelElapsed() - delay) / PanelFadeDuration);
            float fade = t * t * (3f - 2f * t); // smoothstep

            if (fade < 0.999f)
            {
                GUILayout.Space((1f - fade) * 10f);
            }
            return fade;
        }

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

            // Мягкий чисто-glow ореол (центр прозрачный, только спадающее свечение по краям) —
            // подкладывается под кнопку при наведении и тонируется её цветом состояния.
            hoverGlowTex = RoundedGlowRect(40, 6,
                Color.clear, Color.clear,
                Color.clear, 0,
                Color.white, 14, 0f);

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
        /// линией под текстом, по которой бежит анимированный блик. Замена
        /// GUILayout.Label(text, UITheme.Header).</summary>
        public static void HeaderLabel(string text)
        {
            EnsureInitialized();
            float fade = BeginEntrance();
            Color prevColor = GUI.color;
            GUI.color = new Color(prevColor.r, prevColor.g, prevColor.b, prevColor.a * fade);

            var rect = GUILayoutUtility.GetRect(new GUIContent(text), headerStyle);

            var shadowRect = rect;
            shadowRect.x += 1; shadowRect.y += 1;
            var shadowStyle = new GUIStyle(headerStyle) { normal = { textColor = new Color(0, 0, 0, 0.45f) } };
            GUI.Label(shadowRect, text, shadowStyle);
            GUI.Label(rect, text, headerStyle);

            var lineRect = GUILayoutUtility.GetRect(rect.width, 6f);
            lineRect.width = Mathf.Min(rect.width, 140f);
            var lineCenter = new Rect(lineRect.x, lineRect.y + lineRect.height * 0.5f - 0.5f, lineRect.width, 1f);

            if (Event.current.type == EventType.Repaint)
            {
                // Дышащее свечение самой линии.
                Color pulse = AccentGlow;
                pulse.a *= Breathe(2.0f, 0.7f, 1f) * fade;
                Color prev2 = GUI.color;
                GUI.color = pulse;
                GUI.DrawTexture(lineCenter, dividerTex, ScaleMode.StretchToFill, true);
                GUI.color = prev2;
            }

            GUI.color = prevColor;
        }

        /// <summary>Обычный текст, слегка разряженный по буквам (трекинг) — читается менее "дефолтно".</summary>
        public static void BodyLabel(string text)
        {
            EnsureInitialized();
            float fade = BeginEntrance();
            Color prevColor = GUI.color;
            GUI.color = new Color(prevColor.r, prevColor.g, prevColor.b, prevColor.a * fade);
            GUILayout.Label(Tracked(text, 1), labelStyle);
            GUI.color = prevColor;
        }

        /// <summary>
        /// Заголовок раздела с маленьким акцентным маркером слева, который мягко пульсирует
        /// свечением, вместо голого текста. Все элементы выравниваются по центру внутри строки.
        /// accentColor — необязательный override акцента (например, красный для опасных разделов);
        /// если не передан, используется обычный фиолетовый Accent — старые вызовы не меняются.
        /// </summary>
        public static void SectionLabel(string text, Color? accentColor = null)
        {
            EnsureInitialized();

            if (string.IsNullOrEmpty(text))
            {
                GUILayout.Space(4f);
                return;
            }

            Color accent = accentColor ?? Accent;
            float fade = BeginEntrance();

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 13;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = accent;
            titleStyle.padding = new RectOffset(4, 4, 2, 2);

            float pulse = Breathe(2.4f, 0.75f, 1f);

            GUILayout.BeginHorizontal();

            // Маленький квадратик-маркер — дышит свечением в такт.
            Color markerColor = accent;
            markerColor.a *= pulse * fade;
            GUI.color = markerColor;
            GUILayout.Box("", GUILayout.Width(6), GUILayout.Height(14));
            GUI.color = new Color(1f, 1f, 1f, fade);

            GUILayout.Space(4);

            Color prevTextColor = titleStyle.normal.textColor;
            titleStyle.normal.textColor = new Color(prevTextColor.r, prevTextColor.g, prevTextColor.b, prevTextColor.a * fade);
            GUILayout.Label(text, titleStyle);

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUI.color = Color.white;

            // Тонкая линия под заголовком, с тем же дыханием.
            var lineRect = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                Color lineColor = accent;
                lineColor.a *= (0.35f + 0.25f * pulse) * fade;
                Color prev2 = GUI.color;
                GUI.color = lineColor;
                GUI.DrawTexture(lineRect, dividerTex, ScaleMode.StretchToFill, true);
                GUI.color = prev2;
            }

            GUILayout.Space(2);
        }

        /// <summary>Тонкая затухающая по краям горизонтальная линия — вместо GUILayout.Space между
        /// блоками. По линии бежит едва заметный блик.</summary>
        public static void Divider(float height = 10f)
        {
            EnsureInitialized();
            float fade = BeginEntrance();
            var rect = GUILayoutUtility.GetRect(1f, height, GUILayout.ExpandWidth(true));
            var lineRect = new Rect(rect.x, rect.y + height * 0.5f - 0.5f, rect.width, 1f);

            if (Event.current.type == EventType.Repaint)
            {
                Color prev = GUI.color;
                Color c = AccentDim;
                c.a *= (0.65f + 0.35f * Breathe(1.6f, 0.5f, 1f)) * fade;
                GUI.color = c;
                GUI.DrawTexture(lineRect, dividerTex, ScaleMode.StretchToFill, true);
                GUI.color = prev;
            }
        }

        /// <summary>
        /// Общая логика нажимаемой кнопки: honest hover/press через GUIUtility.hotControl
        /// (стандартный IMGUI-паттерн), а не просто "MouseDown внутри Rect" — благодаря этому
        /// кнопка не "кликается" повторно, если увести мышь в сторону перед отпусканием.
        ///
        /// Поверх этого — анимационный слой: hover/press плавно интерполируются (а не
        /// щёлкают мгновенно), при наведении под кнопкой мягко проявляется свечение-ореол,
        /// клик даёт короткую "пружинку" (масштаб) и вспышку, а смена цвета (например, у
        /// тумблера ON/OFF) кросс-фейдит, а не переключается рывком.
        /// </summary>
        private static bool DrawButtonCore(Rect rect, string label, Color tint, float alphaMul = 1f)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            bool hover = rect.Contains(e.mousePosition);
            bool clicked = false;
            var anim = GetAnim(id);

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
                        if (hover)
                        {
                            clicked = true;
                            anim.clickPulse = 1f;
                        }
                    }
                    break;
            }

            bool pressed = GUIUtility.hotControl == id && hover;

            if (!anim.tintInit)
            {
                anim.tint = tint;
                anim.tintInit = true;
            }

            if (e.type == EventType.Repaint)
            {
                float dt = SafeDelta;
                anim.hoverT = Mathf.MoveTowards(anim.hoverT, hover ? 1f : 0f, dt * 6f);
                anim.pressT = Mathf.MoveTowards(anim.pressT, pressed ? 1f : 0f, dt * 14f);
                anim.clickPulse = Mathf.MoveTowards(anim.clickPulse, 0f, dt * 2.6f);
                // Кросс-фейд цвета (важно для тумблера: ON/OFF переливаются, а не щёлкают).
                anim.tint = Color.Lerp(anim.tint, tint, 1f - Mathf.Exp(-dt * 9f));
            }

            if (e.type == EventType.Repaint)
            {
                Color prev = GUI.color;
                Color baseTint = anim.tint;

                // Мягкий ореол-свечение под кнопкой при наведении, растущий вместе с hoverT.
                if (anim.hoverT > 0.01f)
                {
                    float expand = 5f * anim.hoverT;
                    Rect glowRect = new Rect(rect.x - expand, rect.y - expand,
                        rect.width + expand * 2f, rect.height + expand * 2f);
                    Color glowColor = baseTint;
                    glowColor.a = anim.hoverT * 0.55f * alphaMul;
                    GUI.color = glowColor;
                    GUI.DrawTexture(glowRect, hoverGlowTex, ScaleMode.StretchToFill, true);
                }

                // Яркость от hover/press — интерполированная, не мгновенная.
                float brightness = 1f + anim.hoverT * 0.20f - anim.pressT * 0.45f;
                Color drawTint = new Color(baseTint.r * brightness, baseTint.g * brightness,
                    baseTint.b * brightness, baseTint.a * alphaMul);

                // "Пружинка" клика — короткий пуш масштаба, гаснущий вместе с clickPulse.
                float pop = anim.clickPulse * 0.07f;
                Rect buttonRect = new Rect(
                    rect.x - rect.width * pop * 0.5f,
                    rect.y - rect.height * pop * 0.5f,
                    rect.width * (1f + pop),
                    rect.height * (1f + pop));

                GUI.color = drawTint;
                GUI.DrawTexture(buttonRect, flatButtonTex, ScaleMode.StretchToFill, true);

                // Вспышка на клик — белый оверлей, быстро гаснущий.
                if (anim.clickPulse > 0.01f)
                {
                    Color flash = Color.white;
                    flash.a = anim.clickPulse * 0.4f * alphaMul;
                    GUI.color = flash;
                    GUI.DrawTexture(buttonRect, flatButtonTex, ScaleMode.StretchToFill, true);
                }

                GUI.color = new Color(1f, 1f, 1f, alphaMul); // текст красим отдельно — фиксированным цветом, тонируем только альфой входа
                var textRect = new Rect(rect.x + 4f, rect.y, rect.width - 8f, rect.height);
                GUI.Label(textRect, label, buttonLabelStyle);

                GUI.color = prev;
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
            float fade = BeginEntrance();
            GUILayout.Space(3f);
            Rect rect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                GUILayout.Height(height), GUILayout.ExpandWidth(true));
            return DrawButtonCore(rect, label, Accent, fade);
        }

        /// <summary>
        /// Тумблер: та же прямоугольная кнопка, что и DrawButton — меняется только цвет
        /// (ToggleOn/ToggleOff), плавно кросс-фейдя между ними, текст остаётся просто подписью
        /// без "ON/OFF". Сигнатура не изменилась — можно оставить вызов там же, где был раньше.
        /// </summary>
        public static bool DrawToggleButton(string label, bool value, float height = 20f)
        {
            EnsureInitialized();
            float fade = BeginEntrance();
            GUILayout.Space(3f);
            Rect rect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                GUILayout.Height(height), GUILayout.ExpandWidth(true));

            bool clicked = DrawButtonCore(rect, label, value ? ToggleOn : ToggleOff, fade);
            return clicked ? !value : value;
        }

        // ============================================================
        //  Навигация по боковой панели (сайдбар) — отдельный визуальный
        //  язык от DrawButton: полноширинная строка, без рамки, с мягкой
        //  подсветкой фона и скользящим акцентным индикатором слева у
        //  выбранного пункта. Не хранит состояние выбора сама — какой
        //  таб активен, решает вызывающий код, как обычный radio-выбор.
        // ============================================================

        private class SidebarAnim
        {
            public float selectT;
            public float hoverT;
        }

        private static readonly Dictionary<int, SidebarAnim> sidebarAnims = new Dictionary<int, SidebarAnim>();

        private static SidebarAnim GetSidebarAnim(int id)
        {
            if (!sidebarAnims.TryGetValue(id, out var a))
            {
                a = new SidebarAnim();
                sidebarAnims[id] = a;
            }
            return a;
        }

        /// <summary>Пункт навигации в сайдбаре. accentColor — необязательный override акцента
        /// (например, красный для "Danger Zone"); по умолчанию обычный Accent.</summary>
        public static bool DrawSidebarTab(string label, bool selected, float height = 32f, Color? accentColor = null)
        {
            EnsureInitialized();
            Color accent = accentColor ?? Accent;
            float fade = BeginEntrance();
            GUILayout.Space(2f);
            Rect rect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                GUILayout.Height(height), GUILayout.ExpandWidth(true));

            int id = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            bool hover = rect.Contains(e.mousePosition);
            bool clicked = false;
            var anim = GetSidebarAnim(id);

            if (e.type == EventType.MouseDown && hover && e.button == 0)
            {
                e.Use();
                clicked = true;
            }

            if (e.type == EventType.Repaint)
            {
                float dt = SafeDelta;
                anim.selectT = Mathf.MoveTowards(anim.selectT, selected ? 1f : 0f, dt * 8f);
                anim.hoverT = Mathf.MoveTowards(anim.hoverT, hover ? 1f : 0f, dt * 8f);

                Color prev = GUI.color;

                // Фон подсветки: заметнее у выбранного пункта, едва заметен просто при наведении.
                float bgAlpha = anim.selectT * 0.18f + anim.hoverT * (1f - anim.selectT) * 0.08f;
                if (bgAlpha > 0.004f)
                {
                    Color bg = accent;
                    bg.a = bgAlpha * fade;
                    GUI.color = bg;
                    GUI.DrawTexture(rect, flatButtonTex, ScaleMode.StretchToFill, true);
                }

                // Скользящий индикатор слева — вырастает по высоте вместе с выбором.
                if (anim.selectT > 0.01f)
                {
                    float barH = rect.height * 0.6f * anim.selectT;
                    Rect barRect = new Rect(rect.x, rect.y + (rect.height - barH) * 0.5f, 3f, barH);
                    Color bar = accent;
                    bar.a = anim.selectT * fade;
                    GUI.color = bar;
                    GUI.DrawTexture(barRect, flatButtonTex, ScaleMode.StretchToFill, true);
                }

                GUI.color = prev;

                var navLabelStyle = new GUIStyle(buttonLabelStyle)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontSize = 12
                };
                Color textColor = Color.Lerp(TextMuted, TextHeader, Mathf.Max(anim.selectT, anim.hoverT * 0.6f));
                textColor.a *= fade;
                navLabelStyle.normal.textColor = textColor;

                var textRect = new Rect(rect.x + 12f, rect.y, rect.width - 16f, rect.height);
                GUI.Label(textRect, label, navLabelStyle);
            }

            return clicked;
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