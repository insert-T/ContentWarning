// =====================================================================================
//  InsightwareDesign.cs
//  Self-contained IMGUI design system extracted from the Insightware menu.
//
//  Target : Unity 2019.4+ (IMGUI / OnGUI), C# 7.3, no external dependencies.
//  Usage  : drop this single file into any Unity project (Assets/...). Everything lives in
//           the Insightware.Design namespace and every type is prefixed with "IW" so it
//           cannot collide with existing code.
//
//  MODULES
//    IWTheme        palette, surface colours and behaviour switches (design tokens)
//    IWLayout       pixel metrics of the window, sidebar, cards and controls
//    IWAnim         central tween engine (spring/SmoothDamp) for hover, press, toggle, tabs
//    IWTextures     procedural SDF textures: rounded rects, slider thumb, scrollbar pill
//    IWStyles       lazily built GUIStyle / texture set (call from OnGUI only)
//    IWIcons        anti-aliased duotone vector icons (Self, Players, Visual, World, ...)
//    IWUi           controls: button, toggle, slider, fields, card, sidebar, lists, scroll
//    IWMenu         complete animated window: header, sidebar, scrolling page, tab motion
//    IWWatermark    compact translucent HUD watermark
//    IWEsp          ESP overlay primitives: styled label, dot, line, boxes, tracer
//    IWWorldIcons   baked marker icons (truck / collector / cosmetic) + distance badge
//    IWDemoMenu     ready-to-use MonoBehaviour showing every control (drop on a GameObject)
//
//  QUICK START
//    public class MyMenu : MonoBehaviour
//    {
//        IWMenu menu;
//        void Awake()
//        {
//            menu = new IWMenu { BrandSubtitle = "MY GAME" };
//            menu.AddTab("SELF", "Main", w => 300f, page => { /* draw with IWUi.* */ });
//        }
//        void Update() { menu.Update(); }          // handles Insert key + animation timing
//        void OnGUI()  { menu.OnGUI(); IWWatermark.Draw(); }
//        void OnDestroy() { menu.Dispose(); IWStyles.Release(); }
//    }
//
//  NOTE  IMGUI multiplies GUI.color with GUIStyle text colours. Several labels in the
//  original menu rely on that (e.g. card titles are Accent x TextHeader). The same
//  combinations are reproduced here on purpose so the result is pixel-identical.
// =====================================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Insightware.Design
{
    // =================================================================================
    //  DESIGN TOKENS
    // =================================================================================

    /// <summary>Palette and behaviour switches. All values are the exact originals.</summary>
    public static class IWTheme
    {
        // ---- Brand / text ---------------------------------------------------------
        public static readonly Color Accent = new Color(0.31f, 0.55f, 1.00f, 1f);
        public static readonly Color AccentGlow = new Color(0.46f, 0.67f, 1.00f, 1f);
        public static readonly Color AccentDim = new Color(0.16f, 0.19f, 0.25f, 1f);
        public static readonly Color AccentPressed = new Color(0.34f, 0.70f, 1.00f, 1f);
        public static readonly Color TextHeader = new Color(0.95f, 0.96f, 0.98f, 1f);
        public static readonly Color TextMuted = new Color(0.56f, 0.60f, 0.68f, 1f);
        public static readonly Color ExpiryText = new Color(0.76f, 0.83f, 0.92f, 1f);

        // ---- Semantic -------------------------------------------------------------
        public static readonly Color Positive = new Color(0.24f, 0.78f, 0.56f, 1f);
        public static readonly Color Negative = new Color(0.88f, 0.36f, 0.41f, 1f);
        /// <summary>Tint for a "selected" chip (e.g. the chosen level).</summary>
        public static readonly Color Selected = new Color(0.30f, 0.72f, 1.00f, 1f);
        /// <summary>Tint for a "blocked / banned" chip.</summary>
        public static readonly Color Blocked = new Color(0.55f, 0.28f, 0.30f, 1f);

        // ---- Surfaces (premium graphite + cool blue) ------------------------------
        public static readonly Color WindowFill = new Color(0.030f, 0.043f, 0.064f, 0.98f);
        public static readonly Color WindowEdge = new Color(0.020f, 0.029f, 0.045f, 0.98f);
        public static readonly Color PanelFill = new Color(0.050f, 0.068f, 0.096f, 0.99f);
        public static readonly Color PanelEdge = new Color(0.037f, 0.050f, 0.073f, 0.99f);
        public static readonly Color PanelHoverFill = new Color(0.066f, 0.096f, 0.139f, 0.99f);
        public static readonly Color FieldFill = new Color(0.026f, 0.037f, 0.055f, 1f);
        public static readonly Color FieldFocusFill = new Color(0.045f, 0.071f, 0.105f, 1f);
        public static readonly Color ButtonFill = new Color(0.050f, 0.070f, 0.102f, 0.99f);
        public static readonly Color ButtonHoverFill = new Color(0.070f, 0.112f, 0.168f, 1f);
        public static readonly Color ButtonActiveFill = new Color(0.085f, 0.160f, 0.245f, 1f);
        public static readonly Color ToggleFill = new Color(0.035f, 0.050f, 0.074f, 1f);
        public static readonly Color ToggleOnFill = new Color(0.052f, 0.099f, 0.153f, 1f);
        public static readonly Color StatusFill = new Color(0.035f, 0.052f, 0.078f, 0.96f);
        public static readonly Color SwitchOff = new Color(0.16f, 0.20f, 0.27f, 1f);
        public static readonly Color SwitchOn = new Color(0.31f, 0.55f, 1.00f, 0.96f);
        public static readonly Color SwitchKnob = new Color(0.91f, 0.95f, 1.00f, 1f);
        public static readonly Color SliderTrackFill = new Color(0.16f, 0.18f, 0.23f, 1f);
        public static readonly Color SliderTrackEdge = new Color(0.13f, 0.15f, 0.19f, 1f);
        public static readonly Color BrandTileFill = new Color(0.025f, 0.040f, 0.075f, 0.42f);
        public static readonly Color BrandTileEdge = new Color(0.16f, 0.25f, 0.42f, 0.48f);
        public static readonly Color Keyline = new Color(0.30f, 0.53f, 0.78f, 0.20f);
        public static readonly Color ListWell = new Color(0.05f, 0.06f, 0.08f, 0.78f);
        public static readonly Color RowFill = new Color(0.13f, 0.15f, 0.18f, 0.95f);

        // ---- Scrollbar ------------------------------------------------------------
        public static readonly Color ScrollTrack = new Color(0.025f, 0.040f, 0.070f, 0.30f);
        public static readonly Color ScrollThumb = new Color(0.10f, 0.25f, 0.46f, 0.88f);
        public static readonly Color ScrollThumbHover = new Color(0.16f, 0.36f, 0.62f, 0.96f);

        // ---- Legacy window underlay (kept for pixel parity) -----------------------
        public static readonly Color UnderlayFill = new Color(0.063f, 0.067f, 0.078f, 0.97f);

        /// <summary>
        /// The original window style kept a dark rounded texture in its focused ("on") state
        /// beneath the real surface. It is invisible at the default opacity but makes the menu
        /// denser at low "Menu opacity" values. true = identical to the original.
        /// </summary>
        public static bool UseFocusedWindowUnderlay = true;

        /// <summary>Number formatting for slider read-outs.</summary>
        public static CultureInfo NumberCulture = CultureInfo.InvariantCulture;

        /// <summary>Rarity colours (0 common .. 3 legendary) used by collectible cards.</summary>
        public static Color Rarity(int rarity)
        {
            switch (Mathf.Clamp(rarity, 0, 3))
            {
                case 0: return new Color(0.66f, 0.69f, 0.74f, 0.92f);
                case 1: return new Color(0.35f, 0.80f, 0.48f, 0.94f);
                case 2: return new Color(0.34f, 0.58f, 0.96f, 0.96f);
                default: return new Color(0.72f, 0.42f, 0.96f, 0.98f);
            }
        }
    }

    /// <summary>Pixel metrics of the layout (window chrome, sidebar, page, cards, controls).</summary>
    public static class IWLayout
    {
        // Window
        public const float DefaultWindowWidth = 900f;
        public const float DefaultWindowHeight = 610f;
        public const float ScreenMargin = 10f;
        public const float HeaderHeight = 43f;       // drag area + divider position
        public const float ChipWidth = 285f;
        public const float ChipHeight = 27f;
        public const float ChipRightInset = 303f;    // chip.x = windowWidth - 303

        // Sidebar
        public const float SidebarX = 16f;
        public const float SidebarY = 57f;
        public const float SidebarWidth = 164f;
        public const float CategoryHeight = 16f;
        public const float CategoryStep = 19f;
        public const float TabHeight = 29f;
        public const float TabStep = 30f;
        public const float FooterDividerFromBottom = 39f;
        public const float FooterLabelFromBottom = 31f;

        // Content area
        public const float ContentGap = 18f;         // between sidebar and page, and right padding
        public const float ContentY = 56f;
        public const float ContentBottomInset = 72f; // contentArea.height = windowHeight - 72
        public const float ContentMinWidth = 300f;
        public const float ScrollbarGutter = 8f;     // page narrows by this when scrolling

        // Page / card
        public const float PageHeaderHeight = 49f;   // first card starts at area.y + 49
        public const float CardInset = 12f;
        public const float CardContentTop = 34f;
        public const float CardHeaderHeight = 36f;   // two-column cards
        public const float ControlRowHeight = 22f;
        public const float ButtonHeight = 25f;
        public const float StatusHeight = 28f;
        public const float SwitchWidth = 34f;
        public const float SwitchHeight = 14f;
    }

    // =================================================================================
    //  ANIMATION ENGINE
    // =================================================================================

    /// <summary>
    /// Central animation engine for the IMGUI menu. Callers only send targets and read the
    /// interpolated values; easing state, velocities and hover caches live here.
    /// All timing is unscaled and every cache is ticked at most once per Unity frame.
    /// </summary>
    public static class IWAnim
    {
        public const int KindSidebarHover = 1;
        public const int KindSidebarSelection = 2;
        public const int KindButtonHover = 3;
        public const int KindButtonPress = 4;
        public const int KindToggleHover = 5;
        public const int KindToggleValue = 6;
        public const int KindCardHover = 7;
        /// <summary>First kind id free for custom controls.</summary>
        public const int KindUserBase = 100;

        private struct TweenKey : IEquatable<TweenKey>
        {
            public Rect Rect;
            public string Label;
            public int Kind;

            public bool Equals(TweenKey other)
            {
                return Rect.Equals(other.Rect) &&
                       Kind == other.Kind &&
                       string.Equals(Label, other.Label, StringComparison.Ordinal);
            }

            public override bool Equals(object obj)
            {
                return obj is TweenKey && Equals((TweenKey)obj);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + Rect.GetHashCode();
                    hash = hash * 31 + (Label == null ? 0 : StringComparer.Ordinal.GetHashCode(Label));
                    hash = hash * 31 + Kind;
                    return hash;
                }
            }
        }

        private struct Tween
        {
            public float Value;
            public float Target;
            public float Velocity;
            public float SmoothTime;
            public int LastTouchedFrame;
        }

        private static readonly Dictionary<TweenKey, Tween> Tweens = new Dictionary<TweenKey, Tween>(256);
        private static readonly List<TweenKey> TweenIds = new List<TweenKey>(256);

        private static float menuProgress;
        private static float menuVelocity;
        private static float menuTarget;
        private static float tabProgress = 1f;
        private static float tabVelocity;
        private static int lastTickFrame = -1;

        public static float MenuProgress { get { return menuProgress; } }
        public static float TabProgress { get { return tabProgress; } }

        /// <summary>Reset transient animation state when the menu is created / destroyed.</summary>
        public static void Reset()
        {
            menuProgress = 0f;
            menuVelocity = 0f;
            menuTarget = 0f;
            tabProgress = 1f;
            tabVelocity = 0f;
            lastTickFrame = -1;
            Tweens.Clear();
            TweenIds.Clear();
        }

        /// <summary>Retargets the menu spring without restarting it mid-flight.</summary>
        public static void SetMenuTarget(bool open)
        {
            menuTarget = open ? 1f : 0f;
        }

        /// <summary>Hides the menu immediately: no fade, no translation, no closing spring.</summary>
        public static void HideMenuImmediately()
        {
            menuTarget = 0f;
            menuProgress = 0f;
            menuVelocity = 0f;
        }

        /// <summary>Starts the short content transition played when the user changes tabs.</summary>
        public static void PlayTabTransition()
        {
            tabProgress = 0f;
            tabVelocity = 0f;
        }

        /// <summary>Advance all animations once per Unity frame (extra calls in the same frame are ignored).</summary>
        public static void Tick(float unscaledDeltaTime)
        {
            int frame = Time.frameCount;
            if (lastTickFrame == frame)
                return;

            lastTickFrame = frame;
            float dt = Mathf.Clamp(unscaledDeltaTime, 0f, 0.05f);
            if (dt <= 0f)
                return;

            float menuSmoothTime = menuTarget > menuProgress ? 0.235f : 0.18f;
            menuProgress = Mathf.SmoothDamp(menuProgress, menuTarget, ref menuVelocity, menuSmoothTime, 9f, dt);

            if (Mathf.Abs(menuProgress - menuTarget) < 0.001f)
            {
                menuProgress = menuTarget;
                menuVelocity = 0f;
            }

            if (tabProgress < 0.9999f)
            {
                tabProgress = Mathf.SmoothDamp(tabProgress, 1f, ref tabVelocity, 0.19f, 13f, dt);
                if (tabProgress > 0.9999f)
                {
                    tabProgress = 1f;
                    tabVelocity = 0f;
                }
            }

            // Update the cached control tweens without enumerator or LINQ allocations.
            // Settled, untouched entries are pruned so the cache stays bounded in long sessions.
            for (int i = 0; i < TweenIds.Count;)
            {
                TweenKey id = TweenIds[i];
                Tween tween;
                if (!Tweens.TryGetValue(id, out tween))
                {
                    TweenIds[i] = TweenIds[TweenIds.Count - 1];
                    TweenIds.RemoveAt(TweenIds.Count - 1);
                    continue;
                }

                tween.Value = Mathf.SmoothDamp(tween.Value, tween.Target, ref tween.Velocity, tween.SmoothTime, 14f, dt);

                if (Mathf.Abs(tween.Value - tween.Target) < 0.0015f)
                {
                    tween.Value = tween.Target;
                    tween.Velocity = 0f;
                }

                bool settled = tween.Value == tween.Target && Mathf.Abs(tween.Velocity) < 0.001f;
                bool stale = frame - tween.LastTouchedFrame > 900;
                if (settled && stale)
                {
                    Tweens.Remove(id);
                    TweenIds[i] = TweenIds[TweenIds.Count - 1];
                    TweenIds.RemoveAt(TweenIds.Count - 1);
                    continue;
                }

                Tweens[id] = tween;
                i++;
            }
        }

        public static float EaseOutCubic(float value)
        {
            float t = Mathf.Clamp01(value);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        /// <summary>Small continuous pulse (0..1) used by the selected navigation marker.</summary>
        public static float Pulse01(float unscaledTime, float frequency)
        {
            return 0.5f + 0.5f * Mathf.Sin(unscaledTime * frequency);
        }

        /// <summary>Fades a UI control toward its current hover state (0..1).</summary>
        public static float HoverProgress(Rect rect, string label, bool hovered, int kind)
        {
            TweenKey id = MakeKey(rect, label, kind);
            Tween tween = GetOrCreate(id, 0f, 0.105f);
            tween.Target = hovered ? 1f : 0f;
            tween.SmoothTime = 0.105f;
            tween.LastTouchedFrame = Time.frameCount;
            Tweens[id] = tween;
            return tween.Value;
        }

        /// <summary>Interpolates a persistent boolean state, e.g. the toggle thumb position (0..1).</summary>
        public static float ValueProgress(Rect rect, string label, bool enabled, int kind, float smoothTime = 0.16f)
        {
            TweenKey id = MakeKey(rect, label, kind);
            float target = enabled ? 1f : 0f;
            Tween tween = GetOrCreate(id, target, smoothTime);
            tween.Target = target;
            tween.SmoothTime = Mathf.Clamp(smoothTime, 0.06f, 0.45f);
            tween.LastTouchedFrame = Time.frameCount;
            Tweens[id] = tween;
            return tween.Value;
        }

        /// <summary>Creates a short press flash that fades out smoothly.</summary>
        public static void TriggerPress(Rect rect, string label, int kind)
        {
            TweenKey id = MakeKey(rect, label, kind);
            Tween tween = GetOrCreate(id, 0f, 0.12f);
            tween.Value = 1f;
            tween.Target = 0f;
            tween.Velocity = 0f;
            tween.SmoothTime = 0.12f;
            tween.LastTouchedFrame = Time.frameCount;
            Tweens[id] = tween;
        }

        /// <summary>Reads a press flash; absent controls are fully idle.</summary>
        public static float PressProgress(Rect rect, string label, int kind)
        {
            TweenKey id = MakeKey(rect, label, kind);
            Tween tween;
            if (!Tweens.TryGetValue(id, out tween))
                return 0f;

            tween.LastTouchedFrame = Time.frameCount;
            Tweens[id] = tween;
            return tween.Value;
        }

        private static Tween GetOrCreate(TweenKey id, float initialValue, float smoothTime)
        {
            Tween tween;
            if (Tweens.TryGetValue(id, out tween))
                return tween;

            tween = new Tween
            {
                Value = initialValue,
                Target = initialValue,
                Velocity = 0f,
                SmoothTime = smoothTime,
                LastTouchedFrame = Time.frameCount
            };

            Tweens.Add(id, tween);
            TweenIds.Add(id);
            return tween;
        }

        private static TweenKey MakeKey(Rect rect, string label, int kind)
        {
            return new TweenKey { Rect = rect, Label = label, Kind = kind };
        }
    }

    // =================================================================================
    //  PROCEDURAL TEXTURES
    // =================================================================================

    /// <summary>
    /// Signed-distance based texture generators. All textures are mip-mapped and trilinear
    /// filtered so IMGUI can minify them cleanly. Release them with <see cref="Release"/>.
    /// </summary>
    public static class IWTextures
    {
        /// <summary>Flat 2x2 colour texture.</summary>
        public static Texture2D Solid(Color color)
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(new Color[] { color, color, color, color });
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Anti-aliased rounded rectangle. When fill == border the shape is solid; otherwise a
        /// 1.5 px border ramps from fill to border colour. Edge RGB is preserved in transparent
        /// texels so mip levels never produce dark halos.
        /// </summary>
        public static Texture2D RoundedRect(int width, int height, int radius, Color fill, Color border)
        {
            width = Mathf.Max(8, width);
            height = Mathf.Max(8, height);
            radius = Mathf.Clamp(radius, 0, Mathf.Min(width, height) / 2);

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 1;

            Color[] pixels = new Color[width * height];
            bool solidShape =
                Mathf.Abs(fill.r - border.r) < 0.001f &&
                Mathf.Abs(fill.g - border.g) < 0.001f &&
                Mathf.Abs(fill.b - border.b) < 0.001f &&
                Mathf.Abs(fill.a - border.a) < 0.001f;

            float shapeWidth = width;
            float shapeHeight = height;
            float shapeRadius = Mathf.Clamp(radius, 0f, Mathf.Min(shapeWidth, shapeHeight) * 0.5f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = SignedRoundedDistance(x + 0.5f, y + 0.5f, shapeWidth, shapeHeight, shapeRadius);
                    float coverage = Mathf.Clamp01(0.5f - d);
                    Color c;

                    if (solidShape)
                    {
                        c = fill;
                        c.a *= coverage;
                    }
                    else
                    {
                        const float borderWidth = 1.5f;
                        float borderBlend = Mathf.Clamp01((d + borderWidth) / borderWidth);
                        c = Color.Lerp(fill, border, borderBlend);
                        c.a *= coverage;
                    }

                    pixels[y * width + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>
        /// Square rounded texture with a 1.5 px inset and a configurable border width.
        /// Used for the legacy focused-window underlay.
        /// </summary>
        public static Texture2D InsetRoundedSquare(int size, int radius, Color fill, Color border, int borderWidth)
        {
            size = Mathf.Max(8, size);
            radius = Mathf.Clamp(radius, 0, size / 2);
            borderWidth = Mathf.Max(0, borderWidth);

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 1;

            Color[] pixels = new Color[size * size];
            const float inset = 1.5f;
            float innerSize = Mathf.Max(1f, size - inset * 2f);
            float innerRadius = Mathf.Clamp(radius - inset, 0f, innerSize * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = SignedRoundedDistance(x + 0.5f - inset, y + 0.5f - inset, innerSize, innerSize, innerRadius);
                    float coverage = Mathf.Clamp01(0.5f - d);
                    float borderBlend = borderWidth > 0 ? Mathf.Clamp01((d + borderWidth) / borderWidth) : 0f;

                    Color c = Color.Lerp(fill, border, borderBlend);
                    c.a *= coverage;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>
        /// Layered circular slider knob: antialiased silhouette, dark outer rim, narrow inner
        /// ring, directional shading and a restrained specular highlight. Generated at 256 px
        /// and mip-mapped so it stays crisp at the 18 px on-screen size.
        /// </summary>
        public static Texture2D SliderThumb(Color accent, float emphasis = 0f)
        {
            const int size = 256;
            const float radius = 103f;
            const float shadowSpread = 18f;

            emphasis = Mathf.Clamp01(emphasis);

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = "Insightware_DetailedSliderThumb";
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 2;

            Color rimDark = ScaleRgb(accent, 0.34f);
            Color rimLight = Color.Lerp(
                ScaleRgb(accent, 1.04f),
                new Color(0.82f, 0.92f, 1.00f, 1f),
                0.15f + emphasis * 0.12f);
            Color shadowColor = new Color(0.018f, 0.030f, 0.052f, 1f);
            Color specularColor = new Color(0.96f, 0.985f, 1f, 1f);

            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float signedDistance = distance - radius;

                    float coreCoverage = Mathf.Clamp01(0.5f - signedDistance);
                    float inward = Mathf.Max(0f, -signedDistance);
                    float radial = Mathf.Clamp01(1f - distance / radius);

                    // Subtle directional lighting keeps the knob readable at 16-18 px.
                    float nx = dx / radius;
                    float ny = dy / radius;
                    float light = Mathf.Clamp(0.86f - ny * 0.105f - nx * 0.075f + radial * 0.08f, 0.62f, 1.08f);
                    Color body = ScaleRgb(accent, light);

                    // Dark outer rim, then a thin cool highlight just inside it.
                    if (inward < 8f)
                    {
                        float rimT = Mathf.SmoothStep(0f, 1f, inward / 8f);
                        body = Color.Lerp(rimDark, body, rimT);
                    }

                    float ring = Mathf.Clamp01(1f - Mathf.Abs(inward - 13f) / 3.2f);
                    body = Color.Lerp(body, rimLight, ring * (0.27f + emphasis * 0.12f));

                    // Soft, elongated specular highlight in the upper-left quadrant.
                    float highlightX = (dx + radius * 0.25f) / (radius * 0.34f);
                    float highlightY = (dy - radius * 0.31f) / (radius * 0.16f);
                    float highlightDistance = Mathf.Sqrt(highlightX * highlightX + highlightY * highlightY);
                    float specular = Mathf.Clamp01(1f - highlightDistance);
                    specular *= 0.20f + emphasis * 0.12f;
                    body = Color.Lerp(body, specularColor, specular);

                    // Small, soft halo beneath the rim separates the thumb from the track.
                    float shadowT = Mathf.Clamp01(1f - Mathf.Max(0f, signedDistance) / shadowSpread);
                    float shadowAlpha = shadowT * shadowT * (0.20f + emphasis * 0.09f);
                    float outAlpha = coreCoverage + shadowAlpha * (1f - coreCoverage);

                    Color output;
                    if (outAlpha > 0.0001f)
                    {
                        float shadowWeight = shadowAlpha * (1f - coreCoverage);
                        output = new Color(
                            (body.r * coreCoverage + shadowColor.r * shadowWeight) / outAlpha,
                            (body.g * coreCoverage + shadowColor.g * shadowWeight) / outAlpha,
                            (body.b * coreCoverage + shadowColor.b * shadowWeight) / outAlpha,
                            outAlpha);
                    }
                    else
                    {
                        output = new Color(rimDark.r, rimDark.g, rimDark.b, 0f);
                    }

                    pixels[y * size + x] = output;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>4x supersampled rounded pill, used for scrollbar track and thumb.</summary>
        public static Texture2D ScrollbarPill(Color color, int width, int height, int radius)
        {
            const int supersample = 4;
            width = Mathf.Max(4, width) * supersample;
            height = Mathf.Max(4, height) * supersample;
            radius = Mathf.Max(1, radius) * supersample;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;

            Color[] pixels = new Color[width * height];
            const float inset = 1.5f;
            float shapeWidth = Mathf.Max(1f, width - inset * 2f);
            float shapeHeight = Mathf.Max(1f, height - inset * 2f);
            float shapeRadius = Mathf.Clamp(radius - inset, 0f, Mathf.Min(shapeWidth, shapeHeight) * 0.5f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = SignedRoundedDistance(x + 0.5f - inset, y + 0.5f - inset, shapeWidth, shapeHeight, shapeRadius);
                    Color c = color;
                    c.a *= Mathf.Clamp01(0.5f - d);
                    pixels[y * width + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>Signed distance of an axis-aligned rounded rectangle (negative = inside).</summary>
        public static float SignedRoundedDistance(float x, float y, float width, float height, float radius)
        {
            float halfWidth = width * 0.5f;
            float halfHeight = height * 0.5f;
            float r = Mathf.Clamp(radius, 0f, Mathf.Min(width, height) * 0.5f);

            float qx = Mathf.Abs(x - halfWidth) - (halfWidth - r);
            float qy = Mathf.Abs(y - halfHeight) - (halfHeight - r);
            float outsideX = Mathf.Max(qx, 0f);
            float outsideY = Mathf.Max(qy, 0f);
            float outsideDistance = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY);
            float insideDistance = Mathf.Min(Mathf.Max(qx, qy), 0f);

            return outsideDistance + insideDistance - r;
        }

        public static Color ScaleRgb(Color color, float scale)
        {
            return new Color(
                Mathf.Clamp01(color.r * scale),
                Mathf.Clamp01(color.g * scale),
                Mathf.Clamp01(color.b * scale),
                color.a);
        }

        /// <summary>Destroys an owned texture with the correct API for play / edit mode.</summary>
        public static void Release(ref Texture2D texture)
        {
            if (texture != null && texture != Texture2D.whiteTexture)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(texture);
                else
                    UnityEngine.Object.DestroyImmediate(texture);
            }

            texture = null;
        }
    }

    // =================================================================================
    //  STYLES & TEXTURES (lazy, OnGUI only)
    // =================================================================================

    /// <summary>
    /// Owns every texture and GUIStyle of the theme. Everything is built on first access
    /// (which must happen inside OnGUI because GUI.skin is required) and released by
    /// <see cref="Release"/>.
    /// </summary>
    public static class IWStyles
    {
        private static bool initialized;

        // textures
        private static Texture2D windowSurface, panel, panelHover, field, fieldFocus;
        private static Texture2D button, buttonHover, buttonActive;
        private static Texture2D toggle, toggleOn, switchTrackOff, switchTrackOn, switchThumb;
        private static Texture2D sliderTrack, sliderThumb, sliderThumbHover, sliderThumbActive;
        private static Texture2D status, brandTile, underlay;
        private static Texture2D scrollTrack, scrollThumb, scrollThumbHover;

        // styles
        private static GUIStyle window, pageTitle, cardTitle, brand, chip, buttonLabel, version;
        private static GUIStyle caption, body, overline, sidebar, expiry, textField, slider, sliderThumbStyle;
        private static GUIStyle listName, listDetail, listHint, searchHint, searchCount;
        private static GUIStyle watermarkBadge, watermarkBrand, watermarkProduct;
        private static GUIStyle vScrollbar, vScrollbarThumb, hScrollbar, hScrollbarThumb;

        // ---- textures -------------------------------------------------------------
        public static Texture2D WindowSurface { get { Ensure(); return windowSurface; } }
        public static Texture2D Panel { get { Ensure(); return panel; } }
        public static Texture2D PanelHover { get { Ensure(); return panelHover; } }
        public static Texture2D Field { get { Ensure(); return field; } }
        public static Texture2D FieldFocus { get { Ensure(); return fieldFocus; } }
        public static Texture2D Button { get { Ensure(); return button; } }
        public static Texture2D ButtonHover { get { Ensure(); return buttonHover; } }
        public static Texture2D ButtonActive { get { Ensure(); return buttonActive; } }
        public static Texture2D Toggle { get { Ensure(); return toggle; } }
        public static Texture2D ToggleOn { get { Ensure(); return toggleOn; } }
        public static Texture2D SwitchTrackOff { get { Ensure(); return switchTrackOff; } }
        public static Texture2D SwitchTrackOn { get { Ensure(); return switchTrackOn; } }
        public static Texture2D SwitchThumb { get { Ensure(); return switchThumb; } }
        public static Texture2D Status { get { Ensure(); return status; } }
        public static Texture2D BrandTile { get { Ensure(); return brandTile; } }

        // ---- styles ---------------------------------------------------------------
        /// <summary>GUI.Window style: transparent, zero padding (the surface is drawn by IWMenu).</summary>
        public static GUIStyle Window { get { Ensure(); return window; } }
        /// <summary>16 px bold page title.</summary>
        public static GUIStyle PageTitle { get { Ensure(); return pageTitle; } }
        /// <summary>11 px bold accent card / section title.</summary>
        public static GUIStyle CardTitle { get { Ensure(); return cardTitle; } }
        /// <summary>14 px bold brand wordmark.</summary>
        public static GUIStyle Brand { get { Ensure(); return brand; } }
        /// <summary>9 px bold centred chip text.</summary>
        public static GUIStyle Chip { get { Ensure(); return chip; } }
        /// <summary>11 px bold centred button caption.</summary>
        public static GUIStyle ButtonLabel { get { Ensure(); return buttonLabel; } }
        /// <summary>8 px centred footer text.</summary>
        public static GUIStyle Version { get { Ensure(); return version; } }
        /// <summary>9 px muted caption / status text.</summary>
        public static GUIStyle Caption { get { Ensure(); return caption; } }
        /// <summary>11 px muted body text.</summary>
        public static GUIStyle Body { get { Ensure(); return body; } }
        /// <summary>9 px bold accent overline (category names, column hints).</summary>
        public static GUIStyle Overline { get { Ensure(); return overline; } }
        /// <summary>11 px bold sidebar / list-title style (button based).</summary>
        public static GUIStyle Sidebar { get { Ensure(); return sidebar; } }
        public static GUIStyle Expiry { get { Ensure(); return expiry; } }
        public static GUIStyle TextField { get { Ensure(); return textField; } }
        public static GUIStyle Slider { get { Ensure(); return slider; } }
        public static GUIStyle SliderThumb { get { Ensure(); return sliderThumbStyle; } }
        public static GUIStyle ListName { get { Ensure(); return listName; } }
        public static GUIStyle ListDetail { get { Ensure(); return listDetail; } }
        public static GUIStyle ListHint { get { Ensure(); return listHint; } }
        public static GUIStyle SearchHint { get { Ensure(); return searchHint; } }
        public static GUIStyle SearchCount { get { Ensure(); return searchCount; } }
        public static GUIStyle WatermarkBadge { get { Ensure(); return watermarkBadge; } }
        public static GUIStyle WatermarkBrand { get { Ensure(); return watermarkBrand; } }
        public static GUIStyle WatermarkProduct { get { Ensure(); return watermarkProduct; } }
        public static GUIStyle VerticalScrollbar { get { Ensure(); return vScrollbar; } }
        public static GUIStyle VerticalScrollbarThumb { get { Ensure(); return vScrollbarThumb; } }
        public static GUIStyle HorizontalScrollbar { get { Ensure(); return hScrollbar; } }
        public static GUIStyle HorizontalScrollbarThumb { get { Ensure(); return hScrollbarThumb; } }

        /// <summary>Builds the theme once. Must be called from OnGUI (GUI.skin is required).</summary>
        public static void Ensure()
        {
            if (initialized)
                return;

            ReleaseTextures();
            Build();
            initialized = true;
        }

        /// <summary>Releases every owned texture and drops all styles. Safe to call repeatedly.</summary>
        public static void Release()
        {
            ReleaseTextures();
            IWIcons.Release();
            IWUi.ClearCache();

            window = pageTitle = cardTitle = brand = chip = buttonLabel = version = null;
            caption = body = overline = sidebar = expiry = textField = slider = sliderThumbStyle = null;
            listName = listDetail = listHint = searchHint = searchCount = null;
            watermarkBadge = watermarkBrand = watermarkProduct = null;
            vScrollbar = vScrollbarThumb = hScrollbar = hScrollbarThumb = null;
            initialized = false;
        }

        private static void ReleaseTextures()
        {
            IWTextures.Release(ref windowSurface);
            IWTextures.Release(ref panel);
            IWTextures.Release(ref panelHover);
            IWTextures.Release(ref field);
            IWTextures.Release(ref fieldFocus);
            IWTextures.Release(ref button);
            IWTextures.Release(ref buttonHover);
            IWTextures.Release(ref buttonActive);
            IWTextures.Release(ref toggle);
            IWTextures.Release(ref toggleOn);
            IWTextures.Release(ref switchTrackOff);
            IWTextures.Release(ref switchTrackOn);
            IWTextures.Release(ref switchThumb);
            IWTextures.Release(ref sliderTrack);
            IWTextures.Release(ref sliderThumb);
            IWTextures.Release(ref sliderThumbHover);
            IWTextures.Release(ref sliderThumbActive);
            IWTextures.Release(ref status);
            IWTextures.Release(ref brandTile);
            IWTextures.Release(ref underlay);
            IWTextures.Release(ref scrollTrack);
            IWTextures.Release(ref scrollThumb);
            IWTextures.Release(ref scrollThumbHover);
        }

        private static void Build()
        {
            // ---- textures ---------------------------------------------------------
            windowSurface = IWTextures.RoundedRect(256, 256, 0, IWTheme.WindowFill, IWTheme.WindowEdge);
            panel = IWTextures.RoundedRect(128, 128, 16, IWTheme.PanelFill, IWTheme.PanelEdge);
            panelHover = IWTextures.RoundedRect(128, 128, 16, IWTheme.PanelHoverFill, IWTheme.PanelEdge);
            field = IWTextures.RoundedRect(128, 64, 12, IWTheme.FieldFill, IWTheme.FieldFill);
            fieldFocus = IWTextures.RoundedRect(128, 64, 12, IWTheme.FieldFocusFill, IWTheme.FieldFocusFill);
            button = IWTextures.RoundedRect(128, 64, 12, IWTheme.ButtonFill, IWTheme.ButtonFill);
            buttonHover = IWTextures.RoundedRect(128, 64, 12, IWTheme.ButtonHoverFill, IWTheme.ButtonHoverFill);
            buttonActive = IWTextures.RoundedRect(128, 64, 12, IWTheme.ButtonActiveFill, IWTheme.ButtonActiveFill);
            toggle = IWTextures.RoundedRect(128, 64, 14, IWTheme.ToggleFill, IWTheme.ToggleFill);
            toggleOn = IWTextures.RoundedRect(128, 64, 14, IWTheme.ToggleOnFill, IWTheme.ToggleOnFill);

            // High-resolution, mip-mapped pill textures keep the switch smooth when IMGUI
            // draws it at a much smaller on-screen size.
            switchTrackOff = IWTextures.RoundedRect(256, 128, 64, IWTheme.SwitchOff, IWTheme.SwitchOff);
            switchTrackOn = IWTextures.RoundedRect(256, 128, 64, IWTheme.SwitchOn, IWTheme.SwitchOn);
            switchThumb = IWTextures.RoundedRect(128, 128, 64, IWTheme.SwitchKnob, IWTheme.SwitchKnob);

            sliderTrack = IWTextures.RoundedRect(256, 32, 16, IWTheme.SliderTrackFill, IWTheme.SliderTrackEdge);
            sliderThumb = IWTextures.SliderThumb(IWTheme.Accent, 0f);
            sliderThumbHover = IWTextures.SliderThumb(IWTheme.AccentGlow, 0.35f);
            sliderThumbActive = IWTextures.SliderThumb(IWTheme.AccentPressed, 0.75f);

            status = IWTextures.RoundedRect(128, 64, 14, IWTheme.StatusFill, IWTheme.StatusFill);
            brandTile = IWTextures.RoundedRect(48, 48, 8, IWTheme.BrandTileFill, IWTheme.BrandTileEdge);

            scrollTrack = IWTextures.ScrollbarPill(IWTheme.ScrollTrack, 8, 8, 4);
            scrollThumb = IWTextures.ScrollbarPill(IWTheme.ScrollThumb, 8, 8, 4);
            scrollThumbHover = IWTextures.ScrollbarPill(IWTheme.ScrollThumbHover, 8, 8, 4);

            // ---- window -----------------------------------------------------------
            window = new GUIStyle(GUI.skin.window);
            window.border = new RectOffset(8, 8, 8, 8);
            window.padding = new RectOffset(0, 0, 0, 0);
            window.margin = new RectOffset(0, 0, 0, 0);
            window.fontSize = 13;
            window.fontStyle = FontStyle.Bold;
            ClearBackgrounds(window);
            window.normal.textColor = IWTheme.TextHeader;
            window.onNormal.textColor = IWTheme.TextHeader;
            if (IWTheme.UseFocusedWindowUnderlay)
            {
                underlay = IWTextures.InsetRoundedSquare(48, 8, IWTheme.UnderlayFill, IWTheme.AccentDim, 1);
                window.onNormal.background = underlay;
            }

            // ---- text -------------------------------------------------------------
            pageTitle = new GUIStyle(GUI.skin.label);
            pageTitle.fontSize = 16;
            pageTitle.fontStyle = FontStyle.Bold;
            pageTitle.padding = new RectOffset(0, 0, 0, 2);
            pageTitle.normal.textColor = IWTheme.TextHeader;

            cardTitle = new GUIStyle(GUI.skin.label);
            cardTitle.fontSize = 11;
            cardTitle.fontStyle = FontStyle.Bold;
            cardTitle.normal.textColor = IWTheme.Accent;

            brand = MakeLabel(14, FontStyle.Bold, TextAnchor.MiddleLeft, IWTheme.TextHeader);
            chip = MakeLabel(9, FontStyle.Bold, TextAnchor.MiddleCenter, IWTheme.TextMuted);
            version = MakeLabel(8, FontStyle.Normal, TextAnchor.MiddleCenter, IWTheme.TextMuted);
            caption = MakeLabel(9, FontStyle.Normal, TextAnchor.MiddleLeft, IWTheme.TextMuted);
            body = MakeLabel(11, FontStyle.Normal, TextAnchor.MiddleLeft, IWTheme.TextMuted);
            overline = MakeLabel(9, FontStyle.Bold, TextAnchor.MiddleLeft, IWTheme.Accent);

            buttonLabel = MakeLabel(11, FontStyle.Bold, TextAnchor.MiddleCenter, IWTheme.TextHeader);
            buttonLabel.padding = new RectOffset(8, 8, 0, 0);
            buttonLabel.wordWrap = false;
            buttonLabel.clipping = TextClipping.Clip;

            expiry = MakeLabel(9, FontStyle.Normal, TextAnchor.MiddleRight, IWTheme.ExpiryText);
            expiry.wordWrap = false;
            expiry.clipping = TextClipping.Clip;

            sidebar = new GUIStyle(GUI.skin.button);
            sidebar.alignment = TextAnchor.MiddleLeft;
            sidebar.fontSize = 11;
            sidebar.fontStyle = FontStyle.Bold;
            sidebar.padding = new RectOffset(0, 6, 0, 0);
            sidebar.margin = new RectOffset(0, 0, 0, 0);
            sidebar.fixedHeight = 25f;
            ClearBackgrounds(sidebar);
            sidebar.normal.textColor = IWTheme.TextMuted;
            sidebar.hover.textColor = IWTheme.TextHeader;
            sidebar.active.textColor = IWTheme.TextHeader;
            sidebar.focused.textColor = IWTheme.TextHeader;

            listName = new GUIStyle(body);
            listName.alignment = TextAnchor.MiddleLeft;
            listName.wordWrap = false;
            listName.clipping = TextClipping.Clip;

            listDetail = new GUIStyle(caption);
            listDetail.alignment = TextAnchor.MiddleRight;
            listDetail.wordWrap = false;
            listDetail.clipping = TextClipping.Clip;

            listHint = new GUIStyle(listDetail);
            listHint.alignment = TextAnchor.MiddleCenter;

            searchHint = new GUIStyle(caption);
            searchHint.alignment = TextAnchor.MiddleLeft;
            searchHint.clipping = TextClipping.Clip;
            searchHint.wordWrap = false;

            searchCount = new GUIStyle(caption);
            searchCount.alignment = TextAnchor.MiddleRight;
            searchCount.wordWrap = false;

            watermarkBadge = MakeLabel(7, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            watermarkBrand = MakeLabel(9, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
            watermarkProduct = MakeLabel(8, FontStyle.Normal, TextAnchor.MiddleLeft, Color.white);

            // ---- text field -------------------------------------------------------
            textField = new GUIStyle(GUI.skin.textField);
            textField.alignment = TextAnchor.MiddleLeft;
            textField.fontSize = 11;
            textField.padding = new RectOffset(9, 9, 2, 2);
            textField.margin = new RectOffset(0, 0, 0, 0);
            textField.normal.background = field;
            textField.hover.background = fieldFocus;
            textField.focused.background = fieldFocus;
            textField.active.background = fieldFocus;
            textField.normal.textColor = IWTheme.TextHeader;
            textField.hover.textColor = IWTheme.TextHeader;
            textField.focused.textColor = IWTheme.TextHeader;
            textField.active.textColor = IWTheme.TextHeader;

            // ---- slider -----------------------------------------------------------
            slider = new GUIStyle(GUI.skin.horizontalSlider);
            slider.fixedHeight = 8f;
            slider.margin = new RectOffset(0, 0, 0, 0);
            slider.padding = new RectOffset(0, 0, 0, 0);
            slider.normal.background = sliderTrack;
            slider.hover.background = sliderTrack;
            slider.active.background = sliderTrack;
            slider.focused.background = sliderTrack;

            // Slightly larger than a plain dot so the rim and highlight survive downsampling.
            sliderThumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb);
            sliderThumbStyle.fixedWidth = 18f;
            sliderThumbStyle.fixedHeight = 18f;
            sliderThumbStyle.margin = new RectOffset(0, 0, -5, 0);
            sliderThumbStyle.padding = new RectOffset(0, 0, 0, 0);
            sliderThumbStyle.stretchWidth = false;
            sliderThumbStyle.stretchHeight = false;
            sliderThumbStyle.normal.background = sliderThumb;
            sliderThumbStyle.hover.background = sliderThumbHover;
            sliderThumbStyle.active.background = sliderThumbActive;
            sliderThumbStyle.focused.background = sliderThumbHover;

            // ---- scrollbars (5 px pill) -------------------------------------------
            vScrollbar = new GUIStyle(GUI.skin.verticalScrollbar);
            vScrollbar.fixedWidth = 5f;
            vScrollbar.margin = new RectOffset(2, 2, 0, 0);
            vScrollbar.padding = new RectOffset(0, 0, 0, 0);
            SetAllBackgrounds(vScrollbar, scrollTrack, scrollTrack, scrollTrack, scrollTrack);

            vScrollbarThumb = new GUIStyle(GUI.skin.verticalScrollbarThumb);
            vScrollbarThumb.fixedWidth = 5f;
            vScrollbarThumb.margin = new RectOffset(0, 0, 0, 0);
            vScrollbarThumb.padding = new RectOffset(0, 0, 0, 0);
            SetAllBackgrounds(vScrollbarThumb, scrollThumb, scrollThumbHover, scrollThumbHover, scrollThumbHover);

            hScrollbar = new GUIStyle(GUI.skin.horizontalScrollbar);
            hScrollbar.fixedHeight = 5f;
            hScrollbar.margin = new RectOffset(0, 0, 2, 2);
            hScrollbar.padding = new RectOffset(0, 0, 0, 0);
            SetAllBackgrounds(hScrollbar, scrollTrack, scrollTrack, scrollTrack, scrollTrack);

            hScrollbarThumb = new GUIStyle(GUI.skin.horizontalScrollbarThumb);
            hScrollbarThumb.fixedHeight = 5f;
            hScrollbarThumb.margin = new RectOffset(0, 0, 0, 0);
            hScrollbarThumb.padding = new RectOffset(0, 0, 0, 0);
            SetAllBackgrounds(hScrollbarThumb, scrollThumb, scrollThumbHover, scrollThumbHover, scrollThumbHover);
        }

        private static GUIStyle MakeLabel(int fontSize, FontStyle fontStyle, TextAnchor alignment, Color textColor)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.alignment = alignment;
            style.fontSize = fontSize;
            style.fontStyle = fontStyle;
            style.padding = new RectOffset(0, 0, 0, 0);
            style.margin = new RectOffset(0, 0, 0, 0);
            style.normal.textColor = textColor;
            return style;
        }

        private static void SetAllBackgrounds(GUIStyle style, Texture2D normal, Texture2D hover, Texture2D active, Texture2D focused)
        {
            style.normal.background = normal;
            style.hover.background = hover;
            style.active.background = active;
            style.focused.background = focused;
        }

        private static void ClearBackgrounds(GUIStyle style)
        {
            style.normal.background = null;
            style.hover.background = null;
            style.active.background = null;
            style.focused.background = null;
            style.onNormal.background = null;
            style.onHover.background = null;
            style.onActive.background = null;
            style.onFocused.background = null;
        }
    }

    // =================================================================================
    //  VECTOR ICONS
    // =================================================================================

    public enum IWIconKind
    {
        Self = 0,
        Players = 1,
        Visual = 2,
        World = 3,
        Misc = 4,
        Tools = 5,
        Search = 6
    }

    /// <summary>
    /// Detailed anti-aliased duotone icons rasterised from signed-distance primitives.
    /// Design grid 24x24, stroke 1.85, soft fill at 17 % alpha. Textures are white so they
    /// can be tinted with GUI.color.
    /// </summary>
    public static class IWIcons
    {
        private const float W = 1.85f;
        private const float FillAlpha = 0.17f;
        private const int CacheSize = 64;

        private static Texture2D[] cache;

        /// <summary>Returns a cached 64 px texture for the icon.</summary>
        public static Texture2D Get(IWIconKind kind)
        {
            int index = (int)kind;
            int count = (int)IWIconKind.Search + 1;
            if (cache == null || cache.Length < count)
                Array.Resize(ref cache, count);

            if (index < 0 || index >= cache.Length)
                index = (int)IWIconKind.Misc;

            if (cache[index] == null)
                cache[index] = Create(index, CacheSize);

            return cache[index];
        }

        /// <summary>Draws a tinted icon (Repaint only).</summary>
        public static void Draw(Rect rect, IWIconKind kind, Color color)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint)
                return;

            Color previous = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * previous.a);
            GUI.DrawTexture(rect, Get(kind), ScaleMode.ScaleToFit, true);
            GUI.color = previous;
        }

        public static void Release()
        {
            if (cache == null)
                return;

            for (int i = 0; i < cache.Length; i++)
                IWTextures.Release(ref cache[i]);

            cache = null;
        }

        public static Texture2D Create(IWIconKind kind, int size)
        {
            return Create((int)kind, size);
        }

        public static Texture2D Create(int kind, int size)
        {
            size = Mathf.Clamp(size, 16, 256);

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.filterMode = FilterMode.Trilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.anisoLevel = 1;

            float s = size / 24f;
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                // GUI space is top-down, texture space is bottom-up.
                int row = size - 1 - y;
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);
                    float stroke;
                    float fill;
                    Evaluate(kind, p, out stroke, out fill);

                    float a = Mathf.Max(Coverage(stroke * s), Coverage(fill * s) * FillAlpha);
                    pixels[row * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        private static float Coverage(float distancePx)
        {
            return Mathf.Clamp01(0.5f - distancePx);
        }

        // ---------------- primitives (signed distance, negative = inside) ----------

        private static float Circle(Vector2 p, float cx, float cy, float r)
        {
            return (p - new Vector2(cx, cy)).magnitude - r;
        }

        private static float Ring(Vector2 p, float cx, float cy, float r, float w)
        {
            return Mathf.Abs(Circle(p, cx, cy, r)) - w * 0.5f;
        }

        private static float Segment(Vector2 p, float ax, float ay, float bx, float by)
        {
            Vector2 a = new Vector2(ax, ay);
            Vector2 ba = new Vector2(bx, by) - a;
            Vector2 pa = p - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static float Line(Vector2 p, float ax, float ay, float bx, float by, float w)
        {
            return Segment(p, ax, ay, bx, by) - w * 0.5f;
        }

        private static float Box(Vector2 p, float cx, float cy, float hx, float hy, float radius)
        {
            float qx = Mathf.Abs(p.x - cx) - hx + radius;
            float qy = Mathf.Abs(p.y - cy) - hy + radius;
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        private static float Ellipse(Vector2 p, float cx, float cy, float rx, float ry)
        {
            float k = new Vector2((p.x - cx) / rx, (p.y - cy) / ry).magnitude;
            return (k - 1f) * Mathf.Min(rx, ry);
        }

        private static Vector2 Rotate(Vector2 p, Vector2 c, float radians)
        {
            float cs = Mathf.Cos(radians);
            float sn = Mathf.Sin(radians);
            Vector2 d = p - c;
            return c + new Vector2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);
        }

        private static float Outline(float d, float w)
        {
            return Mathf.Abs(d) - w * 0.5f;
        }

        private static float Sub(float a, float b)
        {
            return Mathf.Max(a, -b);
        }

        // ---------------- icon definitions -----------------------------------------

        private static void Evaluate(int kind, Vector2 p, out float stroke, out float fill)
        {
            switch (kind)
            {
                case (int)IWIconKind.Self:
                {
                    // User with verified badge.
                    float headFill = Circle(p, 12f, 7.4f, 3.7f);
                    float bodyFill = Mathf.Max(Box(p, 12f, 20.6f, 6.6f, 5f, 4.2f), p.y - 20.7f);
                    float user = Mathf.Min(
                        Outline(headFill, W),
                        Mathf.Max(Outline(Box(p, 12f, 20.6f, 6.6f, 5f, 4.2f), W), p.y - 20.7f));
                    float badgeCut = Circle(p, 18.3f, 18.3f, 4.5f);
                    user = Sub(user, badgeCut);
                    float check = Mathf.Min(
                        Line(p, 16.7f, 18.4f, 17.8f, 19.5f, 1.25f),
                        Line(p, 17.8f, 19.5f, 20.0f, 17.2f, 1.25f));
                    float badge = Sub(Circle(p, 18.3f, 18.3f, 3.5f), check);
                    stroke = Mathf.Min(user, badge);
                    fill = Sub(Mathf.Min(headFill, bodyFill), badgeCut);
                    return;
                }

                case (int)IWIconKind.Players:
                {
                    // Group: front user + partially hidden back user.
                    float headFill = Circle(p, 9f, 7.4f, 3.7f);
                    float bodyBox = Box(p, 9f, 20.6f, 6.4f, 5f, 4.2f);
                    float front = Mathf.Min(Outline(headFill, W), Mathf.Max(Outline(bodyBox, W), p.y - 20.7f));
                    float backHead = Mathf.Max(Ring(p, 16f, 7.4f, 3.7f, W), 16.9f - p.x);
                    float backBody = Mathf.Max(
                        Mathf.Max(Outline(Box(p, 17.2f, 20.6f, 4.9f, 5f, 4f), W), p.y - 20.7f),
                        18.4f - p.x);
                    stroke = Mathf.Min(front, Mathf.Min(backHead, backBody));
                    fill = Mathf.Min(headFill, Mathf.Max(bodyBox, p.y - 20.7f));
                    return;
                }

                case (int)IWIconKind.Visual:
                {
                    // Scan frame + eye with iris highlight (ESP).
                    float frame = Outline(Box(p, 12f, 12f, 9f, 9f, 2.6f), W);
                    float cornerMask = Mathf.Max(5.2f - Mathf.Abs(p.x - 12f), 5.2f - Mathf.Abs(p.y - 12f));
                    float brackets = Mathf.Max(frame, cornerMask);
                    float lens = Mathf.Max(Circle(p, 12f, 15.4f, 6.9f), Circle(p, 12f, 8.6f, 6.9f));
                    float eye = Outline(lens, W);
                    float pupil = Sub(Circle(p, 12f, 12f, 2.3f), Circle(p, 12.9f, 11.1f, 0.85f));
                    stroke = Mathf.Min(brackets, Mathf.Min(eye, pupil));
                    fill = lens;
                    return;
                }

                case (int)IWIconKind.World:
                {
                    // Globe with meridian and latitude lines.
                    float globe = Circle(p, 12f, 12f, 9.3f);
                    float d = Outline(globe, W);
                    d = Mathf.Min(d, Mathf.Max(Outline(Ellipse(p, 12f, 12f, 3.9f, 9.3f), W * 0.9f), globe));
                    d = Mathf.Min(d, Line(p, 2.9f, 12f, 21.1f, 12f, W * 0.9f));
                    d = Mathf.Min(d, Line(p, 4.8f, 7.3f, 19.2f, 7.3f, W * 0.75f));
                    d = Mathf.Min(d, Line(p, 4.8f, 16.7f, 19.2f, 16.7f, W * 0.75f));
                    stroke = d;
                    fill = globe;
                    return;
                }

                case (int)IWIconKind.Tools:
                {
                    // Open-end wrench with hanging hole.
                    float shape = Mathf.Min(
                        Segment(p, 5.2f, 18.8f, 13.2f, 10.8f) - 2.0f,
                        Circle(p, 15.6f, 8.4f, 4.9f));
                    shape = Sub(shape, Segment(p, 15.6f, 8.4f, 21.5f, 2.5f) - 1.7f);
                    shape = Sub(shape, Circle(p, 6.3f, 17.7f, 0.8f));
                    stroke = Outline(shape, W);
                    fill = shape;
                    return;
                }

                case (int)IWIconKind.Search:
                {
                    // Magnifier: lens + handle.
                    float lensFill = Circle(p, 10.5f, 10.5f, 6.2f);
                    stroke = Mathf.Min(Outline(lensFill, W), Line(p, 15.2f, 15.2f, 20.2f, 20.2f, W * 1.25f));
                    fill = lensFill;
                    return;
                }

                default:
                {
                    // Settings gear: 8 rounded teeth + hub.
                    Vector2 c = new Vector2(12f, 12f);
                    float gear = Circle(p, 12f, 12f, 6.4f);
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = i * Mathf.PI * 0.25f;
                        Vector2 tc = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 8.0f;
                        Vector2 q = Rotate(p, tc, -ang);
                        gear = Mathf.Min(gear, Box(q, tc.x, tc.y, 1.7f, 1.5f, 0.6f));
                    }

                    float hub = Circle(p, 12f, 12f, 2.6f);
                    stroke = Mathf.Min(Outline(gear, W), Outline(hub, W));
                    fill = Sub(gear, hub);
                    return;
                }
            }
        }
    }

    // =================================================================================
    //  CONTROLS
    // =================================================================================

    /// <summary>
    /// Rect-based IMGUI controls of the Insightware design. Every method must be called from
    /// OnGUI. Controls draw on Repaint only and consume mouse input exactly like the original
    /// (buttons and toggles react on mouse-down).
    /// </summary>
    public static class IWUi
    {
        /// <summary>User-facing "Menu opacity" (0.55 .. 1). Panels follow it; default 0.96.</summary>
        public static float MenuOpacity = 0.96f;

        /// <summary>
        /// Alpha multiplier applied to everything drawn by this class. IWMenu drives it while
        /// the window fades in/out and during the tab transition; it is 1 at rest.
        /// </summary>
        public static float Fade = 1f;

        private struct ScrollSkin
        {
            public GUIStyle Vertical;
            public GUIStyle VerticalThumb;
            public GUIStyle Horizontal;
            public GUIStyle HorizontalThumb;
        }

        private static readonly Stack<ScrollSkin> scrollSkins = new Stack<ScrollSkin>();
        private static readonly Dictionary<long, GUIStyle> nineSliceStyles = new Dictionary<long, GUIStyle>();
        private static readonly Dictionary<string, float> buttonWidthCache = new Dictionary<string, float>(StringComparer.Ordinal);
        private static GUIStyle brandIconStyle;

        // ------------------------------------------------------------------------
        //  helpers
        // ------------------------------------------------------------------------

        private static Color Tint(float r, float g, float b, float a) { return new Color(r, g, b, a * Fade); }
        private static Color Tint(Color c) { return new Color(c.r, c.g, c.b, c.a * Fade); }
        private static Color Tint(Color c, float alpha) { return new Color(c.r, c.g, c.b, c.a * alpha * Fade); }
        private static Color White(float alpha) { return new Color(1f, 1f, 1f, alpha * Fade); }

        private static bool IsRepaint()
        {
            Event e = Event.current;
            return e != null && e.type == EventType.Repaint;
        }

        /// <summary>Solid colour rectangle (caller restores GUI.color).</summary>
        public static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
        }

        private static void Stretch(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null) return;
            GUI.color = color;
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
        }

        /// <summary>Releases caches that reference theme textures (called by IWStyles.Release).</summary>
        public static void ClearCache()
        {
            nineSliceStyles.Clear();
            buttonWidthCache.Clear();
            scrollSkins.Clear();
            brandIconStyle = null;
        }

        // ------------------------------------------------------------------------
        //  text
        // ------------------------------------------------------------------------

        /// <summary>Muted 11 px body label.</summary>
        public static void Label(Rect rect, string text)
        {
            Label(rect, text, IWStyles.Body, Color.white);
        }

        /// <summary>Muted 9 px caption / status label.</summary>
        public static void Caption(Rect rect, string text)
        {
            Label(rect, text, IWStyles.Caption, Color.white);
        }

        /// <summary>Label with an explicit style and a GUI.color tint (multiplied with the style colour).</summary>
        public static void Label(Rect rect, string text, GUIStyle style, Color tint)
        {
            Color previous = GUI.color;
            GUI.color = Tint(tint);
            GUI.Label(rect, text ?? string.Empty, style);
            GUI.color = previous;
        }

        /// <summary>Uppercase 16 px title with a 9 px muted subtitle and a hairline (page header).</summary>
        public static void PageHeader(Rect area, string title, string subtitle)
        {
            Label(new Rect(area.x, area.y, area.width - 10f, 24f), (title ?? string.Empty).ToUpperInvariant(), IWStyles.PageTitle, Color.white);
            Label(new Rect(area.x, area.y + 25f, area.width - 10f, 18f), subtitle, IWStyles.Body, Color.white);
            Divider(new Rect(area.x, area.y + 45f, area.width, 1f));
        }

        // ------------------------------------------------------------------------
        //  lines
        // ------------------------------------------------------------------------

        /// <summary>White hairline at 7.5 % alpha.</summary>
        public static void Divider(Rect rect)
        {
            Color previous = GUI.color;
            Fill(rect, Tint(1f, 1f, 1f, 0.075f));
            GUI.color = previous;
        }

        /// <summary>White hairline at 5.5 % alpha (inside cards).</summary>
        public static void CardDivider(Rect rect)
        {
            Color previous = GUI.color;
            Fill(rect, Tint(1f, 1f, 1f, 0.055f));
            GUI.color = previous;
        }

        /// <summary>Hairline across the page with a short accent bar in the centre.</summary>
        public static void SectionSeparator(Rect area, float y)
        {
            Divider(new Rect(area.x, y, area.width, 1f));
            Color previous = GUI.color;
            Fill(new Rect(area.x + area.width * 0.5f - 22f, y - 0.5f, 44f, 2f), Tint(IWTheme.Accent, 0.65f));
            GUI.color = previous;
        }

        /// <summary>Accent bar + bold accent text (inline section heading).</summary>
        public static void SectionLabel(Rect rect, string text)
        {
            Color previous = GUI.color;
            Fill(new Rect(rect.x, rect.y + 5f, 2f, rect.height - 10f), Tint(IWTheme.Accent));
            GUI.color = Tint(IWTheme.Accent);
            GUI.Label(new Rect(rect.x + 8f, rect.y, rect.width - 8f, rect.height), text ?? string.Empty, IWStyles.CardTitle);
            GUI.color = previous;
        }

        // ------------------------------------------------------------------------
        //  card
        // ------------------------------------------------------------------------

        /// <summary>
        /// Panel with a title, a short accent marker and a hover state: the outline and a faint
        /// accent wash fade in smoothly instead of switching to a bright border.
        /// </summary>
        public static void Card(Rect rect, string title)
        {
            if (!IsRepaint()) return;

            Event e = Event.current;
            Color previous = GUI.color;
            Color accent = IWTheme.Accent;
            bool hovered = rect.Contains(e.mousePosition);
            float hoverBlend = IWAnim.HoverProgress(rect, title, hovered, IWAnim.KindCardHover);
            float hoverEase = IWAnim.EaseOutCubic(hoverBlend);

            float panelAlpha = Mathf.Clamp01(MenuOpacity / 0.96f);
            Stretch(rect, IWStyles.Panel, White(panelAlpha));

            if (hoverBlend > 0.001f)
                Fill(rect, Tint(accent.r, accent.g, accent.b, 0.028f * hoverEase));

            Color border = new Color(
                Mathf.Lerp(1f, accent.r, hoverEase),
                Mathf.Lerp(1f, accent.g, hoverEase),
                Mathf.Lerp(1f, accent.b, hoverEase),
                Mathf.Lerp(0.06f, 0.13f, hoverEase) * Fade);
            GUI.color = border;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 1f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 1f, rect.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);

            // Title: accent style colour x TextHeader tint (matches the original).
            GUI.color = Tint(IWTheme.TextHeader);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 6f, rect.width - 24f, 20f), title ?? string.Empty, IWStyles.CardTitle);

            // A short blue marker creates hierarchy without outlining every control.
            Fill(new Rect(rect.x + 12f, rect.y + 28f, Mathf.Lerp(24f, 32f, hoverEase), 1.5f),
                 Tint(accent, Mathf.Lerp(0.52f, 0.70f, hoverEase)));

            GUI.color = previous;
        }

        /// <summary>Marker icon in the top-right corner of a card (26 px).</summary>
        public static void CardIcon(Rect card, Texture2D icon)
        {
            if (icon == null || !IsRepaint()) return;
            Color previous = GUI.color;
            GUI.color = White(1f);
            GUI.DrawTexture(new Rect(card.xMax - 12f - 26f, card.y + 3f, 26f, 26f), icon, ScaleMode.ScaleToFit, true);
            GUI.color = previous;
        }

        /// <summary>Splits a card into two inner columns with a hairline gutter divider.</summary>
        public static void CardColumns(Rect card, out Rect left, out Rect right)
        {
            const float padding = 12f;
            const float gutter = 26f;
            float columnWidth = (card.width - padding * 2f - gutter) * 0.5f;
            float top = card.y + IWLayout.CardHeaderHeight;
            float height = card.height - IWLayout.CardHeaderHeight - 8f;
            left = new Rect(card.x + padding, top, columnWidth, height);
            right = new Rect(card.x + padding + columnWidth + gutter, top, columnWidth, height);
            CardDivider(new Rect(card.x + padding + columnWidth + gutter * 0.5f, top + 2f, 1f, height - 4f));
        }

        /// <summary>Small caption above a column (LABELS / CHAMS ...).</summary>
        public static void ColumnTitle(Rect column, string text)
        {
            Caption(new Rect(column.x, column.y, column.width, 16f), text);
        }

        /// <summary>A control row inside a column; content starts 18 px under the column title.</summary>
        public static Rect ColumnRow(Rect column, float y, float height = 20f)
        {
            return new Rect(column.x, column.y + 18f + y, column.width, height);
        }

        // ------------------------------------------------------------------------
        //  buttons / toggle
        // ------------------------------------------------------------------------

        /// <summary>
        /// Action button. Reports the click on mouse-down. A disabled button is drawn greyed
        /// out, shows no hover/press feedback and never reports a click.
        /// </summary>
        public static bool Button(Rect rect, string label, Color accent, bool enabled = true)
        {
            Event e = Event.current;
            if (e == null) return false;

            if (!enabled)
            {
                if (e.type == EventType.Repaint)
                {
                    Color previous = GUI.color;
                    Stretch(rect, IWStyles.Button, White(0.38f));
                    Fill(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), Tint(0.50f, 0.52f, 0.57f, 0.45f));
                    GUI.color = Tint(0.62f, 0.64f, 0.69f, 0.55f);
                    GUI.Label(new Rect(rect.x + 8f, rect.y + 1f, rect.width - 16f, rect.height - 2f), label ?? string.Empty, IWStyles.ButtonLabel);
                    GUI.color = previous;
                }

                return false;
            }

            bool hover = rect.Contains(e.mousePosition);
            bool clicked = false;

            if (e.type == EventType.MouseDown && hover && e.button == 0)
            {
                e.Use();
                clicked = true;
                IWAnim.TriggerPress(rect, label, IWAnim.KindButtonPress);
            }

            if (e.type == EventType.Repaint)
            {
                Color previous = GUI.color;
                float hoverBlend = IWAnim.HoverProgress(rect, label, hover, IWAnim.KindButtonHover);
                float pressBlend = IWAnim.PressProgress(rect, label, IWAnim.KindButtonPress);

                Stretch(rect, IWStyles.Button, White(1f));

                if (hoverBlend > 0.001f)
                    Stretch(rect, IWStyles.ButtonHover, White(hoverBlend));

                if (pressBlend > 0.001f)
                    Stretch(rect, IWStyles.ButtonActive, White(pressBlend));

                float accentAlpha = Mathf.Clamp01(hoverBlend * 0.075f + pressBlend * 0.18f);
                if (accentAlpha > 0.001f)
                    Fill(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f), Tint(accent.r, accent.g, accent.b, accentAlpha));

                // Accent underline brightens with hover / press.
                Fill(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f),
                     Tint(accent.r, accent.g, accent.b, Mathf.Lerp(0.27f, 0.42f, Mathf.Max(hoverBlend, pressBlend * 0.6f))));

                GUI.color = White(1f);
                GUI.Label(new Rect(rect.x + 8f, rect.y + 1f, rect.width - 16f, rect.height - 2f), label ?? string.Empty, IWStyles.ButtonLabel);

                if (hoverBlend > 0.01f)
                    Fill(new Rect(rect.x + 5f, rect.y + 2f, rect.width - 10f, 1f), Tint(accent.r, accent.g, accent.b, hoverBlend * 0.035f));

                GUI.color = previous;
            }

            return clicked;
        }

        /// <summary>Convenience overload using the theme accent.</summary>
        public static bool Button(Rect rect, string label)
        {
            return Button(rect, label, IWTheme.Accent, true);
        }

        /// <summary>
        /// Row toggle with an animated pill switch (34x14). The whole row is clickable.
        /// Returns the new value.
        /// </summary>
        public static bool Toggle(Rect rect, string label, bool value)
        {
            Event e = Event.current;
            if (e == null) return value;

            bool hover = rect.Contains(e.mousePosition);
            if (e.type == EventType.MouseDown && hover && e.button == 0)
            {
                e.Use();
                value = !value;
            }

            if (e.type == EventType.Repaint)
            {
                Color previous = GUI.color;
                float hoverBlend = IWAnim.HoverProgress(rect, label, hover, IWAnim.KindToggleHover);
                float toggleBlend = IWAnim.ValueProgress(rect, label, value, IWAnim.KindToggleValue, 0.16f);

                Stretch(rect, IWStyles.Toggle, White(1f));

                if (hoverBlend > 0.001f)
                    Stretch(rect, IWStyles.PanelHover, White(hoverBlend * 0.38f));

                if (toggleBlend > 0.001f)
                    Stretch(rect, IWStyles.ToggleOn, White(toggleBlend));

                GUI.color = Tint(value ? IWTheme.TextHeader : Color.Lerp(IWTheme.TextMuted, IWTheme.TextHeader, hoverBlend));
                GUI.Label(new Rect(rect.x + 10f, rect.y, rect.width - 64f, rect.height), label ?? string.Empty, IWStyles.Body);

                // State and thumb travel are interpolated by IWAnim, independent of GUI events.
                Rect track = new Rect(rect.xMax - 43f, rect.y + rect.height * 0.5f - 7f, IWLayout.SwitchWidth, IWLayout.SwitchHeight);
                Stretch(track, IWStyles.SwitchTrackOff, White(1f));

                if (toggleBlend > 0.001f)
                    Stretch(track, IWStyles.SwitchTrackOn, White(toggleBlend));

                float knobX = Mathf.Lerp(track.x + 1f, track.xMax - 13f, toggleBlend);
                Stretch(new Rect(knobX, track.y + 1f, 12f, 12f), IWStyles.SwitchThumb, White(1f));

                GUI.color = previous;
            }

            return value;
        }

        // ------------------------------------------------------------------------
        //  sliders / fields
        // ------------------------------------------------------------------------

        /// <summary>
        /// Labelled slider row (height 22): 112 px label, track from x+108, 50 px value read-out.
        /// <paramref name="format"/> is a .NET numeric format, e.g. "0.00", "0m", "0%".
        /// </summary>
        public static float Slider(Rect row, string label, float value, float min, float max, string format = "0.00")
        {
            Label(new Rect(row.x, row.y, 112f, 22f), label);

            Color previous = GUI.color;
            GUI.color = White(1f);
            value = GUI.HorizontalSlider(new Rect(row.x + 108f, row.y + 6f, row.width - 162f, 12f), value, min, max, IWStyles.Slider, IWStyles.SliderThumb);
            GUI.color = previous;

            Caption(new Rect(row.xMax - 50f, row.y, 50f, 22f), value.ToString(format, IWTheme.NumberCulture));
            return value;
        }

        /// <summary>Integer variant of <see cref="Slider"/>.</summary>
        public static int SliderInt(Rect row, string label, int value, int min, int max)
        {
            Label(new Rect(row.x, row.y, 112f, 22f), label);

            Color previous = GUI.color;
            GUI.color = White(1f);
            float raw = GUI.HorizontalSlider(new Rect(row.x + 108f, row.y + 6f, row.width - 162f, 12f), value, min, max, IWStyles.Slider, IWStyles.SliderThumb);
            GUI.color = previous;

            value = Mathf.RoundToInt(raw);
            Caption(new Rect(row.xMax - 50f, row.y, 50f, 22f), value.ToString(IWTheme.NumberCulture));
            return value;
        }

        /// <summary>Single-line text field (the rect is trimmed by 1 px top and bottom).</summary>
        public static string TextField(Rect rect, string value)
        {
            Rect expanded = new Rect(rect.x, rect.y + 1f, rect.width, rect.height - 2f);
            Color previous = GUI.color;
            GUI.color = White(1f);
            string result = GUI.TextField(expanded, value ?? string.Empty, IWStyles.TextField);
            GUI.color = previous;
            return result;
        }

        /// <summary>
        /// [ search field ......... ][ 12 / 87 ][ icon / x ] - placeholder, live match counter
        /// (red when nothing matches) and a clear button that replaces the magnifier.
        /// </summary>
        public static string SearchField(Rect rect, string value, int shown, int total, string placeholder = "Search by name...")
        {
            value = value ?? string.Empty;

            const float iconW = 20f;
            const float countW = 54f;
            Rect fieldRect = new Rect(rect.x, rect.y, rect.width - countW - iconW - 4f, rect.height);
            Rect countRect = new Rect(fieldRect.xMax, rect.y, countW, rect.height);
            Rect iconRect = new Rect(countRect.xMax + 4f, rect.y, iconW, rect.height);

            Color prev = GUI.color;
            Event e = Event.current;
            bool hasText = value.Length > 0;

            // The clear button is drawn before the TextField so the field cannot swallow its click.
            if (hasText)
            {
                bool hover = e != null && iconRect.Contains(e.mousePosition);
                GUI.color = Tint(hover ? IWTheme.Negative : IWTheme.TextMuted);
                if (GUI.Button(iconRect, "\u00D7", IWStyles.SearchCount))
                {
                    GUIUtility.keyboardControl = 0;
                    GUI.color = prev;
                    return string.Empty;
                }
            }
            else if (e != null && e.type == EventType.Repaint)
            {
                GUI.color = Tint(IWTheme.TextMuted);
                Rect ic = new Rect(iconRect.x + 3f, iconRect.y + (iconRect.height - 14f) * 0.5f, 14f, 14f);
                GUI.DrawTexture(ic, IWIcons.Get(IWIconKind.Search), ScaleMode.ScaleToFit, true);
            }

            GUI.color = prev;
            string result = TextField(fieldRect, value) ?? string.Empty;

            if (result.Length == 0)
            {
                GUI.color = White(0.45f);
                GUI.Label(new Rect(fieldRect.x + 8f, fieldRect.y, fieldRect.width - 12f, fieldRect.height), placeholder ?? string.Empty, IWStyles.SearchHint);
            }

            if (hasText && shown == 0) GUI.color = Tint(IWTheme.Negative);
            else if (hasText) GUI.color = Tint(IWTheme.AccentGlow);
            else GUI.color = Tint(IWTheme.TextMuted);

            GUI.Label(countRect, hasText ? (shown + " / " + total) : total.ToString(), IWStyles.SearchCount);
            GUI.color = prev;
            return result;
        }

        // ------------------------------------------------------------------------
        //  status
        // ------------------------------------------------------------------------

        /// <summary>28 px status bar (pill background at 80 % alpha + caption text).</summary>
        public static void StatusBar(Rect area, float y, string text)
        {
            if (!IsRepaint()) return;

            Rect rect = new Rect(area.x, area.y + y, area.width, IWLayout.StatusHeight);
            Color previous = GUI.color;
            Stretch(rect, IWStyles.Status, White(0.80f));
            GUI.color = White(1f);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 3f, rect.width - 20f, 22f), text ?? string.Empty, IWStyles.Caption);
            GUI.color = previous;
        }

        /// <summary>Small pill with a centred 9 px label; muted = grey, otherwise accent.</summary>
        public static void StatusPill(Rect rect, string label, bool muted)
        {
            if (!IsRepaint()) return;

            Color previous = GUI.color;
            Stretch(rect, IWStyles.Status, White(0.72f));
            GUI.color = Tint(muted ? IWTheme.TextMuted : IWTheme.Accent);
            GUI.Label(rect, label ?? string.Empty, IWStyles.Chip);
            GUI.color = previous;
        }

        // ------------------------------------------------------------------------
        //  lists
        // ------------------------------------------------------------------------

        /// <summary>Inset list background with hairlines on the top and bottom edge.</summary>
        public static void ListWell(Rect rect)
        {
            if (!IsRepaint()) return;
            Color previous = GUI.color;
            Fill(rect, Tint(IWTheme.ListWell));
            GUI.color = previous;
            CardDivider(new Rect(rect.x, rect.y, rect.width, 1f));
            CardDivider(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f));
        }

        /// <summary>Selectable list row: hover wash, selected wash + 3 px accent bar. True on click.</summary>
        public static bool SelectableRow(Rect row, bool selected)
        {
            Event e = Event.current;
            if (e == null) return false;

            bool hover = row.Contains(e.mousePosition);
            bool clicked = false;

            if (e.type == EventType.MouseDown && e.button == 0 && hover)
            {
                e.Use();
                clicked = true;
                selected = true;
            }

            if (e.type == EventType.Repaint)
            {
                Color previous = GUI.color;
                Color accent = IWTheme.Accent;

                if (selected || hover)
                    Fill(row, Tint(accent.r, accent.g, accent.b, selected ? 0.20f : 0.08f));

                if (selected)
                    Fill(new Rect(row.x, row.y, 3f, row.height), Tint(accent.r, accent.g, accent.b, 0.95f));

                GUI.color = previous;
            }

            return clicked;
        }

        /// <summary>Flat dark row background (player-list style).</summary>
        public static void RowBackground(Rect row)
        {
            if (!IsRepaint()) return;
            Color previous = GUI.color;
            Fill(row, Tint(IWTheme.RowFill));
            GUI.color = previous;
        }

        /// <summary>Counter chip placed between "-1" and "+1" buttons.</summary>
        public static void CountBadge(Rect rect, string text)
        {
            if (!IsRepaint()) return;
            Color previous = GUI.color;
            Stretch(rect, IWStyles.Button, White(0.22f));
            GUI.color = Tint(IWTheme.TextHeader);
            GUI.Label(rect, text ?? string.Empty, IWStyles.ButtonLabel);
            GUI.color = previous;
        }

        /// <summary>Faint column header such as "CURRENT   -1   +1" (accent overline x muted tint at 62 %).</summary>
        public static void ColumnHint(Rect rect, string text)
        {
            Label(rect, text, IWStyles.Overline, new Color(IWTheme.TextMuted.r, IWTheme.TextMuted.g, IWTheme.TextMuted.b, 0.62f));
        }

        /// <summary>Button width that fits its caption (+18 px) clamped to [min, max]; cached.</summary>
        public static float MeasureButtonWidth(string label, float minWidth, float maxWidth)
        {
            if (string.IsNullOrEmpty(label)) return minWidth;

            float cached;
            if (buttonWidthCache.TryGetValue(label, out cached)) return cached;

            float measured = IWStyles.ButtonLabel.CalcSize(new GUIContent(label)).x + 18f;
            float width = Mathf.Clamp(measured, minWidth, maxWidth);

            // Prevent unbounded growth if labels are generated dynamically.
            if (buttonWidthCache.Count >= 512) buttonWidthCache.Clear();
            buttonWidthCache[label] = width;
            return width;
        }

        // ------------------------------------------------------------------------
        //  sidebar
        // ------------------------------------------------------------------------

        /// <summary>Sidebar category: accent icon, bold overline and a trailing hairline.</summary>
        public static void SidebarCategory(Rect rect, string category, IWIconKind? icon)
        {
            if (!IsRepaint()) return;

            Color previous = GUI.color;
            Color accent = IWTheme.Accent;

            if (icon.HasValue)
            {
                GUI.color = Tint(accent.r, accent.g, accent.b, 0.88f);
                GUI.DrawTexture(new Rect(rect.x, rect.y - 1f, 15f, 15f), IWIcons.Get(icon.Value), ScaleMode.ScaleToFit, true);
            }

            // Overline accent colour x TextHeader (82 %) tint, as in the original.
            GUI.color = Tint(IWTheme.TextHeader.r, IWTheme.TextHeader.g, IWTheme.TextHeader.b, 0.82f);
            GUI.Label(new Rect(rect.x + 22f, rect.y, 74f, rect.height), category ?? string.Empty, IWStyles.Overline);
            GUI.color = previous;

            Divider(new Rect(rect.x + 100f, rect.y + 7f, rect.width - 100f, 1f));
        }

        /// <summary>
        /// Sidebar tab: eased hover / selection wash, pulsing 1 -> 3 px accent rail with a soft
        /// halo. Reports a click on mouse-down.
        /// </summary>
        public static bool SidebarTab(Rect rect, string label, bool selected)
        {
            Event e = Event.current;
            if (e == null) return false;

            bool hover = rect.Contains(e.mousePosition);
            bool clicked = false;

            if (e.type == EventType.MouseDown && hover && e.button == 0)
            {
                e.Use();
                clicked = true;
            }

            if (e.type == EventType.Repaint)
            {
                Color previous = GUI.color;
                Color accent = IWTheme.Accent;

                float hoverBlend = IWAnim.HoverProgress(rect, label, hover, IWAnim.KindSidebarHover);
                float selectionBlend = IWAnim.ValueProgress(rect, label, selected, IWAnim.KindSidebarSelection, 0.15f);
                float hoverEase = IWAnim.EaseOutCubic(hoverBlend);

                if (hoverBlend > 0.002f || selectionBlend > 0.002f)
                {
                    Stretch(rect, IWStyles.PanelHover, Tint(
                        0.10f + 0.04f * selectionBlend,
                        0.15f + 0.02f * selectionBlend,
                        0.22f + 0.02f * selectionBlend,
                        Mathf.Max(0.30f * hoverEase, 0.88f * selectionBlend)));
                }

                float railPulse = selectionBlend > 0.01f ? (0.82f + 0.18f * IWAnim.Pulse01(Time.unscaledTime, 2.8f)) : 1f;

                GUI.color = selectionBlend > 0.01f
                    ? Tint(accent.r, accent.g, accent.b, Mathf.Lerp(0.40f, railPulse, selectionBlend))
                    : Tint(Color.Lerp(IWTheme.TextMuted, IWTheme.TextHeader, hoverEase));
                GUI.DrawTexture(new Rect(rect.x, rect.y + 6f, Mathf.Lerp(1f, 3f, selectionBlend), rect.height - 12f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);

                if (selectionBlend > 0.002f)
                {
                    GUI.color = Tint(accent.r, accent.g, accent.b, selectionBlend * (0.055f + railPulse * 0.025f));
                    GUI.DrawTexture(new Rect(rect.x - 1f, rect.y + 3f, 7f, rect.height - 6f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
                }

                GUI.color = Tint(selected ? IWTheme.TextHeader : Color.Lerp(IWTheme.TextMuted, IWTheme.TextHeader, hoverEase));
                GUI.Label(new Rect(rect.x + 12f, rect.y, rect.width - 16f, rect.height), label ?? string.Empty, IWStyles.Sidebar);
                GUI.color = previous;
            }

            return clicked;
        }

        // ------------------------------------------------------------------------
        //  brand tile
        // ------------------------------------------------------------------------

        /// <summary>Rounded product tile with a bold monogram (e.g. "IW").</summary>
        public static void BrandIcon(Rect rect, string text, Color? textColor = null)
        {
            if (!IsRepaint()) return;

            if (brandIconStyle == null)
            {
                brandIconStyle = new GUIStyle(GUI.skin.label);
                brandIconStyle.alignment = TextAnchor.MiddleCenter;
                brandIconStyle.fontSize = 12;
                brandIconStyle.fontStyle = FontStyle.Bold;
                brandIconStyle.padding = new RectOffset(0, 0, 0, 0);
                brandIconStyle.margin = new RectOffset(0, 0, 0, 0);
            }

            brandIconStyle.normal.textColor = textColor ?? new Color(0.76f, 0.84f, 0.98f, 0.96f);

            Color previous = GUI.color;
            GUI.color = White(1f);
            DrawNineSlice(rect, IWStyles.BrandTile, 9);
            GUI.Label(rect, text ?? string.Empty, brandIconStyle);
            GUI.color = previous;
        }

        /// <summary>
        /// Draws a rounded texture without stretching its corners. The style is cached, so this
        /// does not allocate per frame. Call <see cref="ClearCache"/> before destroying the texture.
        /// </summary>
        public static void DrawNineSlice(Rect rect, Texture2D texture, int border = 8)
        {
            if (texture == null || rect.width <= 0f || rect.height <= 0f) return;

            int cap = Mathf.Clamp(border, 0, Mathf.Min(texture.width, texture.height) / 2);
            long key = ((long)texture.GetInstanceID() << 16) ^ (long)cap;

            GUIStyle style;
            if (!nineSliceStyles.TryGetValue(key, out style) || style == null)
            {
                style = new GUIStyle(GUIStyle.none);
                style.border = new RectOffset(cap, cap, cap, cap);
                style.padding = new RectOffset(0, 0, 0, 0);
                style.margin = new RectOffset(0, 0, 0, 0);
                style.stretchWidth = true;
                style.stretchHeight = true;
                style.normal.background = texture;
                style.hover.background = texture;
                style.active.background = texture;
                style.focused.background = texture;
                style.onNormal.background = texture;
                style.onHover.background = texture;
                style.onActive.background = texture;
                style.onFocused.background = texture;
                nineSliceStyles[key] = style;
            }

            style.Draw(rect, GUIContent.none, false, false, false, false);
        }

        // ------------------------------------------------------------------------
        //  scroll views (custom 5 px pill scrollbars)
        // ------------------------------------------------------------------------

        /// <summary>
        /// GUI.BeginScrollView with the themed scrollbars. The skin is swapped for the duration
        /// of the scroll view and restored in <see cref="EndScroll"/>, so pairs may be nested.
        /// </summary>
        public static Vector2 BeginScroll(Rect position, Vector2 scroll, Rect viewRect, bool alwaysShowHorizontal, bool alwaysShowVertical)
        {
            IWStyles.Ensure();

            GUISkin skin = GUI.skin;
            ScrollSkin saved = new ScrollSkin();
            saved.Vertical = skin.verticalScrollbar;
            saved.VerticalThumb = skin.verticalScrollbarThumb;
            saved.Horizontal = skin.horizontalScrollbar;
            saved.HorizontalThumb = skin.horizontalScrollbarThumb;
            scrollSkins.Push(saved);

            skin.verticalScrollbar = IWStyles.VerticalScrollbar;
            skin.verticalScrollbarThumb = IWStyles.VerticalScrollbarThumb;
            skin.horizontalScrollbar = IWStyles.HorizontalScrollbar;
            skin.horizontalScrollbarThumb = IWStyles.HorizontalScrollbarThumb;

            return GUI.BeginScrollView(position, scroll, viewRect, alwaysShowHorizontal, alwaysShowVertical);
        }

        /// <summary>Vertical-only convenience overload.</summary>
        public static Vector2 BeginScroll(Rect position, Vector2 scroll, Rect viewRect, bool alwaysShowVertical)
        {
            return BeginScroll(position, scroll, viewRect, false, alwaysShowVertical);
        }

        public static void EndScroll()
        {
            GUI.EndScrollView();

            if (scrollSkins.Count == 0) return;

            ScrollSkin saved = scrollSkins.Pop();
            GUISkin skin = GUI.skin;
            skin.verticalScrollbar = saved.Vertical;
            skin.verticalScrollbarThumb = saved.VerticalThumb;
            skin.horizontalScrollbar = saved.Horizontal;
            skin.horizontalScrollbarThumb = saved.HorizontalThumb;
        }
    }

    // =================================================================================
    //  WINDOW
    // =================================================================================

    /// <summary>One sidebar entry and its page.</summary>
    public sealed class IWTab
    {
        public int Id;
        public string Category;
        public string Title;
        /// <summary>Returns the page height for a given page width.</summary>
        public Func<float, float> ContentHeight;
        /// <summary>Draws the page. The Rect is in local (group) coordinates starting at 0,0.</summary>
        public Action<Rect> Draw;
    }

    /// <summary>
    /// The complete Insightware window: animated open/close, branded header with optional chip,
    /// categorised sidebar, themed scrolling page with the tab transition, drag area and cursor
    /// handling. Host it from a MonoBehaviour: call Update() from Update and OnGUI() from OnGUI.
    /// </summary>
    public sealed class IWMenu : IDisposable
    {
        /// <summary>Closing fade time in seconds (the opening uses the slower IWAnim spring).</summary>
        public const float CloseDuration = 0.12f;

        // ---- branding -------------------------------------------------------------
        public string BrandTitle = "INSIGHTWARE";
        public string BrandSubtitle = "R.E.P.O.";
        public string BadgeText = "IW";
        public string FooterText = "INSIGHTWARE  \u2022  v1.0.0";
        /// <summary>Optional right-aligned header chip (e.g. licence info). Return null/empty to hide it.</summary>
        public Func<string> HeaderChip;

        // ---- behaviour ------------------------------------------------------------
        public int WindowId = 4711;
        public KeyCode ToggleKey = KeyCode.Insert;
        /// <summary>Set false when the project uses the new Input System (call Toggle() yourself).</summary>
        public bool HandleToggleKey = true;
        public bool ManageCursor = true;
        /// <summary>
        /// true: page content fades with the window. false: reproduces the original, where only the
        /// surface and header faded while the page appeared immediately.
        /// </summary>
        public bool FadeContent = true;
        /// <summary>Optional gate (e.g. licence check) evaluated before opening.</summary>
        public Func<bool> CanOpen;
        public Rect WindowRect = new Rect(220f, 95f, IWLayout.DefaultWindowWidth, IWLayout.DefaultWindowHeight);

        /// <summary>Category name (case-insensitive) to sidebar icon. Unknown categories get no icon.</summary>
        public readonly Dictionary<string, IWIconKind> CategoryIcons =
            new Dictionary<string, IWIconKind>(StringComparer.OrdinalIgnoreCase)
            {
                { "SELF", IWIconKind.Self },
                { "PLAYERS", IWIconKind.Players },
                { "VISUAL", IWIconKind.Visual },
                { "WORLD", IWIconKind.World },
                { "MISC", IWIconKind.Misc },
                { "TOOLS", IWIconKind.Tools }
            };

        public event Action<IWTab> TabChanged;

        private readonly List<IWTab> tabs = new List<IWTab>();
        private int activeTabId = -1;
        private Vector2 contentScroll;
        private bool targetVisible;
        private bool showWindow;
        private float closeProgress = 1f;
        private float windowFade;
        private bool positionInitialized;
        private int lastTickFrame = -1;
        private bool cursorSaved;
        private bool prevCursorVisible;
        private CursorLockMode prevCursorLock;

        public IWMenu()
        {
            IWAnim.Reset();
            IWAnim.SetMenuTarget(false);
        }

        // ---- state ----------------------------------------------------------------

        /// <summary>Menu is open or opening.</summary>
        public bool IsOpen { get { return targetVisible; } }
        /// <summary>Window is on screen (includes the closing fade).</summary>
        public bool IsVisible { get { return showWindow; } }
        /// <summary>True while game input should be blocked (menu open or fading).</summary>
        public bool InputBlocked { get { return showWindow || targetVisible; } }
        public int ActiveTabId { get { return activeTabId; } }

        // ---- tabs -----------------------------------------------------------------

        public IWTab AddTab(string category, string title, Func<float, float> contentHeight, Action<Rect> draw)
        {
            IWTab tab = new IWTab();
            tab.Id = tabs.Count;
            tab.Category = category;
            tab.Title = title;
            tab.ContentHeight = contentHeight;
            tab.Draw = draw;
            tabs.Add(tab);
            if (activeTabId < 0) activeTabId = tab.Id;
            return tab;
        }

        public IWTab AddTab(string category, string title, float contentHeight, Action<Rect> draw)
        {
            return AddTab(category, title, delegate (float width) { return contentHeight; }, draw);
        }

        public void SelectTab(int id)
        {
            if (id == activeTabId) return;

            IWTab target = FindTab(id);
            if (target == null) return;

            IWAnim.PlayTabTransition();
            activeTabId = id;
            contentScroll = Vector2.zero;

            Action<IWTab> handler = TabChanged;
            if (handler != null) handler(target);
        }

        private IWTab FindTab(int id)
        {
            for (int i = 0; i < tabs.Count; i++)
                if (tabs[i].Id == id) return tabs[i];
            return null;
        }

        // ---- visibility -----------------------------------------------------------

        public void Toggle()
        {
            SetVisible(!targetVisible);
        }

        public void Show()
        {
            SetVisible(true);
        }

        public void Hide()
        {
            SetVisible(false);
        }

        /// <summary>Closes at once: no fade, no closing spring.</summary>
        public void HideImmediately()
        {
            targetVisible = false;
            showWindow = false;
            closeProgress = 0f;
            IWAnim.HideMenuImmediately();
            RestoreCursor();
        }

        private void SetVisible(bool visible)
        {
            if (visible && CanOpen != null && !CanOpen()) return;
            if (visible == targetVisible && (!visible || showWindow)) return;

            if (visible)
            {
                SaveCursor();
                CenterOnce();
                targetVisible = true;
                closeProgress = 1f;
                IWAnim.SetMenuTarget(true);
                showWindow = true;
                if (ManageCursor)
                {
                    Cursor.visible = true;
                    Cursor.lockState = CursorLockMode.None;
                }
            }
            else
            {
                // Smooth closing fade that finishes in about 0.12 s.
                targetVisible = false;
                closeProgress = 1f;
                IWAnim.SetMenuTarget(false);
            }
        }

        // ---- frame loop -----------------------------------------------------------

        /// <summary>Call from MonoBehaviour.Update.</summary>
        public void Update()
        {
            Tick();

            if (HandleToggleKey && Input.GetKeyDown(ToggleKey))
                Toggle();
        }

        private void Tick()
        {
            int frame = Time.frameCount;
            if (frame == lastTickFrame) return;
            lastTickFrame = frame;

            float dt = Time.unscaledDeltaTime;
            IWAnim.Tick(dt);

            if (!targetVisible && showWindow)
            {
                closeProgress = Mathf.MoveTowards(closeProgress, 0f, dt / CloseDuration);
                if (closeProgress <= 0.001f)
                {
                    showWindow = false;
                    RestoreCursor();
                }
            }

            if (showWindow && ManageCursor)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }

        /// <summary>Call from MonoBehaviour.OnGUI.</summary>
        public void OnGUI()
        {
            Event current = Event.current;
            if (current != null && current.type == EventType.Layout)
                Tick(); // fallback when Update() is not forwarded; guarded per frame

            if (!showWindow) return;

            IWStyles.Ensure();

            float progress = Mathf.Clamp01(targetVisible ? IWAnim.MenuProgress : closeProgress);
            float ease = IWAnim.EaseOutCubic(progress);
            windowFade = targetVisible ? ease : progress;

            Rect animated = WindowRect;
            // Entrance motion; closing fades quickly in place.
            animated.x += targetVisible ? Mathf.Lerp(-10f, 0f, ease) : 0f;
            animated.y += targetVisible ? Mathf.Lerp(16f, 0f, ease) : 0f;

            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, IWUi.MenuOpacity * windowFade);
            animated = GUI.Window(WindowId, animated, DrawWindow, GUIContent.none, IWStyles.Window);
            GUI.color = previous;

            // Preserve the dragged position while the animation only affects the visual pass.
            if (IWAnim.MenuProgress > 0.999f) WindowRect = animated;
            ClampToScreen();
        }

        public void Dispose()
        {
            RestoreCursor();
            IWAnim.Reset();
            IWUi.Fade = 1f;
        }

        // ---- window contents --------------------------------------------------------

        private void DrawWindow(int id)
        {
            IWStyles.Ensure();

            float width = WindowRect.width;
            float height = WindowRect.height;
            float chromeFade = FadeContent ? windowFade : 1f;
            float windowAlpha = Mathf.Clamp01(GUI.color.a);
            Color tint = new Color(1f, 1f, 1f, windowAlpha);
            Color accent = IWTheme.Accent;

            try
            {
                IWUi.Fade = chromeFade;

                // The surface is drawn here (the window style background is disabled) so that
                // "Menu opacity" controls the rendered surface.
                float surfaceAlpha = Mathf.Clamp01(IWUi.MenuOpacity / 0.96f) * windowAlpha;
                GUI.color = new Color(1f, 1f, 1f, surfaceAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, width, height), IWStyles.WindowSurface, ScaleMode.StretchToFill, true);

                // Crisp outer keyline keeps the edge clean on bright scenes.
                GUI.color = new Color(IWTheme.Keyline.r, IWTheme.Keyline.g, IWTheme.Keyline.b, IWTheme.Keyline.a * windowAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, width, 1f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, height - 1f, width, 1f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, 0f, 1f, height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(width - 1f, 0f, 1f, height), Texture2D.whiteTexture);
                GUI.color = tint;

                DrawHeader(width, windowAlpha, tint, accent);

                // Static accent rail under the header: intentional and quiet.
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.72f * windowAlpha);
                GUI.DrawTexture(new Rect(16f, 42f, 76f, 2f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
                GUI.color = tint;

                DrawSidebar(height);

                float sidebarRight = IWLayout.SidebarX + IWLayout.SidebarWidth;
                DrawPage(width, height, sidebarRight);

                GUI.color = tint;
            }
            finally
            {
                IWUi.Fade = 1f;
            }

            GUI.DragWindow(new Rect(0f, 0f, width, IWLayout.HeaderHeight));
        }

        private void DrawHeader(float width, float windowAlpha, Color tint, Color accent)
        {
            // Quiet brand tile behind the monogram.
            GUI.color = new Color(1f, 1f, 1f, 0.78f * windowAlpha);
            GUI.DrawTexture(new Rect(14f, 8f, 32f, 30f), IWStyles.Panel, ScaleMode.StretchToFill, true);
            GUI.color = tint;

            IWUi.BrandIcon(new Rect(18f, 10f, 24f, 24f), BadgeText, IWTheme.TextHeader);
            GUI.Label(new Rect(53f, 7f, 235f, 20f), BrandTitle ?? string.Empty, IWStyles.Brand);
            GUI.Label(new Rect(54f, 25f, 300f, 12f), BrandSubtitle ?? string.Empty, IWStyles.Overline);

            string chipText = HeaderChip != null ? HeaderChip() : null;
            if (!string.IsNullOrEmpty(chipText))
            {
                Rect chip = new Rect(width - IWLayout.ChipRightInset, 9f, IWLayout.ChipWidth, IWLayout.ChipHeight);
                GUI.color = new Color(1f, 1f, 1f, 0.72f * windowAlpha);
                GUI.DrawTexture(chip, IWStyles.Status, ScaleMode.StretchToFill, true);
                GUI.color = new Color(1f, 1f, 1f, 0.86f * windowAlpha);
                GUI.Label(new Rect(chip.x + 12f, chip.y + 1f, chip.width - 20f, chip.height - 2f), chipText, IWStyles.Expiry);
                GUI.color = tint;
            }

            IWUi.Divider(new Rect(16f, IWLayout.HeaderHeight, width - 32f, 1f));
        }

        private void DrawSidebar(float height)
        {
            float x = IWLayout.SidebarX;
            float y0 = IWLayout.SidebarY;
            float w = IWLayout.SidebarWidth;
            float y = 0f;
            string category = null;

            for (int i = 0; i < tabs.Count; i++)
            {
                IWTab tab = tabs[i];
                if (!string.Equals(category, tab.Category, StringComparison.Ordinal))
                {
                    category = tab.Category;
                    IWIconKind icon;
                    IWIconKind? iconOrNull = (category != null && CategoryIcons.TryGetValue(category, out icon))
                        ? (IWIconKind?)icon : null;
                    IWUi.SidebarCategory(new Rect(x, y0 + y, w, IWLayout.CategoryHeight), category, iconOrNull);
                    y += IWLayout.CategoryStep;
                }

                Rect tabRect = new Rect(x, y0 + y, w, IWLayout.TabHeight);
                if (IWUi.SidebarTab(tabRect, tab.Title, activeTabId == tab.Id))
                    SelectTab(tab.Id);

                y += IWLayout.TabStep;
            }

            IWUi.Divider(new Rect(x, height - IWLayout.FooterDividerFromBottom, w, 1f));
            IWUi.Label(new Rect(x, height - IWLayout.FooterLabelFromBottom, w, 18f), FooterText, IWStyles.Version, Color.white);
        }

        private void DrawPage(float width, float height, float sidebarRight)
        {
            IWTab tab = FindTab(activeTabId);
            if (tab == null || tab.Draw == null) return;

            float contentX = sidebarRight + IWLayout.ContentGap;
            float contentW = Mathf.Max(IWLayout.ContentMinWidth, width - contentX - IWLayout.ContentGap);
            Rect contentArea = new Rect(contentX, IWLayout.ContentY, contentW, height - IWLayout.ContentBottomInset);

            float contentHeight = tab.ContentHeight != null ? tab.ContentHeight(contentArea.width) : contentArea.height;
            bool needsVerticalScroll = contentHeight > contentArea.height;
            float pageWidth = Mathf.Max(1f, contentArea.width - (needsVerticalScroll ? IWLayout.ScrollbarGutter : 0f));
            float scrollContentHeight = Mathf.Max(contentHeight, contentArea.height);

            // Tab transition: 10 px slide + 86 -> 100 % alpha, driven by IWAnim.
            float tabEase = IWAnim.EaseOutCubic(IWAnim.TabProgress);
            float tabOffset = Mathf.Lerp(10f, 0f, tabEase);
            float chromeFade = FadeContent ? windowFade : 1f;
            Color previousColor = GUI.color;

            contentScroll = IWUi.BeginScroll(contentArea, contentScroll, new Rect(0f, 0f, pageWidth, scrollContentHeight), false, needsVerticalScroll);
            IWUi.Fade = chromeFade * Mathf.Lerp(0.86f, 1f, tabEase);
            GUI.color = new Color(1f, 1f, 1f, IWUi.Fade);
            GUI.BeginGroup(new Rect(0f, tabOffset, pageWidth, contentHeight + 12f));
            try
            {
                tab.Draw(new Rect(0f, 0f, pageWidth, contentHeight));
            }
            finally
            {
                GUI.EndGroup();
                IWUi.EndScroll();
                IWUi.Fade = chromeFade;
                GUI.color = previousColor;
            }
        }

        // ---- placement & cursor -----------------------------------------------------

        private void CenterOnce()
        {
            if (positionInitialized || Screen.width <= 0 || Screen.height <= 0) return;

            // Scale the workspace to the active resolution while keeping a usable minimum.
            float preferredWidth = Mathf.Clamp(Screen.width * 0.54f, 840f, 1000f);
            float preferredHeight = Mathf.Clamp(Screen.height * 0.70f, 570f, 700f);
            float m = IWLayout.ScreenMargin;
            WindowRect.width = Mathf.Min(preferredWidth, Mathf.Max(1f, Screen.width - m * 2f));
            WindowRect.height = Mathf.Min(preferredHeight, Mathf.Max(1f, Screen.height - m * 2f));
            WindowRect.x = Mathf.Max(m, (Screen.width - WindowRect.width) * 0.5f);
            WindowRect.y = Mathf.Max(m, (Screen.height - WindowRect.height) * 0.5f);
            positionInitialized = true;
        }

        private void ClampToScreen()
        {
            float m = IWLayout.ScreenMargin;
            float maxX = Mathf.Max(m, Screen.width - WindowRect.width - m);
            float maxY = Mathf.Max(m, Screen.height - WindowRect.height - m);
            WindowRect.x = Mathf.Clamp(WindowRect.x, m, maxX);
            WindowRect.y = Mathf.Clamp(WindowRect.y, m, maxY);
        }

        private void SaveCursor()
        {
            if (!ManageCursor || cursorSaved) return;
            prevCursorVisible = Cursor.visible;
            prevCursorLock = Cursor.lockState;
            cursorSaved = true;
        }

        private void RestoreCursor()
        {
            if (!cursorSaved) return;
            Cursor.visible = prevCursorVisible;
            Cursor.lockState = prevCursorLock;
            cursorSaved = false;
        }
    }

    // =================================================================================
    //  HUD WATERMARK
    // =================================================================================

    /// <summary>Compact, quiet, translucent watermark (188x24) drawn from OnGUI.</summary>
    public static class IWWatermark
    {
        public static bool Enabled = true;
        /// <summary>0..1; the original default is 0.74.</summary>
        public static float Opacity = 0.74f;
        public static string Badge = "IW";
        public static string Brand = "Insightware";
        public static string Product = "R.E.P.O";
        public static Vector2 Position = new Vector2(14f, 14f);

        public static void Draw()
        {
            if (!Enabled || Opacity <= 0.001f) return;

            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;

            IWStyles.Ensure();

            float o = Opacity;
            Rect rect = new Rect(Position.x, Position.y, 188f, 24f);
            Rect iconRect = new Rect(rect.x + 5f, rect.y + 3f, 18f, 18f);
            Rect brandRect = new Rect(rect.x + 28f, rect.y + 1f, 74f, 22f);
            Rect dividerRect = new Rect(rect.x + 108f, rect.y + 6f, 1f, 12f);
            Rect productRect = new Rect(rect.x + 118f, rect.y + 1f, 58f, 22f);

            Color previous = GUI.color;

            GUI.color = new Color(0f, 0f, 0f, 0.28f * o);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true);

            GUI.color = new Color(0.02f, 0.03f, 0.04f, 0.48f * o);
            GUI.DrawTexture(iconRect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
            GUI.color = new Color(1f, 1f, 1f, 0.64f * o);
            GUI.Label(iconRect, Badge ?? string.Empty, IWStyles.WatermarkBadge);

            GUI.color = new Color(1f, 1f, 1f, 0.74f * o);
            GUI.Label(brandRect, Brand ?? string.Empty, IWStyles.WatermarkBrand);

            GUI.color = new Color(1f, 1f, 1f, 0.22f * o);
            GUI.DrawTexture(dividerRect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true);

            GUI.color = new Color(1f, 1f, 1f, 0.50f * o);
            GUI.Label(productRect, Product ?? string.Empty, IWStyles.WatermarkProduct);

            GUI.color = previous;
        }
    }

    // =================================================================================
    //  ESP OVERLAY PRIMITIVES
    // =================================================================================

    /// <summary>
    /// World-space annotations: dot + connector + dark label plate, boxes and tracers.
    /// All positions are GUI coordinates (origin top-left); use <see cref="WorldToGui"/>.
    /// </summary>
    public static class IWEsp
    {
        public static int FontSize = 12;
        public static FontStyle LabelFontStyle = FontStyle.Bold;
        public static TextAnchor TextAlignment = TextAnchor.MiddleCenter;
        public static float BackgroundAlpha = 0.72f;
        public static float DotSize = 5f;
        public static float LineThickness = 1.25f;
        public static float LineAlpha = 0.42f;

        public static Color Accent = new Color(0.20f, 0.68f, 1.00f, 1f);
        public static Color Panel = new Color(0.035f, 0.045f, 0.060f, 1f);
        public static Color Text = new Color(0.93f, 0.97f, 1.00f, 1f);

        // Category colours used by the original overlays.
        public static readonly Color Monster = new Color(1.00f, 0.22f, 0.18f, 1f);
        public static readonly Color Player = new Color(0.35f, 0.80f, 1.00f, 1f);
        public static readonly Color PlayerDead = new Color(0.65f, 0.65f, 0.65f, 1f);
        public static readonly Color Item = new Color(0.95f, 0.86f, 0.30f, 1f);
        public static readonly Color Trigger = new Color(0.25f, 0.86f, 0.82f, 1f);
        public static readonly Color Aggro = new Color(1.00f, 0.50f, 0.00f, 1f);
        public static readonly Color Flashlight = new Color(1.00f, 0.90f, 0.47f, 1f);
        public static readonly Color Defib = new Color(0.32f, 0.95f, 0.55f, 1f);
        public static readonly Color ShockStick = new Color(1.00f, 0.58f, 0.20f, 1f);
        public static readonly Color VideoCamera = new Color(0.35f, 0.63f, 1.00f, 1f);
        public static readonly Color RescueHook = new Color(0.35f, 0.63f, 1.00f, 1f);

        private static GUIStyle labelStyle;
        private static int cachedFontSize = -1;
        private static FontStyle cachedFontStyle;
        private static TextAnchor cachedAlignment;

        public static void Init()
        {
            RefreshStyleIfNeeded(false);
        }

        public static GUIStyle GetLabelStyle()
        {
            Init();
            return labelStyle;
        }

        public static void SetFontSize(int size)
        {
            FontSize = Mathf.Clamp(size, 8, 32);
            RefreshStyleIfNeeded(true);
        }

        public static void Release()
        {
            labelStyle = null;
            cachedFontSize = -1;
        }

        /// <summary>
        /// Label plate centred on a point. As in the original, the text is tinted by both the style
        /// colour and GUI.color, which deepens its saturation against the dark plate.
        /// </summary>
        public static void DrawLabel(Vector2 screenPos, string text, Color color, bool withBackground = true)
        {
            if (string.IsNullOrEmpty(text)) return;

            Init();

            Color previous = GUI.color;
            try
            {
                GUIContent content = new GUIContent(text);
                Vector2 size = labelStyle.CalcSize(content);

                size.x += 10f;
                size.y = Mathf.Max(size.y + 3f, FontSize + 5f);

                Rect rect = new Rect(screenPos.x - size.x * 0.5f, screenPos.y - size.y * 0.5f, size.x, size.y);

                if (withBackground)
                {
                    GUI.color = new Color(Panel.r, Panel.g, Panel.b, BackgroundAlpha);
                    GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill);
                }

                labelStyle.normal.textColor = color;
                GUI.color = color;
                GUI.Label(rect, content, labelStyle);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        public static void DrawDot(Vector2 screenPos, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;

            float size = Mathf.Max(1f, DotSize);
            GUI.DrawTexture(
                new Rect(screenPos.x - size * 0.5f, screenPos.y - size * 0.5f, size, size),
                Texture2D.whiteTexture,
                ScaleMode.StretchToFill);

            GUI.color = previous;
        }

        public static void DrawConnectionLine(Vector2 dotPos, Vector2 textPos, Color color)
        {
            Vector2 delta = textPos - dotPos;
            float length = delta.magnitude;
            if (length < 0.5f) return;

            Color previousColor = GUI.color;
            Matrix4x4 previousMatrix = GUI.matrix;

            GUI.color = new Color(color.r, color.g, color.b, color.a * LineAlpha);

            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(angle, dotPos);

            GUI.DrawTexture(
                new Rect(dotPos.x, dotPos.y - LineThickness * 0.5f, length, LineThickness),
                Texture2D.whiteTexture,
                ScaleMode.StretchToFill);

            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        /// <summary>Dot at the anchor, a connector rising above it and the label plate on top.</summary>
        public static void DrawStyled(Vector2 screenPos, string text, Color color)
        {
            DrawDot(screenPos, color);

            if (string.IsNullOrEmpty(text)) return;

            Vector2 textPos = new Vector2(screenPos.x, screenPos.y - Mathf.Max(10f, FontSize + 2f));
            DrawConnectionLine(screenPos, textPos, color);
            DrawLabel(textPos, text, color);
        }

        public static void DrawBox(Rect rect, Color color, float thickness = 1.5f)
        {
            Color old = GUI.color;
            GUI.color = color;
            Texture2D t = Texture2D.whiteTexture;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), t);
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), t);
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), t);
            GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), t);
            GUI.color = old;
        }

        public static void DrawCornerBox(Rect rect, Color color, float thickness = 2f, float length = 10f)
        {
            Color old = GUI.color;
            GUI.color = color;
            Texture2D t = Texture2D.whiteTexture;
            GUI.DrawTexture(new Rect(rect.x, rect.y, length, thickness), t);
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, length), t);
            GUI.DrawTexture(new Rect(rect.x + rect.width - length, rect.y, length, thickness), t);
            GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, length), t);
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, length, thickness), t);
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - length, thickness, length), t);
            GUI.DrawTexture(new Rect(rect.x + rect.width - length, rect.y + rect.height - thickness, length, thickness), t);
            GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y + rect.height - length, thickness, length), t);
            GUI.color = old;
        }

        /// <summary>Line from the bottom centre of the screen to a world position.</summary>
        public static void DrawTracer(Camera camera, Vector3 worldPos, Color color, float thickness = 1f, float bottomOffset = 6f)
        {
            if (camera == null) return;

            Vector3 screenPos = camera.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0f) return;

            Vector2 origin = new Vector2(Screen.width / 2f, Screen.height - bottomOffset);
            Vector2 target = new Vector2(screenPos.x, Screen.height - screenPos.y);

            Color oldColor = GUI.color;
            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.color = color;

            float length = Vector2.Distance(origin, target);
            float angle = Mathf.Atan2(target.y - origin.y, target.x - origin.x) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(angle, origin);
            GUI.DrawTexture(new Rect(origin.x, origin.y, length, thickness), Texture2D.whiteTexture);

            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        /// <summary>World position to GUI space; (-10000, -10000) when behind the camera.</summary>
        public static Vector2 WorldToGui(Camera camera, Vector3 worldPos)
        {
            if (camera == null) return new Vector2(-10000f, -10000f);

            Vector3 screen = camera.WorldToScreenPoint(worldPos);
            if (screen.z <= 0.01f) return new Vector2(-10000f, -10000f);

            return new Vector2(screen.x, Screen.height - screen.y);
        }

        public static void DrawWorldMarker(Camera camera, Vector3 worldPos, Color color, string label = null)
        {
            Vector2 gui = WorldToGui(camera, worldPos);
            if (gui.x < -9999f) return;
            DrawStyled(gui, label, color);
        }

        private static void RefreshStyleIfNeeded(bool force)
        {
            if (!force &&
                labelStyle != null &&
                cachedFontSize == FontSize &&
                cachedFontStyle == LabelFontStyle &&
                cachedAlignment == TextAlignment)
                return;

            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.fontSize = FontSize;
            labelStyle.fontStyle = LabelFontStyle;
            labelStyle.alignment = TextAlignment;
            labelStyle.richText = false;
            labelStyle.wordWrap = false;
            labelStyle.clipping = TextClipping.Overflow;
            labelStyle.padding = new RectOffset(2, 2, 1, 1);
            labelStyle.margin = new RectOffset(0, 0, 0, 0);

            cachedFontSize = FontSize;
            cachedFontStyle = LabelFontStyle;
            cachedAlignment = TextAlignment;
        }
    }

    // =================================================================================
    //  WORLD MARKER ICONS (baked, optional sample art)
    // =================================================================================

    /// <summary>
    /// Hand-built vector marker icons (truck, collector, cosmetic box) rasterised once from
    /// layered signed-distance shapes with 4x4 supersampling, plus a distance badge pill.
    /// Swap the Build* scenes for your own art; the baker (Layer/RBox/Disc/Poly/Bake) is generic.
    /// </summary>
    public static class IWWorldIcons {
        private const int Size = 128;
        private const int PillWidth = 128;
        private const int PillHeight = 48;
        private const int Samples = 4;
        private const float Units = 128f;
        private const float OutlineRadius = 2.2f;
        private static readonly Color OutlineColor = new Color(0.039f, 0.051f, 0.071f, 0.92f);
        private static Texture2D truck;
        private static Texture2D collector;
        private static Texture2D cosmetic;
        private static Texture2D pill;
        private static GUIStyle badgeStyle;
        // Small distance badge under each marker icon. Set to false for icon-only markers.
        public static bool ShowDistanceBadge = true;
        private const float BadgeWidth = 42f;
        private const float BadgeHeight = 16f;
        public static Texture2D Truck {
            get {
                if (truck == null) truck = Bake("IW_WorldIcon_Truck", BuildTruck(), Size, Size, Units, Units);
                return truck;
            }
        }
        public static Texture2D Collector {
            get {
                if (collector == null) collector = Bake("IW_WorldIcon_Collector", BuildCollector(), Size, Size, Units, Units);
                return collector;
            }
        }
        public static Texture2D Cosmetic {
            get {
                if (cosmetic == null) cosmetic = Bake("IW_WorldIcon_Cosmetic", BuildCosmetic(), Size, Size, Units, Units);
                return cosmetic;
            }
        }
        private static Texture2D Pill {
            get {
                if (pill == null) pill = Bake("IW_WorldIcon_Badge", BuildPill(), PillWidth, PillHeight, PillWidth, PillHeight);
                return pill;
            }
        }
        public static void Release() {
            DestroyTexture(ref truck);
            DestroyTexture(ref collector);
            DestroyTexture(ref cosmetic);
            DestroyTexture(ref pill);
            badgeStyle = null;
        }
        // Draws a world marker: the icon centred on the anchor point and, optionally,
        // a compact distance badge directly beneath it.
        public static void DrawMarker(Texture2D icon, Vector2 center, float size, float distance) {
            if (icon == null) return;
            Draw(icon, center, size, 1f);
            if (!ShowDistanceBadge) return;
            Rect badge = new Rect(center.x - BadgeWidth * 0.5f, center.y + size * 0.5f + 1f, BadgeWidth, BadgeHeight);
            if (badge.xMax < 0f || badge.yMax < 0f || badge.x > Screen.width || badge.y > Screen.height) return;
            Texture2D background = Pill;
            if (background != null) GUI.DrawTexture(badge, background, ScaleMode.StretchToFill, true);
            if (badgeStyle == null) {
                badgeStyle = new GUIStyle(GUI.skin.label);
                badgeStyle.fontSize = 10;
                badgeStyle.fontStyle = FontStyle.Bold;
                badgeStyle.alignment = TextAnchor.MiddleCenter;
                badgeStyle.wordWrap = false;
                badgeStyle.clipping = TextClipping.Overflow;
                badgeStyle.padding = new RectOffset(0, 0, 0, 1);
                badgeStyle.normal.textColor = Color.white;
            }
            GUI.Label(badge, Mathf.RoundToInt(distance) + "m", badgeStyle);
        }
        // Draws an icon centred on a screen-space (GUI coordinates) point.
        public static void Draw(Texture2D icon, Vector2 center, float size, float alpha) {
            if (icon == null) return;
            Rect rect = new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);
            if (rect.xMax < 0f || rect.yMax < 0f || rect.x > Screen.width || rect.y > Screen.height) return;
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha) * previous.a);
            GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit, true);
            GUI.color = previous;
        }
        private static void DestroyTexture(ref Texture2D texture) {
            if (texture != null) {
                try { UnityEngine.Object.Destroy(texture); }
                catch { }
            }
            texture = null;
        }
        // ------------------------------------------------------------
        // Scene description
        // ------------------------------------------------------------
        private static List<Layer> BuildTruck() {
            List<Layer> s = new List<Layer>(64);
            // Ground shadow, chassis and exhaust stack.
            s.Add(RBox(64f, 21f, 56f, 3f, 3f, Hex(0x000000, 0.35f)));
            s.Add(RBox(66f, 41f, 57f, 5f, 2f, Hex(0x2B323D), Hex(0x434C5A), true));
            s.Add(RBox(86.5f, 100f, 1.9f, 11f, 0.8f, Hex(0x6E7888), Hex(0xA3ADBB), true));
            s.Add(RBox(86.5f, 111.5f, 2.6f, 1.3f, 0.6f, Hex(0x4A5362)));
            // Cargo container with ribs, highlight and stripes.
            s.Add(RBox(47f, 72f, 37f, 26f, 4f, Hex(0x3B9AE0), Hex(0x9BDCFF), true));
            for (int i = 1; i <= 5; i++) s.Add(RBox(10f + i * 12.33f, 70f, 0.8f, 21f, 0.4f, Hex(0x1F6AA6, 0.55f)));
            s.Add(RBox(47f, 95f, 35f, 1.5f, 0.7f, Hex(0xE6F6FF, 0.9f)));
            s.Add(RBox(47f, 52f, 35f, 2.2f, 1f, Hex(0x1B5F98)));
            s.Add(RBox(47f, 60f, 35f, 1.8f, 0.9f, Hex(0xFFD24A)));
            // Cab with windshield, reflections and door handle.
            s.Add(Poly(new[] {
                new Vector2(88f, 47f), new Vector2(88f, 90f), new Vector2(106f, 90f), new Vector2(121f, 68f), new Vector2(121f, 47f) }, Hex(0xB9C5D4), Hex(0xF4F8FC), true));
            s.Add(Poly(new[] {
                new Vector2(92f, 62f), new Vector2(92f, 85f), new Vector2(104f, 85f), new Vector2(114f, 66f), new Vector2(114f, 62f) }, Hex(0x16324D), Hex(0x5AA0D0)));
            s.Add(Poly(new[] {
                new Vector2(95.5f, 63f), new Vector2(99f, 63f), new Vector2(104f, 83f), new Vector2(100.5f, 83f) }, Hex(0xFFFFFF, 0.28f)));
            s.Add(Poly(new[] {
                new Vector2(101f, 63f), new Vector2(102.8f, 63f), new Vector2(106.5f, 76f), new Vector2(104.7f, 76f) }, Hex(0xFFFFFF, 0.18f)));
            s.Add(RBox(98f, 55f, 4f, 1f, 0.5f, Hex(0x667184)));
            // Bumper and headlight with glow.
            s.Add(RBox(121f, 48.5f, 3.6f, 4f, 1.5f, Hex(0x59626F), Hex(0x8A95A5), true));
            s.Add(Disc(120.5f, 57f, 5.5f, Hex(0xFFF1A8, 0.22f)));
            s.Add(Disc(120.3f, 57f, 2.8f, Hex(0xFFD84D), Hex(0xFFF7C9)));
            // Roof beacon.
            s.Add(Disc(98f, 96f, 6.5f, Hex(0xFFB02E, 0.28f)));
            s.Add(RBox(98f, 93.5f, 4f, 2.4f, 1.2f, Hex(0xFF8A00), Hex(0xFFD05A), true));
            // Wheel wells, then tyres, rims, bolts and hubs.
            float[] wheelX = { 26f, 50f, 100f };
            for (int i = 0; i < wheelX.Length; i++) s.Add(Disc(wheelX[i], 30f, 15.5f, Hex(0x12161C)));
            for (int i = 0; i < wheelX.Length; i++) {
                float wx = wheelX[i];
                s.Add(Disc(wx, 30f, 13f, Hex(0x1D222B), Hex(0x2C333F), true));
                s.Add(Disc(wx, 30f, 8.2f, Hex(0x8791A1), Hex(0xDBE2EC)));
                s.Add(Disc(wx, 30f, 6.2f, Hex(0x4A5362), Hex(0x7D8899)));
                for (int k = 0; k < 5; k++) {
                    float a = k * (Mathf.PI * 2f / 5f) + Mathf.PI * 0.5f;
                    s.Add(Disc(wx + Mathf.Cos(a) * 4.3f, 30f + Mathf.Sin(a) * 4.3f, 1f, Hex(0xE9EEF5)));
                }
                s.Add(Disc(wx, 30f, 2.2f, Hex(0x1D222B)));
            }
            return s;
        }
        private static List<Layer> BuildCollector() {
            List<Layer> s = new List<Layer>(48);
            // Shadow and base plate with a glowing status ring.
            s.Add(RBox(64f, 15f, 50f, 3f, 3f, Hex(0x000000, 0.35f)));
            s.Add(RBox(64f, 22f, 50f, 7f, 4f, Hex(0x333B48), Hex(0x5C6778), true));
            s.Add(RBox(64f, 24.5f, 44f, 5.5f, 2.5f, Hex(0xFFD24A, 0.20f)));
            s.Add(RBox(64f, 25f, 42f, 2.2f, 1.1f, Hex(0xFFB82E), Hex(0xFFE27A)));
            // Collection tank with a glass window, coin fill level and status lights.
            s.Add(RBox(64f, 48f, 27f, 19f, 5f, Hex(0xA86512), Hex(0xF4B83C), true));
            s.Add(RBox(64f, 46f, 18.5f, 10f, 3f, Hex(0x2A1C08)));
            s.Add(RBox(64f, 43.4f, 16.8f, 6.8f, 2f, Hex(0xF2A91D), Hex(0xFFF0A0)));
            s.Add(Disc(55f, 42.5f, 2.6f, Hex(0xFFCF4A), Hex(0xFFE27A)));
            s.Add(Disc(64f, 44f, 2.6f, Hex(0xFFCF4A), Hex(0xFFE27A)));
            s.Add(Disc(73f, 42.5f, 2.6f, Hex(0xFFCF4A), Hex(0xFFE27A)));
            s.Add(RBox(64f, 53.8f, 16.8f, 0.7f, 0.35f, Hex(0xFFFFFF, 0.28f)));
            s.Add(Disc(46f, 63.5f, 1.8f, Hex(0x45E07A)));
            s.Add(Disc(52f, 63.5f, 1.8f, Hex(0xFFC83A)));
            s.Add(Disc(58f, 63.5f, 1.8f, Hex(0x7A3A3A)));
            s.Add(RBox(82f, 63.5f, 7f, 1.3f, 0.6f, Hex(0x5A3A0A, 0.7f)));
            // Intake funnel with an inner shaft, rim and a down arrow.
            s.Add(Poly(new[] {
                new Vector2(20f, 101f), new Vector2(108f, 101f), new Vector2(80f, 67f), new Vector2(48f, 67f) }, Hex(0xB97A10), Hex(0xF9CB4B), true));
            s.Add(Poly(new[] {
                new Vector2(27f, 99f), new Vector2(101f, 99f), new Vector2(77f, 71f), new Vector2(51f, 71f) }, Hex(0x5E3A06), Hex(0x8C5A0C)));
            s.Add(RBox(64f, 101f, 44f, 3f, 1.5f, Hex(0xFFD866), Hex(0xFFF0B0), true));
            s.Add(RBox(64f, 89f, 3f, 7f, 0.8f, Hex(0xFFF3C0)));
            s.Add(Poly(new[] {
                new Vector2(54.5f, 83f), new Vector2(73.5f, 83f), new Vector2(64f, 72.5f) }, Hex(0xFFF3C0)));
            // Falling coins.
            AddCoin(s, 64f, 114f, 7f);
            AddCoin(s, 42f, 109f, 4.8f);
            AddCoin(s, 86f, 109f, 4.8f);
            return s;
        }
        private static List<Layer> BuildCosmetic() {
            List<Layer> s = new List<Layer>(40);
            // Shadow and gift-box body with shading, edge highlight and studs.
            s.Add(RBox(64f, 14f, 46f, 3f, 3f, Hex(0x000000, 0.35f)));
            s.Add(RBox(64f, 41f, 38f, 25f, 4f, Hex(0x5A24A3), Hex(0xA468EE), true));
            s.Add(RBox(64f, 24.5f, 35f, 1.8f, 0.9f, Hex(0x2F0F5E, 0.55f)));
            s.Add(RBox(30.5f, 42f, 1.1f, 20f, 0.55f, Hex(0xFFFFFF, 0.22f)));
            s.Add(Disc(44f, 50f, 2.3f, Hex(0xD9B8FF, 0.55f)));
            s.Add(Disc(84f, 50f, 2.3f, Hex(0xD9B8FF, 0.55f)));
            s.Add(Disc(44f, 32f, 2.3f, Hex(0xD9B8FF, 0.55f)));
            s.Add(Disc(84f, 32f, 2.3f, Hex(0xD9B8FF, 0.55f)));
            // Lid with a top highlight.
            s.Add(RBox(64f, 72f, 43f, 9f, 3f, Hex(0x7A3CC8), Hex(0xC994FF), true));
            s.Add(RBox(64f, 79.2f, 39f, 1.2f, 0.6f, Hex(0xFFFFFF, 0.3f)));
            // Gold ribbon over body and lid, with a pink gem.
            s.Add(RBox(64f, 41f, 6.2f, 25f, 1f, Hex(0xF0A81A), Hex(0xFFE27A)));
            s.Add(RBox(64f, 72f, 6.2f, 9f, 0.8f, Hex(0xF0A81A), Hex(0xFFE27A)));
            s.Add(Poly(new[] {
                new Vector2(64f, 54f), new Vector2(71f, 46.5f), new Vector2(64f, 39f), new Vector2(57f, 46.5f) }, Hex(0xFF4FA8), Hex(0xFFB3E0), true));
            s.Add(Poly(new[] {
                new Vector2(64f, 52f), new Vector2(67f, 46.5f), new Vector2(64f, 44f), new Vector2(61f, 46.5f) }, Hex(0xFFFFFF, 0.35f)));
            // Bow.
            s.Add(Disc(52.5f, 91f, 8.2f, Hex(0xE39A12), Hex(0xFFD75A), true));
            s.Add(Disc(52.5f, 91f, 4.2f, Hex(0xA86A08, 0.75f), Hex(0xD9971B, 0.75f)));
            s.Add(Disc(75.5f, 91f, 8.2f, Hex(0xE39A12), Hex(0xFFD75A), true));
            s.Add(Disc(75.5f, 91f, 4.2f, Hex(0xA86A08, 0.75f), Hex(0xD9971B, 0.75f)));
            s.Add(RBox(64f, 86.5f, 5f, 4.2f, 2f, Hex(0xF0A81A), Hex(0xFFF0A0), true));
            // Sparkles.
            s.Add(Star(20f, 100f, 10f, 2.8f, Hex(0xFFF3C0), Hex(0xFFFFFF), true));
            s.Add(Star(109f, 103f, 8f, 2.24f, Hex(0xFFF3C0), Hex(0xFFFFFF), true));
            s.Add(Star(113f, 56f, 5.5f, 1.54f, Hex(0xFFF3C0), Hex(0xFFFFFF), true));
            s.Add(Star(15f, 58f, 4.8f, 1.34f, Hex(0xFFF3C0), Hex(0xFFFFFF), true));
            return s;
        }
        // Dark rounded badge with a faint light border (distance read-out background).
        private static List<Layer> BuildPill() {
            List<Layer> s = new List<Layer>(2);
            s.Add(RBox(64f, 24f, 63.5f, 23.5f, 23.5f, Hex(0xFFFFFF, 0.30f)));
            s.Add(RBox(64f, 24f, 61.5f, 21.5f, 21.5f, Hex(0x0B0E14, 0.80f)));
            return s;
        }
        private static Layer Star(float cx, float cy, float outer, float inner, Color bottom, Color? top = null, bool outline = false) {
            Vector2[] points = new Vector2[8];
            for (int k = 0; k < 8; k++) {
                float angle = k * Mathf.PI * 0.25f + Mathf.PI * 0.5f;
                float radius = (k % 2 == 0) ? outer : inner;
                points[k] = new Vector2(cx + Mathf.Cos(angle) * radius, cy + Mathf.Sin(angle) * radius);
            }
            return Poly(points, bottom, top, outline);
        }
        private static void AddCoin(List<Layer> scene, float cx, float cy, float r) {
            scene.Add(Disc(cx, cy, r, Hex(0xF0A81A), Hex(0xFFE066), true));
            scene.Add(Disc(cx, cy, r * 0.68f, Hex(0xD98F0B), Hex(0xFFCC33)));
            scene.Add(RBox(cx, cy, r * 0.13f, r * 0.38f, r * 0.06f, Hex(0xFFF3C0, 0.95f)));
        }
        // ------------------------------------------------------------
        // Rasteriser
        // ------------------------------------------------------------
        private sealed class Layer {
            internal Func<float, float, float> Distance;
            internal float MinX, MinY, MaxX, MaxY;
            internal Color Bottom;
            internal Color Top;
            internal bool Outline;
        }
        private static Color Hex(int rgb, float alpha = 1f) {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
        }
        private static Layer RBox(float cx, float cy, float hx, float hy, float r, Color bottom, Color? top = null, bool outline = false) {
            float innerX = hx - r;
            float innerY = hy - r;
            return new Layer {
                Distance = (x, y) => {
                    float qx = Mathf.Abs(x - cx) - innerX;
                    float qy = Mathf.Abs(y - cy) - innerY;
                    float ox = Mathf.Max(qx, 0f);
                    float oy = Mathf.Max(qy, 0f);
                    return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                }, MinX = cx - hx, MinY = cy - hy, MaxX = cx + hx, MaxY = cy + hy, Bottom = bottom, Top = top ?? bottom, Outline = outline };
        }
        private static Layer Disc(float cx, float cy, float r, Color bottom, Color? top = null, bool outline = false) {
            return new Layer {
                Distance = (x, y) => {
                    float dx = x - cx;
                    float dy = y - cy;
                    return Mathf.Sqrt(dx * dx + dy * dy) - r;
                }, MinX = cx - r, MinY = cy - r, MaxX = cx + r, MaxY = cy + r, Bottom = bottom, Top = top ?? bottom, Outline = outline };
        }
        private static Layer Poly(Vector2[] points, Color bottom, Color? top = null, bool outline = false) {
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < points.Length; i++) {
                minX = Mathf.Min(minX, points[i].x);
                minY = Mathf.Min(minY, points[i].y);
                maxX = Mathf.Max(maxX, points[i].x);
                maxY = Mathf.Max(maxY, points[i].y);
            }
            return new Layer {
                Distance = (x, y) => {
                    float best = float.MaxValue;
                    bool inside = false;
                    for (int i = 0, j = points.Length - 1; i < points.Length; j = i++) {
                        Vector2 a = points[j];
                        Vector2 b = points[i];
                        float ex = b.x - a.x;
                        float ey = b.y - a.y;
                        float lengthSq = ex * ex + ey * ey;
                        float t = lengthSq > 1e-8f ? Mathf.Clamp01(((x - a.x) * ex + (y - a.y) * ey) / lengthSq) : 0f;
                        float px = a.x + t * ex - x;
                        float py = a.y + t * ey - y;
                        best = Mathf.Min(best, Mathf.Sqrt(px * px + py * py));
                        if ((a.y > y) != (b.y > y) && x < ex * (y - a.y) / (b.y - a.y) + a.x) {
                            inside = !inside;
                        }
                    }
                    return inside ? -best : best;
                }, MinX = minX, MinY = minY, MaxX = maxX, MaxY = maxY, Bottom = bottom, Top = top ?? bottom, Outline = outline };
        }
        private static Layer Expand(Layer source, float radius) {
            Func<float, float, float> distance = source.Distance;
            return new Layer {
                Distance = (x, y) => distance(x, y) - radius, MinX = source.MinX - radius, MinY = source.MinY - radius, MaxX = source.MaxX + radius, MaxY = source.MaxY + radius, Bottom = OutlineColor, Top = OutlineColor, Outline = false };
        }
        private static Texture2D Bake(string textureName, List<Layer> scene, int width, int height, float unitsW, float unitsH) {
            // Outlines of every flagged layer go underneath all fills so that
            // overlapping parts merge into one clean silhouette.
            List<Layer> stack = new List<Layer>(scene.Count * 2);
            for (int i = 0; i < scene.Count; i++) {
                if (scene[i].Outline) stack.Add(Expand(scene[i], OutlineRadius));
            }
            stack.AddRange(scene);
            Color[] pixels = new Color[width * height];
            float sampleWeight = 1f / (Samples * Samples);
            for (int py = 0; py < height; py++) {
                for (int px = 0; px < width; px++) {
                    float sumR = 0f, sumG = 0f, sumB = 0f, sumA = 0f;
                    for (int sy = 0; sy < Samples; sy++) {
                        float y = (py + (sy + 0.5f) / Samples) / height * unitsH;
                        for (int sx = 0; sx < Samples; sx++) {
                            float x = (px + (sx + 0.5f) / Samples) / width * unitsW;
                            float r = 0f, g = 0f, b = 0f, a = 0f;
                            for (int li = 0; li < stack.Count; li++) {
                                Layer layer = stack[li];
                                if (x < layer.MinX || x > layer.MaxX || y < layer.MinY || y > layer.MaxY) continue;
                                if (layer.Distance(x, y) > 0f) continue;
                                float t = Mathf.Clamp01((y - layer.MinY) / Mathf.Max(layer.MaxY - layer.MinY, 0.0001f));
                                float la = layer.Bottom.a;
                                float keep = 1f - la;
                                r = Mathf.Lerp(layer.Bottom.r, layer.Top.r, t) * la + r * keep;
                                g = Mathf.Lerp(layer.Bottom.g, layer.Top.g, t) * la + g * keep;
                                b = Mathf.Lerp(layer.Bottom.b, layer.Top.b, t) * la + b * keep;
                                a = la + a * keep;
                            }
                            sumR += r;
                            sumG += g;
                            sumB += b;
                            sumA += a;
                        }
                    }
                    float alpha = sumA * sampleWeight;
                    pixels[py * width + px] = alpha > 0.00001f ? new Color(sumR * sampleWeight / alpha, sumG * sampleWeight / alpha, sumB * sampleWeight / alpha, alpha) : new Color(0f, 0f, 0f, 0f);
                }
            }
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
            texture.name = textureName;
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 4;
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }

    // =================================================================================
    //  DEMO
    // =================================================================================

    /// <summary>
    /// Drop this component on any GameObject, press Insert and every control, card layout,
    /// animation and overlay of the design is on screen. It is also a copy-paste reference for
    /// the layout recipes (card -> rows -> status bar) used by the original menu.
    /// </summary>
    public sealed class IWDemoMenu : MonoBehaviour
    {
        private IWMenu menu;
        private string status = "Ready.";

        // Controls tab
        private bool immortality, infiniteStamina = true, noFallDamage;
        private float walkSpeed = 1f, jumpForce = 1f, gravity = 1f;

        // Lists tab
        private static readonly string[] Catalog =
        {
            "Animal", "Apex Predator", "Bowtie", "Chef", "Clown", "Gnome", "Headcrab", "Huntsman",
            "Mentalist", "Peeper", "Reaper", "Robe", "Rugrat", "Shadow Child", "Spewer", "Trudge",
            "Upscream", "Bang", "Hidden", "Oogly"
        };
        private readonly List<int> filtered = new List<int>();
        private string search = string.Empty;
        private Vector2 gridScroll;
        private Vector2 listScroll;
        private int selectedRow = 1;
        private readonly int[] upgradeCounts = new int[4];
        private static readonly string[] UpgradeNames = { "Health", "Energy", "Extra Jump", "Tumble Launch" };

        // ESP tab
        private bool espMonsters = true, espNames = true, espDistance = true, chams;
        private float espRange = 120f, chamsOpacity = 0.6f;
        private int espTextSize = 12;
        private bool showMarkers = true;

        // Settings tab
        private bool showWatermark = true;
        private float watermarkOpacity = 0.74f;
        private float menuOpacity = 0.96f;

        private void Awake()
        {
            menu = new IWMenu();
            menu.BrandSubtitle = "DESIGN DEMO";
            menu.HeaderChip = delegate { return "INSIGHTWARE DESIGN  \u2022  LIFETIME"; };

            menu.AddTab("SELF", "Controls", 380f, DrawControlsTab);
            menu.AddTab("SELF", "Lists", 560f, DrawListsTab);
            menu.AddTab("VISUAL", "ESP", 470f, DrawEspTab);
            menu.AddTab("MISC", "Settings", 330f, DrawSettingsTab);
        }

        private void Update()
        {
            menu.Update();
        }

        private void OnGUI()
        {
            menu.OnGUI();

            if (showWatermark)
            {
                IWWatermark.Opacity = watermarkOpacity;
                IWWatermark.Draw();
            }

            DrawEspPreview();
        }

        private void OnDestroy()
        {
            if (menu != null) menu.Dispose();
            IWStyles.Release();
            IWUi.ClearCache();
            IWWorldIcons.Release();
            IWEsp.Release();
        }

        // ---- Controls tab -----------------------------------------------------------

        private void DrawControlsTab(Rect area)
        {
            IWUi.PageHeader(area, "Controls", "Toggles, sliders and action buttons.");

            float y = area.y + IWLayout.PageHeaderHeight + 8f;
            Rect card = new Rect(area.x, y, area.width, 196f);
            IWUi.Card(card, "MOVEMENT");

            Rect row = new Rect(card.x + 14f, card.y + 36f, card.width - 28f, 22f);
            immortality = Toggle(row, "Immortality", immortality);
            row.y += 24f;
            infiniteStamina = Toggle(row, "Infinite Stamina", infiniteStamina);
            row.y += 24f;
            noFallDamage = Toggle(row, "No Fall Damage", noFallDamage);

            row.y += 32f;
            walkSpeed = IWUi.Slider(row, "Walk speed", walkSpeed, 0.5f, 5f, "0.00");
            row.y += 26f;
            jumpForce = IWUi.Slider(row, "Jump force", jumpForce, 0.5f, 5f, "0.00");
            row.y += 26f;
            gravity = IWUi.Slider(row, "Gravity", gravity, 0.1f, 2f, "0.00");

            y += card.height + 12f;
            Rect actions = new Rect(area.x, y, area.width, 78f);
            IWUi.Card(actions, "ACTIONS");

            float bw = (actions.width - 24f - 12f) / 3f;
            Rect b = new Rect(actions.x + 12f, actions.y + 40f, bw, 26f);
            if (IWUi.Button(b, "Heal", IWTheme.Accent)) status = "Healed.";
            b.x += bw + 6f;
            if (IWUi.Button(b, "Revive", IWTheme.Positive)) status = "Revived.";
            b.x += bw + 6f;
            IWUi.Button(b, "Disabled action", IWTheme.Accent, false);

            IWUi.StatusBar(area, y - area.y + actions.height + 10f, status);
        }

        private bool Toggle(Rect row, string label, bool value)
        {
            bool next = IWUi.Toggle(row, label, value);
            if (next != value) status = label + (next ? " enabled." : " disabled.");
            return next;
        }

        // ---- Lists tab --------------------------------------------------------------

        private void DrawListsTab(Rect area)
        {
            IWUi.PageHeader(area, "Lists", "Search field, button grid, selectable rows and steppers.");

            float y = area.y + IWLayout.PageHeaderHeight + 8f;

            // Spawn card: search + 3-column button grid inside a themed scroll view.
            Rect spawn = new Rect(area.x, y, area.width, 196f);
            IWUi.Card(spawn, "SPAWN");

            filtered.Clear();
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (search.Length == 0 || Catalog[i].IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                    filtered.Add(i);
            }

            search = IWUi.SearchField(new Rect(spawn.x + 12f, spawn.y + 36f, spawn.width - 24f, 24f), search, filtered.Count, Catalog.Length);

            Rect grid = new Rect(spawn.x + 12f, spawn.y + 68f, spawn.width - 24f, 118f);
            if (filtered.Count == 0)
            {
                IWUi.Label(grid, "Nothing found for \"" + search.Trim() + "\".");
            }
            else
            {
                const float btnH = 22f, gap = 7f;
                const int columns = 3;
                int rows = Mathf.CeilToInt(filtered.Count / (float)columns);
                float contentH = rows * (btnH + gap);
                bool needsScroll = contentH > grid.height;
                float innerW = grid.width - (needsScroll ? 16f : 0f);
                float btnW = (innerW - (columns - 1) * gap) / columns;

                gridScroll = IWUi.BeginScroll(grid, gridScroll, new Rect(0f, 0f, innerW, contentH), needsScroll);
                for (int v = 0; v < filtered.Count; v++)
                {
                    Rect r = new Rect((v % columns) * (btnW + gap), (v / columns) * (btnH + gap), btnW, btnH);
                    if (IWUi.Button(r, Catalog[filtered[v]], IWTheme.Accent))
                        status = "Spawn: " + Catalog[filtered[v]];
                }
                IWUi.EndScroll();
            }

            y += spawn.height + 12f;

            // Selectable list well.
            Rect pick = new Rect(area.x, y, area.width, 138f);
            IWUi.Card(pick, "SELECT");
            Rect well = new Rect(pick.x + 12f, pick.y + 38f, pick.width - 24f, 90f);
            IWUi.ListWell(well);
            const float rowH = 24f, rowGap = 3f;
            float listH = Catalog.Length * (rowH + rowGap);
            bool listScrolls = listH > well.height;
            float listW = well.width - (listScrolls ? 16f : 0f);
            listScroll = IWUi.BeginScroll(well, listScroll, new Rect(0f, 0f, listW, listH), listScrolls);
            for (int i = 0; i < Catalog.Length; i++)
            {
                Rect r = new Rect(0f, i * (rowH + rowGap) + 1f, listW, rowH);
                if (IWUi.SelectableRow(r, i == selectedRow)) selectedRow = i;
                IWUi.Label(new Rect(r.x + 10f, r.y, r.width - 110f, r.height), Catalog[i], IWStyles.ListName, Color.white);
                IWUi.Label(new Rect(r.xMax - 100f, r.y, 94f, r.height), (10 + i * 3) + "m", IWStyles.ListDetail, Color.white);
            }
            IWUi.EndScroll();

            y += pick.height + 12f;

            // Upgrade steppers.
            const float stepRow = 28f;
            Rect upgrades = new Rect(area.x, y, area.width, 40f + UpgradeNames.Length * stepRow);
            IWUi.Card(upgrades, "UPGRADES");
            const float buttonW = 40f, countW = 44f, g = 6f;
            float controlsW = buttonW * 2f + countW + g * 2f;
            IWUi.ColumnHint(new Rect(upgrades.xMax - 12f - controlsW, upgrades.y + 9f, controlsW, 14f), "CURRENT   \u22121   +1");
            for (int i = 0; i < UpgradeNames.Length; i++)
            {
                Rect r = new Rect(upgrades.x + 12f, upgrades.y + 36f + i * stepRow, upgrades.width - 24f, 24f);
                IWUi.Label(new Rect(r.x + 4f, r.y, r.width - controlsW - 12f, r.height), UpgradeNames[i]);
                float cx = r.xMax - controlsW;
                IWUi.CountBadge(new Rect(cx + buttonW + g, r.y + 1f, countW, 22f), upgradeCounts[i].ToString());
                if (IWUi.Button(new Rect(cx, r.y + 1f, buttonW, 22f), "\u22121", IWTheme.Accent))
                    upgradeCounts[i] = Mathf.Max(0, upgradeCounts[i] - 1);
                if (IWUi.Button(new Rect(cx + buttonW + g + countW + g, r.y + 1f, buttonW, 22f), "+1", IWTheme.Accent))
                    upgradeCounts[i]++;
            }
        }

        // ---- ESP tab ----------------------------------------------------------------

        private void DrawEspTab(Rect area)
        {
            IWUi.PageHeader(area, "ESP", "Two-column cards, world marker cards and separators.");

            float y = area.y + IWLayout.PageHeaderHeight;
            Rect card = new Rect(area.x, y, area.width, 214f);
            IWUi.Card(card, "MONSTER ESP");

            Rect left, right;
            IWUi.CardColumns(card, out left, out right);
            IWUi.ColumnTitle(left, "LABELS");
            IWUi.ColumnTitle(right, "CHAMS");

            espMonsters = Toggle(IWUi.ColumnRow(left, 0f), "Monster Labels", espMonsters);
            espNames = Toggle(IWUi.ColumnRow(left, 22f), "Show Name", espNames);
            espDistance = Toggle(IWUi.ColumnRow(left, 44f), "Show Distance", espDistance);
            Rect sliders = IWUi.ColumnRow(left, 72f, 78f);
            espRange = IWUi.Slider(new Rect(sliders.x, sliders.y, sliders.width, 22f), "Range", espRange, 25f, 300f, "0m");
            espTextSize = IWUi.SliderInt(new Rect(sliders.x, sliders.y + 28f, sliders.width, 22f), "Text Size", espTextSize, 12, 28);

            chams = Toggle(IWUi.ColumnRow(right, 0f), "Enable Monster Chams", chams);
            Rect cs = IWUi.ColumnRow(right, 28f, 28f);
            chamsOpacity = IWUi.Slider(new Rect(cs.x, cs.y, cs.width, 22f), "Opacity", chamsOpacity, 0.1f, 1f, "0.00");

            y += card.height;
            IWUi.SectionSeparator(area, y + 8f);
            y += 16f;

            float gap = 12f;
            float colW = (area.width - gap) * 0.5f;
            Rect truck = new Rect(area.x, y, colW, 100f);
            IWUi.Card(truck, "TRUCK ESP");
            IWUi.CardIcon(truck, IWWorldIcons.Truck);
            showMarkers = Toggle(new Rect(truck.x + 12f, truck.y + 36f, truck.width - 24f, 20f), "Markers Through Walls", showMarkers);
            if (IWUi.Button(new Rect(truck.x + 12f, truck.y + 66f, truck.width - 24f, 26f), "Teleport To Truck", IWTheme.Accent))
                status = "Teleport requested.";

            Rect collector = new Rect(area.x + colW + gap, y, colW, 100f);
            IWUi.Card(collector, "COLLECTOR ESP");
            IWUi.CardIcon(collector, IWWorldIcons.Collector);
            IWUi.Label(new Rect(collector.x + 12f, collector.y + 38f, collector.width - 24f, 40f), "Marker cards carry a 26 px icon in the top-right corner.");
        }

        private void DrawEspPreview()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint || !espMonsters) return;

            IWEsp.SetFontSize(espTextSize);
            string name = espNames ? "Monster" : string.Empty;
            string dist = espDistance ? " [24m]" : string.Empty;
            IWEsp.DrawStyled(new Vector2(Screen.width * 0.5f, Screen.height * 0.62f), (name + dist).Trim(), IWEsp.Monster);
            IWEsp.DrawStyled(new Vector2(Screen.width * 0.66f, Screen.height * 0.70f), "Player [12m]", IWEsp.Player);
            IWEsp.DrawStyled(new Vector2(Screen.width * 0.36f, Screen.height * 0.72f), "Valuable [8m]", IWEsp.Item);

            if (showMarkers)
            {
                IWWorldIcons.DrawMarker(IWWorldIcons.Truck, new Vector2(Screen.width * 0.80f, Screen.height * 0.45f), 44f, 18f);
                IWWorldIcons.DrawMarker(IWWorldIcons.Collector, new Vector2(Screen.width * 0.20f, Screen.height * 0.45f), 36f, 52f);
            }
        }

        // ---- Settings tab -----------------------------------------------------------

        private void DrawSettingsTab(Rect area)
        {
            IWUi.PageHeader(area, "Settings", "Minimal interface settings.");

            float y = area.y + IWLayout.PageHeaderHeight + 8f;
            Rect card = new Rect(area.x, y, area.width, 196f);
            IWUi.Card(card, "INTERFACE");

            showWatermark = Toggle(new Rect(card.x + 14f, card.y + 36f, card.width - 28f, 22f), "Show Watermark", showWatermark);
            watermarkOpacity = IWUi.Slider(new Rect(card.x + 14f, card.y + 67f, card.width - 28f, 22f), "Watermark opacity", watermarkOpacity, 0f, 1f, "0%");

            float next = IWUi.Slider(new Rect(card.x + 14f, card.y + 101f, card.width - 28f, 22f), "Menu opacity", menuOpacity, 0.55f, 1f, "0%");
            if (!Mathf.Approximately(next, menuOpacity))
            {
                menuOpacity = next;
                menuOpacity = next;
            }

            IWUi.Label(new Rect(card.x + 14f, card.y + 139f, card.width - 28f, 34f),
                "Watermark controls the small top-left overlay.\nMenu opacity affects the complete menu surface.");

            IWUi.StatusBar(area, card.yMax - area.y + 10f, status);
        }
    }
}
