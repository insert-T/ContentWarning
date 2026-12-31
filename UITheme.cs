using System.Collections.Generic;
using UnityEngine;
using System.Text;

namespace ContentWarning
{
    public static class UITheme
    {
        // ============================================================
        // Fluent / Frost theme API-compatible UITheme
        // Existing callers can keep using all public methods.
        // ============================================================

        public static readonly Color BgTop = new Color(0.075f, 0.082f, 0.095f, 0.97f);
        public static readonly Color BgBottom = new Color(0.045f, 0.050f, 0.060f, 0.97f);
        public static readonly Color Accent = new Color(0.18f, 0.55f, 0.96f, 1f);
        public static readonly Color AccentGlow = new Color(0.28f, 0.64f, 1.00f, 1f);
        public static readonly Color AccentDim = new Color(0.20f, 0.24f, 0.30f, 1f);
        public static readonly Color TextHeader = new Color(0.94f, 0.96f, 0.99f, 1f);
        public static readonly Color TextMuted = new Color(0.60f, 0.66f, 0.74f, 1f);
        public static readonly Color ToggleOn = new Color(0.20f, 0.72f, 0.55f, 1f);
        public static readonly Color ToggleOff = new Color(0.72f, 0.30f, 0.34f, 1f);

        private static GUIStyle panelStyle, headerStyle, labelStyle, sectionStyle, buttonLabelStyle;

        private static GUIStyle scrollViewStyle;
        private static GUIStyle verticalScrollbarStyle;
        private static GUIStyle verticalScrollbarThumbStyle;
        private static GUIStyle horizontalScrollbarStyle;
        private static GUIStyle horizontalScrollbarThumbStyle;

        private static Texture2D panelBg, cardTex, buttonTex, hoverTex, dividerTex;

        private static bool initialized;

        private static readonly Stack<GUIStyle> savedVerticalScrollbars =
            new Stack<GUIStyle>();

        private static readonly Stack<GUIStyle> savedVerticalScrollbarThumbs =
            new Stack<GUIStyle>();

        private static readonly Stack<GUIStyle> savedHorizontalScrollbars =
            new Stack<GUIStyle>();

        private static readonly Stack<GUIStyle> savedHorizontalScrollbarThumbs =
            new Stack<GUIStyle>();

        private class Anim
        {
            public float hoverT, pressT, clickPulse;
            public Color tint;
            public bool tintInit;
        }

        private class SidebarAnim
        {
            public float selectT, hoverT;
        }

        private static readonly Dictionary<int, Anim> buttonAnims =
            new Dictionary<int, Anim>();

        private static readonly Dictionary<int, SidebarAnim> sidebarAnims =
            new Dictionary<int, SidebarAnim>();

        private static float panelOpenStartTime = -1f;

        private const float PanelFadeDuration = 0.24f;

        private static int entranceIndex;
        private static int entranceFrame = -1;
        private static EventType entrancePassType = EventType.Ignore;

        private const float EntranceStagger = 0.035f;
        private const float EntranceMaxDelay = 0.28f;

        private static Anim GetAnim(int id)
        {
            Anim a;

            if (!buttonAnims.TryGetValue(id, out a))
            {
                a = new Anim();
                buttonAnims[id] = a;
            }

            return a;
        }

        private static SidebarAnim GetSidebarAnim(int id)
        {
            SidebarAnim a;

            if (!sidebarAnims.TryGetValue(id, out a))
            {
                a = new SidebarAnim();
                sidebarAnims[id] = a;
            }

            return a;
        }

        public static void NotifyWindowOpened()
        {
            panelOpenStartTime = Time.realtimeSinceStartup;
        }

        public static void NotifyWindowClosed()
        {
            panelOpenStartTime = -1f;
        }

        public static float PanelOpenProgress()
        {
            if (panelOpenStartTime < 0f)
                return 1f;

            float t = Mathf.Clamp01(
                (Time.realtimeSinceStartup - panelOpenStartTime)
                / PanelFadeDuration
            );

            return t * t * (3f - 2f * t);
        }

        private static float SafeDelta
        {
            get
            {
                return Mathf.Min(Time.deltaTime, 0.05f);
            }
        }

        private static float Breathe(
            float speed = 2.0f,
            float min = 0.82f,
            float max = 1f)
        {
            float s =
                0.5f +
                0.5f *
                Mathf.Sin(Time.realtimeSinceStartup * speed);

            return Mathf.Lerp(min, max, s);
        }

        private static float BeginEntrance()
        {
            Event e = Event.current;

            if (
                e.type != entrancePassType ||
                Time.frameCount != entranceFrame
            )
            {
                entrancePassType = e.type;
                entranceFrame = Time.frameCount;
                entranceIndex = 0;
            }

            int index = entranceIndex++;

            float elapsed =
                panelOpenStartTime < 0f
                    ? 999f
                    : Time.realtimeSinceStartup - panelOpenStartTime;

            float delay =
                Mathf.Min(
                    index * EntranceStagger,
                    EntranceMaxDelay
                );

            float t =
                Mathf.Clamp01(
                    (elapsed - delay) / PanelFadeDuration
                );

            float fade =
                t * t * (3f - 2f * t);

            if (fade < 0.999f)
                GUILayout.Space((1f - fade) * 7f);

            return fade;
        }

        private static Texture2D RoundedRect(
            int size,
            int radius,
            Color fill,
            Color border,
            int borderWidth)
        {
            Texture2D tex = new Texture2D(
                size,
                size,
                TextureFormat.RGBA32,
                false
            );

            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels =
                new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d =
                        SignedRoundedDistance(
                            x,
                            y,
                            size,
                            radius
                        );

                    Color c = fill;

                    if (d < 0f)
                    {
                        float edge =
                            Mathf.Clamp01(1f + d);

                        c.a *= edge;
                    }
                    else if (d < borderWidth)
                    {
                        c = border;
                    }

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return tex;
        }

        private static float SignedRoundedDistance(
            int x,
            int y,
            int size,
            int radius)
        {
            float left = x;
            float right = size - 1 - x;
            float top = y;
            float bottom = size - 1 - y;

            float dx =
                radius -
                Mathf.Min(left, right);

            float dy =
                radius -
                Mathf.Min(top, bottom);

            if (dx > 0f && dy > 0f)
            {
                return radius -
                    Mathf.Sqrt(
                        dx * dx +
                        dy * dy
                    );
            }

            return Mathf.Min(
                Mathf.Min(left, right),
                Mathf.Min(top, bottom)
            );
        }

        private static Texture2D GlowRect(
            int size,
            int radius,
            Color glow)
        {
            Texture2D tex = new Texture2D(
                size,
                size,
                TextureFormat.RGBA32,
                false
            );

            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] p =
                new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d =
                        SignedRoundedDistance(
                            x,
                            y,
                            size,
                            radius
                        );

                    float a =
                        d < 0f
                            ? 0f
                            : Mathf.Pow(
                                Mathf.Clamp01(
                                    1f - d / 12f
                                ),
                                2f
                            ) * glow.a;

                    Color c = glow;
                    c.a = a;

                    p[y * size + x] = c;
                }
            }

            tex.SetPixels(p);
            tex.Apply();

            return tex;
        }

        private static Texture2D FadingLine(
            int width,
            Color color)
        {
            Texture2D tex = new Texture2D(
                width,
                1,
                TextureFormat.RGBA32,
                false
            );

            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] p =
                new Color[width];

            for (int x = 0; x < width; x++)
            {
                float t =
                    (float)x /
                    (width - 1);

                float a =
                    1f -
                    Mathf.Abs(t - 0.5f) * 2f;

                Color c = color;
                c.a *= a;

                p[x] = c;
            }

            tex.SetPixels(p);
            tex.Apply();

            return tex;
        }

        private static Texture2D ScrollbarTexture(
            Color color,
            int width,
            int height,
            int radius)
        {
            Texture2D tex = new Texture2D(
                width,
                height,
                TextureFormat.RGBA32,
                false
            );

            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels =
                new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float left = x;
                    float right = width - 1 - x;
                    float top = y;
                    float bottom = height - 1 - y;

                    float dx =
                        radius -
                        Mathf.Min(left, right);

                    float dy =
                        radius -
                        Mathf.Min(top, bottom);

                    float distance;

                    if (dx > 0f && dy > 0f)
                    {
                        distance =
                            Mathf.Sqrt(
                                dx * dx +
                                dy * dy
                            );
                    }
                    else
                    {
                        distance =
                            Mathf.Max(dx, dy);
                    }

                    Color c = color;

                    if (distance > radius + 0.5f)
                        c.a = 0f;

                    pixels[y * width + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return tex;
        }

        public static void EnsureInitialized()
        {
            if (initialized)
                return;

            initialized = true;

            panelBg = RoundedRect(
                64,
                4,
                BgTop,
                AccentDim,
                1
            );

            cardTex = RoundedRect(
                32,
                3,
                new Color(
                    0.10f,
                    0.115f,
                    0.135f,
                    0.94f
                ),
                new Color(
                    0.19f,
                    0.22f,
                    0.27f,
                    1f
                ),
                1
            );

            buttonTex = RoundedRect(
                32,
                2,
                new Color(
                    0.13f,
                    0.15f,
                    0.18f,
                    1f
                ),
                new Color(
                    0.26f,
                    0.30f,
                    0.36f,
                    1f
                ),
                1
            );

            hoverTex =
                GlowRect(
                    48,
                    5,
                    AccentGlow
                );

            dividerTex =
                FadingLine(
                    128,
                    AccentDim
                );

            // ========================================================
            // CUSTOM SCROLLBAR
            // ========================================================

            Texture2D scrollTrackTex =
                ScrollbarTexture(
                    new Color(
                        0.025f,
                        0.040f,
                        0.070f,
                        0.30f
                    ),
                    8,
                    8,
                    4
                );

            Texture2D scrollThumbTex =
                ScrollbarTexture(
                    new Color(
                        0.10f,
                        0.25f,
                        0.46f,
                        0.88f
                    ),
                    8,
                    8,
                    4
                );

            Texture2D scrollThumbHoverTex =
                ScrollbarTexture(
                    new Color(
                        0.16f,
                        0.36f,
                        0.62f,
                        0.96f
                    ),
                    8,
                    8,
                    4
                );

            scrollViewStyle =
                new GUIStyle(
                    GUI.skin.scrollView
                );

            verticalScrollbarStyle =
                new GUIStyle(
                    GUI.skin.verticalScrollbar
                )
                {
                    fixedWidth = 5f,
                    margin = new RectOffset(
                        2,
                        2,
                        0,
                        0
                    ),
                    padding = new RectOffset(
                        0,
                        0,
                        0,
                        0
                    )
                };

            verticalScrollbarStyle.normal.background =
                scrollTrackTex;

            verticalScrollbarStyle.hover.background =
                scrollTrackTex;

            verticalScrollbarStyle.active.background =
                scrollTrackTex;

            verticalScrollbarStyle.focused.background =
                scrollTrackTex;

            verticalScrollbarThumbStyle =
                new GUIStyle(
                    GUI.skin.verticalScrollbarThumb
                )
                {
                    fixedWidth = 5f,
                    margin = new RectOffset(
                        0,
                        0,
                        0,
                        0
                    ),
                    padding = new RectOffset(
                        0,
                        0,
                        0,
                        0
                    )
                };

            verticalScrollbarThumbStyle.normal.background =
                scrollThumbTex;

            verticalScrollbarThumbStyle.hover.background =
                scrollThumbHoverTex;

            verticalScrollbarThumbStyle.active.background =
                scrollThumbHoverTex;

            verticalScrollbarThumbStyle.focused.background =
                scrollThumbHoverTex;

            horizontalScrollbarStyle =
                new GUIStyle(
                    GUI.skin.horizontalScrollbar
                )
                {
                    fixedHeight = 5f,
                    margin = new RectOffset(
                        0,
                        0,
                        2,
                        2
                    ),
                    padding = new RectOffset(
                        0,
                        0,
                        0,
                        0
                    )
                };

            horizontalScrollbarStyle.normal.background =
                scrollTrackTex;

            horizontalScrollbarStyle.hover.background =
                scrollTrackTex;

            horizontalScrollbarStyle.active.background =
                scrollTrackTex;

            horizontalScrollbarStyle.focused.background =
                scrollTrackTex;

            horizontalScrollbarThumbStyle =
                new GUIStyle(
                    GUI.skin.horizontalScrollbarThumb
                )
                {
                    fixedHeight = 5f,
                    margin = new RectOffset(
                        0,
                        0,
                        0,
                        0
                    ),
                    padding = new RectOffset(
                        0,
                        0,
                        0,
                        0
                    )
                };

            horizontalScrollbarThumbStyle.normal.background =
                scrollThumbTex;

            horizontalScrollbarThumbStyle.hover.background =
                scrollThumbHoverTex;

            horizontalScrollbarThumbStyle.active.background =
                scrollThumbHoverTex;

            horizontalScrollbarThumbStyle.focused.background =
                scrollThumbHoverTex;

            // ========================================================
            // TEXT
            // ========================================================

            headerStyle =
                new GUIStyle(
                    GUI.skin.label
                )
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    normal =
                    {
                        textColor = TextHeader
                    },
                    padding = new RectOffset(
                        0,
                        0,
                        0,
                        2
                    )
                };

            labelStyle =
                new GUIStyle(
                    GUI.skin.label
                )
                {
                    fontSize = 12,
                    normal =
                    {
                        textColor = TextMuted
                    }
                };

            sectionStyle =
                new GUIStyle(
                    GUI.skin.label
                )
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    normal =
                    {
                        textColor = Accent
                    }
                };

            buttonLabelStyle =
                new GUIStyle(
                    GUI.skin.label
                )
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(
                        8,
                        8,
                        0,
                        0
                    ),
                    normal =
                    {
                        textColor = TextHeader
                    }
                };

            // ========================================================
            // WINDOW
            // ========================================================

            panelStyle =
                new GUIStyle(
                    GUI.skin.window
                )
                {
                    border = new RectOffset(
                        4,
                        4,
                        4,
                        4
                    ),
                    padding = new RectOffset(
                        14,
                        14,
                        26,
                        14
                    ),
                    normal =
                    {
                        background = panelBg,
                        textColor = TextHeader
                    },
                    onNormal =
                    {
                        background = panelBg,
                        textColor = TextHeader
                    },
                    fontSize = 13,
                    fontStyle = FontStyle.Bold
                };
        }

        public static GUIStyle Header
        {
            get
            {
                EnsureInitialized();
                return headerStyle;
            }
        }

        public static GUIStyle Label
        {
            get
            {
                EnsureInitialized();
                return labelStyle;
            }
        }

        public static GUIStyle Section
        {
            get
            {
                EnsureInitialized();
                return sectionStyle;
            }
        }

        public static GUIStyle Window()
        {
            EnsureInitialized();
            return panelStyle;
        }

        public static void HeaderLabel(string text)
        {
            EnsureInitialized();

            float fade = BeginEntrance();

            Color prev = GUI.color;

            GUI.color =
                new Color(
                    1f,
                    1f,
                    1f,
                    fade
                );

            Rect r =
                GUILayoutUtility.GetRect(
                    new GUIContent(text),
                    headerStyle
                );

            Rect shadow = r;

            shadow.x += 1f;
            shadow.y += 1f;

            GUIStyle shadowStyle =
                new GUIStyle(
                    headerStyle
                );

            shadowStyle.normal.textColor =
                new Color(
                    0f,
                    0f,
                    0f,
                    0.35f
                );

            GUI.Label(
                shadow,
                text,
                shadowStyle
            );

            GUI.Label(
                r,
                text,
                headerStyle
            );

            Rect line =
                GUILayoutUtility.GetRect(
                    Mathf.Min(r.width, 170f),
                    4f
                );

            line.width =
                Mathf.Min(
                    r.width,
                    170f
                );

            if (Event.current.type == EventType.Repaint)
            {
                Color c = AccentGlow;

                c.a *=
                    Breathe(
                        2.2f,
                        0.65f,
                        1f
                    ) * fade;

                GUI.color = c;

                GUI.DrawTexture(
                    new Rect(
                        line.x,
                        line.y + 1f,
                        line.width,
                        1f
                    ),
                    dividerTex,
                    ScaleMode.StretchToFill,
                    true
                );
            }

            GUI.color = prev;
        }

        public static void BodyLabel(string text)
        {
            EnsureInitialized();

            float fade =
                BeginEntrance();

            Color prev = GUI.color;

            GUI.color =
                new Color(
                    1f,
                    1f,
                    1f,
                    fade
                );

            GUILayout.Label(
                Tracked(text, 1),
                labelStyle
            );

            GUI.color = prev;
        }

        public static void SectionLabel(
string text,
Color? accentColor = null)
        {
            EnsureInitialized();

            if (string.IsNullOrEmpty(text))
            {
                GUILayout.Space(4f);
                return;
            }

            Color accent = accentColor ?? Accent;

            float fade = BeginEntrance();

            GUILayout.Space(4f);

            GUILayout.BeginHorizontal(
                GUILayout.Height(16f)
            );

            // ============================================================
            // ACCENT MARKER
            // ============================================================

            Rect markerRect = GUILayoutUtility.GetRect(
                3f,
                16f,
                GUILayout.Width(3f),
                GUILayout.Height(16f)
            );

            if (Event.current.type == EventType.Repaint)
            {
                Color marker = accent;
                marker.a = 0.95f * fade;

                Color prev = GUI.color;
                GUI.color = marker;

                GUI.DrawTexture(
                    markerRect,
                    Texture2D.whiteTexture,
                    ScaleMode.StretchToFill,
                    true
                );

                GUI.color = prev;
            }

            GUILayout.Space(7f);

            // ============================================================
            // TITLE
            // ============================================================

            string title = text.ToUpperInvariant();

            GUIStyle centeredStyle = new GUIStyle(sectionStyle)
            {
                alignment = TextAnchor.MiddleLeft,

                padding = new RectOffset(
                    0,
                    0,
                    0,
                    0
                ),

                margin = new RectOffset(
                    0,
                    0,
                    0,
                    0
                ),

                contentOffset = Vector2.zero,

                clipping = TextClipping.Clip
            };

            centeredStyle.normal.textColor = new Color(
                accent.r,
                accent.g,
                accent.b,
                fade
            );

            // Получаем ширину текста, но Y полностью берем
            // от markerRect — поэтому они находятся строго
            // на одной горизонтальной линии.
            Vector2 textSize = centeredStyle.CalcSize(
                new GUIContent(title)
            );

            Rect textRect = GUILayoutUtility.GetRect(
                textSize.x,
                16f,
                GUILayout.Width(textSize.x),
                GUILayout.Height(16f)
            );

            textRect.y = markerRect.y;
            textRect.height = markerRect.height;

            GUI.Label(
                textRect,
                title,
                centeredStyle
            );

            GUILayout.FlexibleSpace();

            GUILayout.EndHorizontal();

            GUI.color = Color.white;

            GUILayout.Space(3f);

            // ============================================================
            // DIVIDER
            // ============================================================

            Rect line = GUILayoutUtility.GetRect(
                1f,
                1f,
                GUILayout.ExpandWidth(true)
            );

            if (Event.current.type == EventType.Repaint)
            {
                Color c = accent;
                c.a = 0.22f * fade;

                Color prev = GUI.color;
                GUI.color = c;

                GUI.DrawTexture(
                    line,
                    dividerTex,
                    ScaleMode.StretchToFill,
                    true
                );

                GUI.color = prev;
            }
        }

        public static void Divider(
            float height = 10f)
        {
            EnsureInitialized();

            float fade =
                BeginEntrance();

            Rect r =
                GUILayoutUtility.GetRect(
                    1f,
                    height,
                    GUILayout.ExpandWidth(true)
                );

            if (Event.current.type ==
                EventType.Repaint)
            {
                Color c = AccentDim;

                c.a *= fade;

                GUI.color = c;

                GUI.DrawTexture(
                    new Rect(
                        r.x,
                        r.y + height * 0.5f,
                        r.width,
                        1f
                    ),
                    dividerTex,
                    ScaleMode.StretchToFill,
                    true
                );

                GUI.color = Color.white;
            }
        }

        // ============================================================
        // CUSTOM SCROLLVIEW
        // ============================================================

        public static Vector2 BeginScrollView(
            Vector2 scrollPosition,
            params GUILayoutOption[] options)
        {
            EnsureInitialized();

            // Сохраняем оригинальные стили Unity
            savedVerticalScrollbars.Push(
                GUI.skin.verticalScrollbar
            );

            savedVerticalScrollbarThumbs.Push(
                GUI.skin.verticalScrollbarThumb
            );

            savedHorizontalScrollbars.Push(
                GUI.skin.horizontalScrollbar
            );

            savedHorizontalScrollbarThumbs.Push(
                GUI.skin.horizontalScrollbarThumb
            );

            // Временно ставим наши стили
            GUI.skin.verticalScrollbar =
                verticalScrollbarStyle;

            GUI.skin.verticalScrollbarThumb =
                verticalScrollbarThumbStyle;

            GUI.skin.horizontalScrollbar =
                horizontalScrollbarStyle;

            GUI.skin.horizontalScrollbarThumb =
                horizontalScrollbarThumbStyle;

            // Используем обычную перегрузку.
            // Стили берутся из GUI.skin.
            return GUILayout.BeginScrollView(
                scrollPosition,
                options
            );
        }

        public static void EndScrollView()
        {
            GUILayout.EndScrollView();

            if (savedVerticalScrollbars.Count > 0)
            {
                GUI.skin.verticalScrollbar =
                    savedVerticalScrollbars.Pop();
            }

            if (savedVerticalScrollbarThumbs.Count > 0)
            {
                GUI.skin.verticalScrollbarThumb =
                    savedVerticalScrollbarThumbs.Pop();
            }

            if (savedHorizontalScrollbars.Count > 0)
            {
                GUI.skin.horizontalScrollbar =
                    savedHorizontalScrollbars.Pop();
            }

            if (savedHorizontalScrollbarThumbs.Count > 0)
            {
                GUI.skin.horizontalScrollbarThumb =
                    savedHorizontalScrollbarThumbs.Pop();
            }
        }

        private static bool DrawButtonCore(
            Rect rect,
            string label,
            Color tint,
            float alphaMul = 1f)
        {
            int id =
                GUIUtility.GetControlID(
                    FocusType.Passive
                );

            Event e = Event.current;

            bool hover =
                rect.Contains(
                    e.mousePosition
                );

            bool clicked = false;

            Anim a =
                GetAnim(id);

            if (
                e.type == EventType.MouseDown &&
                hover &&
                e.button == 0
            )
            {
                GUIUtility.hotControl = id;
                e.Use();
            }
            else if (
                e.type == EventType.MouseUp &&
                GUIUtility.hotControl == id
            )
            {
                GUIUtility.hotControl = 0;
                e.Use();

                if (hover)
                {
                    clicked = true;
                    a.clickPulse = 1f;
                }
            }

            bool pressed =
                GUIUtility.hotControl == id &&
                hover;

            if (!a.tintInit)
            {
                a.tint = tint;
                a.tintInit = true;
            }

            if (e.type == EventType.Repaint)
            {
                float dt = SafeDelta;

                a.hoverT =
                    Mathf.MoveTowards(
                        a.hoverT,
                        hover ? 1f : 0f,
                        dt * 8f
                    );

                a.pressT =
                    Mathf.MoveTowards(
                        a.pressT,
                        pressed ? 1f : 0f,
                        dt * 16f
                    );

                a.clickPulse =
                    Mathf.MoveTowards(
                        a.clickPulse,
                        0f,
                        dt * 4f
                    );

                a.tint =
                    Color.Lerp(
                        a.tint,
                        tint,
                        1f -
                        Mathf.Exp(-dt * 10f)
                    );

                Color prev = GUI.color;

                if (a.hoverT > 0.01f)
                {
                    Color glow = a.tint;

                    glow.a =
                        a.hoverT *
                        0.10f *
                        alphaMul;

                    GUI.color = glow;

                    Rect gr =
                        new Rect(
                            rect.x -
                            4f * a.hoverT,

                            rect.y -
                            3f * a.hoverT,

                            rect.width +
                            8f * a.hoverT,

                            rect.height +
                            6f * a.hoverT
                        );

                    GUI.DrawTexture(
                        gr,
                        hoverTex,
                        ScaleMode.StretchToFill,
                        true
                    );
                }

                float brightness =
                    1f +
                    a.hoverT * 0.045f -
                    a.pressT * 0.10f;

                Color draw =
                    new Color(
                        Mathf.Clamp01(
                            a.tint.r *
                            brightness
                        ),

                        Mathf.Clamp01(
                            a.tint.g *
                            brightness
                        ),

                        Mathf.Clamp01(
                            a.tint.b *
                            brightness
                        ),

                        alphaMul
                    );

                float pop = 0f;

                Rect br =
                    new Rect(
                        rect.x -
                        rect.width *
                        pop *
                        0.5f,

                        rect.y -
                        rect.height *
                        pop *
                        0.5f,

                        rect.width *
                        (1f + pop),

                        rect.height *
                        (1f + pop)
                    );

                GUI.color = draw;

                GUI.DrawTexture(
                    br,
                    buttonTex,
                    ScaleMode.StretchToFill,
                    true
                );

                if (a.clickPulse > 0.01f)
                {
                    Color flash =
                        Color.white;

                    flash.a =
                        a.clickPulse *
                        0.16f *
                        alphaMul;

                    GUI.color = flash;

                    GUI.DrawTexture(
                        br,
                        buttonTex,
                        ScaleMode.StretchToFill,
                        true
                    );
                }

                GUI.color =
                    new Color(
                        1f,
                        1f,
                        1f,
                        alphaMul
                    );

                GUI.Label(
                    new Rect(
                        rect.x + 4f,
                        rect.y,
                        rect.width - 8f,
                        rect.height
                    ),
                    label,
                    buttonLabelStyle
                );

                GUI.color = prev;
            }

            return clicked;
        }

        public static bool DrawButton(
            string label,
            float height = 20f)
        {
            EnsureInitialized();

            float fade =
                BeginEntrance();

            GUILayout.Space(3f);

            Rect rect =
                GUILayoutUtility.GetRect(
                    GUIContent.none,
                    GUIStyle.none,
                    GUILayout.Height(height),
                    GUILayout.ExpandWidth(true)
                );

            return DrawButtonCore(
                rect,
                label,
                Accent,
                fade
            );
        }

        public static bool DrawToggleButton(
            string label,
            bool value,
            float height = 20f)
        {
            EnsureInitialized();

            float fade =
                BeginEntrance();

            GUILayout.Space(3f);

            Rect rect =
                GUILayoutUtility.GetRect(
                    GUIContent.none,
                    GUIStyle.none,
                    GUILayout.Height(height),
                    GUILayout.ExpandWidth(true)
                );

            return DrawButtonCore(
                rect,
                label,
                value
                    ? ToggleOn
                    : ToggleOff,
                fade
            )
                ? !value
                : value;
        }

        public static bool DrawSidebarTab(
            string label,
            bool selected,
            float height = 32f,
            Color? accentColor = null)
        {
            EnsureInitialized();

            Color accent =
                accentColor ?? Accent;

            float fade =
                BeginEntrance();

            GUILayout.Space(2f);

            Rect rect =
                GUILayoutUtility.GetRect(
                    GUIContent.none,
                    GUIStyle.none,
                    GUILayout.Height(height),
                    GUILayout.ExpandWidth(true)
                );

            int id =
                GUIUtility.GetControlID(
                    FocusType.Passive
                );

            Event e = Event.current;

            bool hover =
                rect.Contains(
                    e.mousePosition
                );

            bool clicked = false;

            SidebarAnim a =
                GetSidebarAnim(id);

            if (
                e.type == EventType.MouseDown &&
                hover &&
                e.button == 0
            )
            {
                e.Use();
                clicked = true;
            }

            if (e.type == EventType.Repaint)
            {
                float dt = SafeDelta;

                a.selectT =
                    Mathf.MoveTowards(
                        a.selectT,
                        selected ? 1f : 0f,
                        dt * 9f
                    );

                a.hoverT =
                    Mathf.MoveTowards(
                        a.hoverT,
                        hover ? 1f : 0f,
                        dt * 9f
                    );

                Color prev = GUI.color;

                float alpha =
                    (
                        a.selectT * 0.11f +
                        a.hoverT *
                        (1f - a.selectT) *
                        0.055f
                    ) * fade;

                if (alpha > 0.001f)
                {
                    Color bg = accent;
                    bg.a = alpha;

                    GUI.color = bg;

                    GUI.DrawTexture(
                        new Rect(
                            rect.x + 4f,
                            rect.y + 1f,
                            rect.width - 8f,
                            rect.height - 2f
                        ),
                        cardTex,
                        ScaleMode.StretchToFill,
                        true
                    );
                }

                if (a.selectT > 0.01f)
                {
                    float h =
                        rect.height *
                        (
                            0.52f +
                            a.selectT * 0.30f
                        );

                    Rect bar =
                        new Rect(
                            rect.x,
                            rect.y +
                            (
                                rect.height -
                                h
                            ) * 0.5f,
                            3f,
                            h
                        );

                    Color bc = accent;

                    bc.a =
                        a.selectT *
                        fade;

                    GUI.color = bc;

                    GUI.DrawTexture(
                        bar,
                        buttonTex,
                        ScaleMode.StretchToFill,
                        true
                    );
                }

                GUI.color = prev;

                GUIStyle nav =
                    new GUIStyle(
                        buttonLabelStyle
                    );

                nav.alignment =
                    TextAnchor.MiddleLeft;

                nav.fontSize = 12;

                Color tc =
                    Color.Lerp(
                        TextMuted,
                        TextHeader,
                        Mathf.Max(
                            a.selectT,
                            a.hoverT * 0.65f
                        )
                    );

                tc.a *= fade;

                nav.normal.textColor = tc;

                GUI.Label(
                    new Rect(
                        rect.x + 13f,
                        rect.y,
                        rect.width - 18f,
                        rect.height
                    ),
                    label,
                    nav
                );
            }

            return clicked;
        }

        private static string Tracked(
            string text,
            int spaces)
        {
            if (
                spaces <= 0 ||
                string.IsNullOrEmpty(text)
            )
            {
                return text;
            }

            StringBuilder sb =
                new StringBuilder(
                    text.Length *
                    (spaces + 1)
                );

            for (
                int i = 0;
                i < text.Length;
                i++
            )
            {
                sb.Append(text[i]);

                if (i < text.Length - 1)
                    sb.Append(
                        ' ',
                        spaces
                    );
            }

            return sb.ToString();
        }
    }
}