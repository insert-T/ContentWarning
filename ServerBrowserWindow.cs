using System;
using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Компактное содержимое Server Browser.
    /// Окно создаётся MainController, этот класс рисует только content.
    ///
    /// Дизайн:
    /// - основной экран максимально чистый;
    /// - расширенные настройки открываются через шестерёнки;
    /// - toggle-тексты без ON/OFF, состояние показывается цветом UITheme;
    /// - кнопки UITheme.DrawButton оборачиваются фиксированной шириной,
    ///   чтобы они не растягивались на весь контейнер.
    /// </summary>
    public class ServerBrowserWindow
    {
        public bool IsOpen;

        private Vector2 _scroll;
        private string _langFilter = "";
        private string _regionFilter = "";

        private bool _showBrowserSettings = false;
        private bool _showMatchmakingSettings = false;

        private GUIStyle _mutedStyle;
        private GUIStyle _valueStyle;
        private GUIStyle _statCaptionStyle;
        private GUIStyle _statValueStyle;
        private GUIStyle _searchStyle;
        private GUIStyle _roomRowStyle;
        private GUIStyle _roomMetaStyle;
        private GUIStyle _errorStyle;

        private bool _stylesReady;

        public void SetVisible(bool visible)
        {
            IsOpen = visible;
        }

        private void EnsureStyles()
        {
            if (_stylesReady)
                return;

            _mutedStyle = new GUIStyle(UITheme.Label)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _mutedStyle.normal.textColor = UITheme.TextMuted;

            _valueStyle = new GUIStyle(UITheme.Label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _valueStyle.normal.textColor = UITheme.TextHeader;

            _statCaptionStyle = new GUIStyle(UITheme.Label)
            {
                fontSize = 8,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _statCaptionStyle.normal.textColor = UITheme.TextMuted;

            _statValueStyle = new GUIStyle(UITheme.Label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _statValueStyle.normal.textColor = UITheme.TextHeader;

            _searchStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(8, 8, 3, 3),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _searchStyle.normal.textColor = UITheme.TextHeader;

            _roomRowStyle = new GUIStyle(UITheme.Label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _roomRowStyle.normal.textColor = UITheme.TextHeader;

            _roomMetaStyle = new GUIStyle(UITheme.Label)
            {
                fontSize = 8,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _roomMetaStyle.normal.textColor = UITheme.TextMuted;

            _errorStyle = new GUIStyle(_mutedStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _errorStyle.normal.textColor = new Color(1f, 0.42f, 0.45f, 1f);

            _stylesReady = true;
        }

        private bool DrawCompactButton(string label, float width, float height = 27f)
        {
            GUILayout.BeginVertical(GUILayout.Width(width));
            bool clicked = UITheme.DrawButton(label, height);
            GUILayout.EndVertical();
            return clicked;
        }

        private bool DrawCompactToggle(string label, bool value, float width, float height = 27f)
        {
            GUILayout.BeginVertical(GUILayout.Width(width));
            bool result = UITheme.DrawToggleButton(label, value, height);
            GUILayout.EndVertical();
            return result;
        }

        private bool DrawGearButton(bool active, float size = 24f)
        {
            Rect rect = GUILayoutUtility.GetRect(
                size,
                size,
                GUILayout.Width(size),
                GUILayout.Height(size)
            );

            bool hover = rect.Contains(Event.current.mousePosition);

            Color oldColor = GUI.color;

            if (active)
                GUI.color = new Color(0.18f, 0.32f, 0.58f, 0.20f);
            else if (hover)
                GUI.color = new Color(0.08f, 0.13f, 0.22f, 0.58f);
            else
                GUI.color = new Color(0.04f, 0.07f, 0.12f, 0.44f);

            GUI.DrawTexture(rect, Texture2D.whiteTexture);

            GUI.color = active
                ? UITheme.Accent
                : new Color(0.33f, 0.42f, 0.56f, 0.78f);

            GUI.DrawTexture(
                new Rect(rect.x, rect.y, 2f, rect.height),
                Texture2D.whiteTexture
            );

            float cx = rect.center.x;
            float cy = rect.center.y;
            float t = 1.5f;

            GUI.DrawTexture(new Rect(cx - 1f, rect.y + 4f, 2f, 5f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1f, rect.yMax - 9f, 2f, 5f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x + 4f, cy - 1f, 5f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.xMax - 9f, cy - 1f, 5f, 2f), Texture2D.whiteTexture);

            GUI.DrawTexture(new Rect(cx - 5f, cy - t * 0.5f, 10f, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - t * 0.5f, cy - 5f, t, 10f), Texture2D.whiteTexture);

            bool clicked = Event.current.type == EventType.MouseUp && hover;
            if (clicked)
                Event.current.Use();

            GUI.color = oldColor;
            return clicked;
        }

        private void DrawSectionHeader(string title, string subtitle = null)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(28f));

            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.Label(title, UITheme.Header, GUILayout.Height(17f));

            if (!string.IsNullOrEmpty(subtitle))
                GUILayout.Label(subtitle, _mutedStyle, GUILayout.Height(11f));

            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
        }

        private void DrawStat(string caption, string value, float width)
        {
            GUILayout.BeginVertical(GUILayout.Width(width));
            GUILayout.Label(caption.ToUpperInvariant(), _statCaptionStyle, GUILayout.Height(11f));
            GUILayout.Label(value, _statValueStyle, GUILayout.Height(16f));
            GUILayout.EndVertical();
        }

        private void DrawValueRow(string label, string value, float labelWidth = 76f)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(19f));
            GUILayout.Label(label, _mutedStyle, GUILayout.Width(labelWidth));
            GUILayout.Label(value, _valueStyle, GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// Рисует только содержимое. MainController уже отвечает за внешнее окно.
        /// </summary>
        public void DrawContent()
        {
            EnsureStyles();
            UITheme.EnsureInitialized();

            GUILayout.BeginVertical();

            // ============================================================
            // HEADER
            // ============================================================
            GUILayout.BeginHorizontal(GUILayout.Height(35f));

            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.Label("SERVER BROWSER", UITheme.Header, GUILayout.Height(19f));
            GUILayout.Label(
                "Browse public rooms and configure matchmaking overrides.",
                _mutedStyle,
                GUILayout.Height(13f)
            );
            GUILayout.EndVertical();

            GUILayout.FlexibleSpace();

            if (DrawCompactButton("Refresh", 74f, 26f))
                LobbyBrowser.Refresh();

            GUILayout.Space(4f);

            if (DrawGearButton(_showBrowserSettings))
                _showBrowserSettings = !_showBrowserSettings;

            GUILayout.EndHorizontal();

            UITheme.Divider(6f);

            // ============================================================
            // MATCHMAKING SUMMARY
            // ============================================================
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));

            DrawValueRow("VERSION", MatchmakingSpoof.GetRealVersion());
            DrawValueRow("LANGUAGE", MatchmakingSpoof.GetRealLanguage());
            DrawValueRow("PLUGINS", Short(MatchmakingSpoof.GetRealPluginHash(), 38));

            GUILayout.EndVertical();

            GUILayout.Space(6f);

            if (DrawGearButton(_showMatchmakingSettings))
                _showMatchmakingSettings = !_showMatchmakingSettings;

            GUILayout.EndHorizontal();

            // ============================================================
            // MATCHMAKING SETTINGS — hidden behind gear
            // ============================================================
            if (_showMatchmakingSettings)
            {
                UITheme.Divider(5f);
                DrawMatchmakingSettings();
            }

            UITheme.Divider(7f);

            // ============================================================
            // BROWSER TOOLBAR
            // ============================================================
            GUILayout.BeginHorizontal(GUILayout.Height(29f));

            GUILayout.Label("LOBBIES", UITheme.Header, GUILayout.Width(70f), GUILayout.Height(20f));
            GUILayout.Label(
                LobbyBrowser.IsRefreshing ? "Refreshing..." : $"{LobbyBrowser.Lobbies.Count} found",
                _mutedStyle,
                GUILayout.Width(100f),
                GUILayout.Height(20f)
            );

            GUILayout.FlexibleSpace();

            GUILayout.Label("Language", _mutedStyle, GUILayout.Width(49f), GUILayout.Height(20f));
            _langFilter = GUILayout.TextField(
                _langFilter ?? "",
                _searchStyle,
                GUILayout.Width(92f),
                GUILayout.Height(22f)
            );

            GUILayout.EndHorizontal();

            // Avoid two visible filter fields when advanced browser settings are open:
            // the same language value remains shared with the advanced controls.
            if (_showBrowserSettings)
            {
                UITheme.Divider(3f);
                DrawBrowserSettings();
            }

            if (!string.IsNullOrEmpty(LobbyBrowser.LastError))
            {
                GUILayout.Space(3f);
                GUILayout.Label("Error: " + LobbyBrowser.LastError, _errorStyle, GUILayout.Height(18f));
            }

            UITheme.Divider(5f);

            // ============================================================
            // ROOM LIST
            // ============================================================
            _scroll = GUILayout.BeginScrollView(
                _scroll,
                GUILayout.ExpandHeight(true)
            );

            int visibleCount = 0;

            foreach (var lobby in LobbyBrowser.Lobbies)
            {
                if (!MatchesLanguageAndRegion(lobby.Language, lobby.Region))
                    continue;

                visibleCount++;

                bool hasPlayers = lobby.PlayerCount >= 2;
                string displayName = string.IsNullOrEmpty(lobby.DisplayName)
                    ? "Unnamed Room"
                    : lobby.DisplayName;

                GUILayout.BeginHorizontal(GUILayout.Height(42f));

                Color oldColor = GUI.color;
                GUI.color = hasPlayers
                    ? new Color(0.25f, 0.78f, 0.52f, 0.80f)
                    : new Color(0.24f, 0.32f, 0.46f, 0.65f);

                Rect accentRect = GUILayoutUtility.GetRect(
                    2f,
                    30f,
                    GUILayout.Width(2f),
                    GUILayout.Height(30f)
                );
                GUI.DrawTexture(accentRect, Texture2D.whiteTexture);
                GUI.color = oldColor;

                GUILayout.Space(7f);

                GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                GUILayout.Label(displayName, _roomRowStyle, GUILayout.Height(17f));

                string meta = string.Format(
                    "{0}  •  {1}  •  {2} player{3}",
                    string.IsNullOrEmpty(lobby.Language) ? "—" : lobby.Language,
                    string.IsNullOrEmpty(lobby.Region) ? "—" : lobby.Region,
                    lobby.PlayerCount,
                    lobby.PlayerCount == 1 ? "" : "s"
                );

                GUILayout.Label(meta, _roomMetaStyle, GUILayout.Height(12f));
                GUILayout.EndVertical();

                GUILayout.Space(8f);

                if (DrawCompactButton("Join", 62f, 25f))
                    LobbyBrowser.Join(lobby.LobbyId);

                GUILayout.EndHorizontal();
                UITheme.Divider(2f);
            }

            if (visibleCount == 0)
            {
                GUILayout.Space(26f);
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                GUILayout.Label(
                    LobbyBrowser.IsRefreshing ? "Loading rooms..." : "No matching rooms",
                    _mutedStyle,
                    GUILayout.Width(180f),
                    GUILayout.Height(20f)
                );
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();

            GUILayout.EndVertical();
        }

        private void DrawMatchmakingSettings()
        {
            DrawSectionHeader("MATCHMAKING", "Host-side compatibility overrides.");

            GUILayout.BeginHorizontal();

            bool newLangOv = DrawCompactToggle(
                "Language Override",
                MatchmakingSpoof.OverrideLanguage,
                155f,
                27f
            );
            if (newLangOv != MatchmakingSpoof.OverrideLanguage)
                MatchmakingSpoof.OverrideLanguage = newLangOv;

            GUILayout.Space(4f);

            bool newLangSkip = DrawCompactToggle(
                "Skip Language",
                MatchmakingSpoof.SkipLanguageFilter,
                135f,
                27f
            );
            if (newLangSkip != MatchmakingSpoof.SkipLanguageFilter)
                MatchmakingSpoof.SkipLanguageFilter = newLangSkip;

            GUILayout.Space(4f);

            bool newPlugOv = DrawCompactToggle(
                "Plugin Override",
                MatchmakingSpoof.OverridePlugins,
                145f,
                27f
            );
            if (newPlugOv != MatchmakingSpoof.OverridePlugins)
                MatchmakingSpoof.OverridePlugins = newPlugOv;

            GUILayout.Space(4f);

            bool newPlugSkip = DrawCompactToggle(
                "Skip Plugins",
                MatchmakingSpoof.SkipPluginsFilter,
                125f,
                27f
            );
            if (newPlugSkip != MatchmakingSpoof.SkipPluginsFilter)
                MatchmakingSpoof.SkipPluginsFilter = newPlugSkip;

            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            GUILayout.Label("LANGUAGE", _statCaptionStyle, GUILayout.Height(12f));

            GUILayout.BeginHorizontal();
            int languageIndex = 0;
            foreach (string language in MatchmakingSpoof.KnownLanguages)
            {
                bool selected = MatchmakingSpoof.SpoofLanguage == language;

                if (DrawLanguageButton(language, selected, 72f, 24f))
                    MatchmakingSpoof.SpoofLanguage = language;

                GUILayout.Space(4f);
                languageIndex++;

                if (languageIndex % 5 == 0)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            GUILayout.BeginHorizontal();
            GUILayout.Label("PLUGIN HASH", _statCaptionStyle, GUILayout.Width(74f), GUILayout.Height(22f));
            MatchmakingSpoof.SpoofPluginHash = GUILayout.TextField(
                MatchmakingSpoof.SpoofPluginHash ?? "",
                _searchStyle,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(22f)
            );
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (DrawCompactButton("Clear", 58f, 24f))
                MatchmakingSpoof.SpoofPluginHash = "";

            GUILayout.Space(4f);

            if (DrawCompactButton("Copy Real", 72f, 24f))
                GUIUtility.systemCopyBuffer = MatchmakingSpoof.GetRealPluginHash();

            GUILayout.Space(4f);

            if (DrawCompactButton("Paste Real", 72f, 24f))
                MatchmakingSpoof.SpoofPluginHash = MatchmakingSpoof.GetRealPluginHash();

            GUILayout.EndHorizontal();
        }

        private void DrawBrowserSettings()
        {
            DrawSectionHeader("FILTERS", "Optional filters for the room list.");

            GUILayout.BeginHorizontal();

            bool newOnlyPlayers = DrawCompactToggle(
                "Only players",
                LobbyBrowser.OnlyWithPlayers,
                120f,
                27f
            );
            if (newOnlyPlayers != LobbyBrowser.OnlyWithPlayers)
                LobbyBrowser.OnlyWithPlayers = newOnlyPlayers;

            GUILayout.Space(4f);

            bool newOnlyRegion = DrawCompactToggle(
                "My region",
                LobbyBrowser.OnlyCurrentRegion,
                105f,
                27f
            );
            if (newOnlyRegion != LobbyBrowser.OnlyCurrentRegion)
                LobbyBrowser.OnlyCurrentRegion = newOnlyRegion;

            GUILayout.Space(12f);

            GUILayout.Label("REGION", _statCaptionStyle, GUILayout.Width(43f), GUILayout.Height(22f));
            _regionFilter = GUILayout.TextField(
                _regionFilter ?? "",
                _searchStyle,
                GUILayout.Width(100f),
                GUILayout.Height(22f)
            );

            GUILayout.EndHorizontal();
        }

        private bool DrawLanguageButton(string label, bool selected, float width, float height)
        {
            Color old = GUI.backgroundColor;
            GUI.backgroundColor = selected ? UITheme.Accent : Color.gray;

            bool clicked = DrawCompactButton(label, width, height);

            GUI.backgroundColor = old;
            return clicked;
        }

        private bool MatchesLanguageAndRegion(string language, string region)
        {
            if (!string.IsNullOrEmpty(_langFilter))
            {
                language = language ?? "";
                if (language.IndexOf(_langFilter, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }

            if (!string.IsNullOrEmpty(_regionFilter))
            {
                region = region ?? "";
                if (region.IndexOf(_regionFilter, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }

            return true;
        }

        private static string Short(string value, int max)
        {
            if (string.IsNullOrEmpty(value))
                return "—";

            if (value.Length <= max)
                return value;

            return value.Substring(0, max) + "…";
        }
    }
}
