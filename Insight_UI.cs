// =====================================================================================
//  Insight_UI.cs  (v3)
//  UITheme-compatible adapter that renders the Content Warning menu with InsightwareDesign.
//
//  Changes vs v1:
//   + BeginPage/EndPage  - bridges IWMenu.Draw(Rect) (GUI.BeginGroup) to GUILayout tabs via
//                          GUILayout.BeginArea and reports the measured height to IWMenu.
//   + PageHeader         - title / subtitle / divider through IWUi.PageHeader (replaces
//                          Header + Label + Divider at the top of each old tab).
//   + Slider / SliderInt - IWUi sliders with label and value read-out (one row).
//   + SectionLabel now closes the previous card correctly per column; EndSection must be
//     called before leaving a column (GUILayout.EndVertical) and before EndPage.
//   + Release() clears page heights too.
//   v3: BeginVertical/EndVertical/BeginHorizontal/EndHorizontal wrappers track the layout depth,
//       so an open card is closed automatically when its column / group ends (no manual
//       EndSection needed). BeginFrame/BeginWindow reset the state.
//
//  Requires InsightwareDesign.cs (namespace Insightware.Design) in the same project.
// =====================================================================================

using System;
using System.Collections.Generic;
using Insightware.Design;
using UnityEngine;

namespace ContentWarning
{
    internal static class InsightUi
    {
        public const float RowGap = 3f;

        // ------------------------------------------------------------------
        // Palette / styles (UITheme names)
        // ------------------------------------------------------------------

        public static Color Accent { get { return IWTheme.Accent; } }
        public static Color AccentGlow { get { return IWTheme.AccentGlow; } }
        public static Color AccentDim { get { return IWTheme.AccentDim; } }
        public static Color TextHeader { get { return IWTheme.TextHeader; } }
        public static Color TextMuted { get { return IWTheme.TextMuted; } }

        public static GUIStyle Header { get { return IWStyles.PageTitle; } }
        public static GUIStyle Label { get { return IWStyles.Body; } }

        public static void EnsureInitialized() { IWStyles.Ensure(); }

        public static void NotifyWindowOpened() { }
        public static void NotifyWindowClosed() { }

        // ------------------------------------------------------------------
        // Floating window style (Boot / Connecting / Aggro / Player info)
        // ------------------------------------------------------------------

        private static GUIStyle windowStyle;

        public static GUIStyle Window()
        {
            IWStyles.Ensure();

            if (windowStyle == null)
            {
                windowStyle = new GUIStyle(IWStyles.Window);

                Texture2D surface = IWStyles.WindowSurface;
                windowStyle.normal.background = surface;
                windowStyle.hover.background = surface;
                windowStyle.active.background = surface;
                windowStyle.focused.background = surface;
                windowStyle.onNormal.background = surface;
                windowStyle.onHover.background = surface;
                windowStyle.onActive.background = surface;
                windowStyle.onFocused.background = surface;

                windowStyle.border = new RectOffset(12, 12, 12, 12);
                windowStyle.padding = new RectOffset(14, 14, 14, 12);
            }

            return windowStyle;
        }

        public static void Release()
        {
            windowStyle = null;
            cardHeights.Clear();
            pageHeights.Clear();
            cardOpen = false;
            pageOpen = false;
            layoutDepth = 0;
            scrollSkins.Clear();
        }

        // ------------------------------------------------------------------
        // Layout depth tracking (auto-closes cards when their group ends)
        // ------------------------------------------------------------------

        private static int layoutDepth;
        private static int cardDepth;

        /// <summary>Call at the start of OnGUI.</summary>
        public static void BeginFrame()
        {
            cardOpen = false;
            pageOpen = false;
            layoutDepth = 0;
        }

        /// <summary>Call at the start of a GUILayout.Window body that uses SectionLabel.</summary>
        public static void BeginWindow(string key)
        {
            pageKey = key ?? string.Empty;
            cardOpen = false;
            layoutDepth = 0;
        }

        public static void BeginVertical(params GUILayoutOption[] options)
        {
            GUILayout.BeginVertical(options);
            layoutDepth++;
        }

        public static void BeginVertical(GUIStyle style, params GUILayoutOption[] options)
        {
            GUILayout.BeginVertical(style, options);
            layoutDepth++;
        }

        public static void BeginVertical(string style, params GUILayoutOption[] options)
        {
            GUILayout.BeginVertical((GUIStyle)style, options); // string -> GUIStyle (GUILayout has no (string, params) overload)
            layoutDepth++;
        }

        public static void BeginHorizontal(params GUILayoutOption[] options)
        {
            GUILayout.BeginHorizontal(options);
            layoutDepth++;
        }

        public static void BeginHorizontal(GUIStyle style, params GUILayoutOption[] options)
        {
            GUILayout.BeginHorizontal(style, options);
            layoutDepth++;
        }

        public static void BeginHorizontal(string style, params GUILayoutOption[] options)
        {
            GUILayout.BeginHorizontal((GUIStyle)style, options); // string -> GUIStyle (GUILayout has no (string, params) overload)
            layoutDepth++;
        }

        public static void EndVertical()
        {
            CloseCardBelow();
            GUILayout.EndVertical();
            layoutDepth--;
        }

        public static void EndHorizontal()
        {
            CloseCardBelow();
            GUILayout.EndHorizontal();
            layoutDepth--;
        }

        // A group that was opened BEFORE the card is ending while the card is still open.
        // The card owns 2 groups (horizontal + vertical), so its content sits at cardDepth + 2.
        private static void CloseCardBelow()
        {
            if (cardOpen && layoutDepth == cardDepth + 2)
                EndSection();
        }

        // ------------------------------------------------------------------
        // Pages (IWMenu tab  <->  GUILayout bridge)
        // ------------------------------------------------------------------

        private static readonly Dictionary<string, float> pageHeights = new Dictionary<string, float>();
        private static bool pageOpen;
        private static bool pageFill;
        private static string openPageKey;

        /// <summary>
        /// Height callback for IWMenu.AddTab: <c>w => InsightUi.PageHeight("self", 560f)</c>.
        /// Returns the height measured on the previous Repaint (stable from the 2nd frame).
        /// </summary>
        public static float PageHeight(string key, float fallback)
        {
            float h;
            return pageHeights.TryGetValue(key, out h) ? h : fallback;
        }

        /// <summary>
        /// Starts a GUILayout page inside the Rect given to IWTab.Draw.
        /// fillHeight = true : the page gets exactly page.height (use with a fixed ContentHeight,
        ///                     needed for tabs with ExpandHeight scroll lists / FlexibleSpace).
        /// fillHeight = false: the page grows with its content and its height is reported
        ///                     through PageHeight(key).
        /// </summary>
        public static void BeginPage(string key, Rect page, bool fillHeight = false)
        {
            IWStyles.Ensure();

            pageKey = key ?? string.Empty;
            openPageKey = pageKey;
            cardOpen = false;
            layoutDepth = 0;
            pageOpen = true;
            pageFill = fillHeight;

            float areaHeight = fillHeight ? page.height : 6000f;
            GUILayout.BeginArea(new Rect(page.x, page.y, page.width, areaHeight));
        }

        public static void EndPage()
        {
            if (!pageOpen)
                return;

            EndSection();

            if (!pageFill)
            {
                Rect end = GUILayoutUtility.GetRect(1f, 0f, GUILayout.ExpandWidth(true));
                if (Event.current.type == EventType.Repaint)
                    pageHeights[openPageKey] = Mathf.Max(60f, end.y + 12f);
            }

            GUILayout.EndArea();
            pageOpen = false;
            layoutDepth = 0;
        }

        /// <summary>Convenience: BeginPage + body + EndPage with try/finally.</summary>
        public static void DrawPage(string key, Rect page, Action body, bool fillHeight = false)
        {
            BeginPage(key, page, fillHeight);
            try { body(); }
            finally { EndPage(); }
        }

        /// <summary>Page title (upper-cased), subtitle and divider - the IWMenu page header.</summary>
        public static void PageHeader(string title, string subtitle)
        {
            Rect r = GUILayoutUtility.GetRect(1f, IWLayout.PageHeaderHeight, GUILayout.ExpandWidth(true));
            IWUi.PageHeader(r, title, subtitle ?? string.Empty);
        }

        // ------------------------------------------------------------------
        // Slots
        // ------------------------------------------------------------------

        public static Rect Row(float height)
        {
            Rect slot = GUILayoutUtility.GetRect(1f, height + RowGap, GUILayout.ExpandWidth(true));
            return new Rect(slot.x, slot.y, slot.width, height);
        }

        public static Rect FixedRow(float width, float height)
        {
            Rect slot = GUILayoutUtility.GetRect(width, height + RowGap, GUILayout.Width(width));
            return new Rect(slot.x, slot.y, slot.width, height);
        }

        // ------------------------------------------------------------------
        // Controls
        // ------------------------------------------------------------------

        public static bool DrawToggleButton(string label, bool value, float height = 25f)
        {
            return IWUi.Toggle(Row(height), label, value);
        }

        public static bool DrawButton(string label, float height = 25f)
        {
            return IWUi.Button(Row(height), label, IWTheme.Accent);
        }

        public static bool DrawButton(string label, float height, Color accent)
        {
            return IWUi.Button(Row(height), label, accent);
        }

        public static bool DrawSidebarTab(string label, bool selected, float height = 26f)
        {
            return IWUi.SidebarTab(Row(height), label, selected);
        }

        public static bool DrawSidebarTab(string label, bool selected, float height, Color? tint)
        {
            return IWUi.SidebarTab(Row(height), label, selected);
        }

        public static void Divider(float height)
        {
            Rect rect = GUILayoutUtility.GetRect(1f, Mathf.Max(2f, height), GUILayout.ExpandWidth(true));
            IWUi.Divider(new Rect(rect.x, rect.y + rect.height * 0.5f, rect.width, 1f));
        }

        /// <summary>Full IWUi slider row: label on the left, track, value read-out.</summary>
        public static float Slider(string label, float value, float min, float max, string format = "0.00")
        {
            return IWUi.Slider(Row(IWLayout.ControlRowHeight), label, value, min, max, format);
        }

        public static int SliderInt(string label, int value, int min, int max)
        {
            return IWUi.SliderInt(Row(IWLayout.ControlRowHeight), label, value, min, max);
        }

        /// <summary>GUILayout.HorizontalSlider look-alike (for rows that draw their own label).</summary>
        public static float HorizontalSlider(float value, float min, float max, params GUILayoutOption[] options)
        {
            IWStyles.Ensure();
            Rect rect = GUILayoutUtility.GetRect(40f, 20f, options);
            Rect track = new Rect(rect.x, rect.y + (rect.height - 12f) * 0.5f, rect.width, 12f);

            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, IWUi.Fade);
            value = GUI.HorizontalSlider(track, value, min, max, IWStyles.Slider, IWStyles.SliderThumb);
            GUI.color = previous;
            return value;
        }

        public static string TextField(string value, params GUILayoutOption[] options)
        {
            IWStyles.Ensure();
            return GUILayout.TextField(value ?? string.Empty, IWStyles.TextField, options);
        }

        public static string Search(string value, int shown, int total, string placeholder, float height = 26f)
        {
            return IWUi.SearchField(Row(height), value, shown, total, placeholder);
        }

        // ------------------------------------------------------------------
        // Scroll views (themed scrollbars) - for NESTED lists only.
        // The page itself is already scrolled by IWMenu; do not wrap tabs in another one.
        // ------------------------------------------------------------------

        private struct ScrollSkin
        {
            public GUIStyle Vertical, VerticalThumb, Horizontal, HorizontalThumb;
        }

        private static readonly Stack<ScrollSkin> scrollSkins = new Stack<ScrollSkin>();

        public static Vector2 BeginScrollView(Vector2 scroll, params GUILayoutOption[] options)
        {
            IWStyles.Ensure();

            GUISkin skin = GUI.skin;
            scrollSkins.Push(new ScrollSkin
            {
                Vertical = skin.verticalScrollbar,
                VerticalThumb = skin.verticalScrollbarThumb,
                Horizontal = skin.horizontalScrollbar,
                HorizontalThumb = skin.horizontalScrollbarThumb
            });

            skin.verticalScrollbar = IWStyles.VerticalScrollbar;
            skin.verticalScrollbarThumb = IWStyles.VerticalScrollbarThumb;
            skin.horizontalScrollbar = IWStyles.HorizontalScrollbar;
            skin.horizontalScrollbarThumb = IWStyles.HorizontalScrollbarThumb;

            layoutDepth++;
            return GUILayout.BeginScrollView(scroll, false, false, options);
        }

        public static void EndScrollView()
        {
            CloseCardBelow();
            GUILayout.EndScrollView();
            layoutDepth--;

            if (scrollSkins.Count == 0)
                return;

            ScrollSkin saved = scrollSkins.Pop();
            GUISkin skin = GUI.skin;
            skin.verticalScrollbar = saved.Vertical;
            skin.verticalScrollbarThumb = saved.VerticalThumb;
            skin.horizontalScrollbar = saved.Horizontal;
            skin.horizontalScrollbarThumb = saved.HorizontalThumb;
        }

        // ------------------------------------------------------------------
        // Cards
        // ------------------------------------------------------------------
        // Use InsightUi.BeginVertical/EndVertical/BeginHorizontal/EndHorizontal (not GUILayout.*) in
        // code that opens cards: the wrappers close the open card when its column ends.
        // Inside floating windows call BeginWindow(key) first and EndSection() at the end.

        private static readonly Dictionary<string, float> cardHeights = new Dictionary<string, float>();

        private static bool cardOpen;
        private static string cardKey;
        private static float cardStartY;
        private static string pageKey = string.Empty;

        /// <summary>Only needed outside BeginPage (BeginPage sets the key itself).</summary>
        public static void SetPage(string key)
        {
            pageKey = key ?? string.Empty;
            cardOpen = false;
        }

        public static void SectionLabel(string title)
        {
            EndSection();

            Rect start = GUILayoutUtility.GetRect(1f, 0f, GUILayout.ExpandWidth(true));
            cardKey = pageKey + "|" + title;
            cardStartY = start.y;
            cardDepth = layoutDepth;
            cardOpen = true;

            if (Event.current.type == EventType.Repaint)
            {
                float height;
                if (!cardHeights.TryGetValue(cardKey, out height))
                    height = 90f;

                IWUi.Card(new Rect(start.x, start.y, start.width, height), title);
            }

            GUILayout.Space(IWLayout.CardContentTop);
            GUILayout.BeginHorizontal();
            GUILayout.Space(IWLayout.CardInset);
            GUILayout.BeginVertical();
            layoutDepth += 2;
        }

        public static void SectionLabel(string title, Color? accent)
        {
            SectionLabel(title);
        }

        public static void EndSection()
        {
            if (!cardOpen)
                return;

            cardOpen = false;
            layoutDepth -= 2;

            GUILayout.EndVertical();
            GUILayout.Space(IWLayout.CardInset);
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);

            Rect end = GUILayoutUtility.GetRect(1f, 0f, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
                cardHeights[cardKey] = Mathf.Max(IWLayout.CardHeaderHeight + 8f, end.y - cardStartY);

            GUILayout.Space(8f);
        }
    }
}