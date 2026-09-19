using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Окно Server Browser.
    /// ВАЖНО: раньше рисовалось через свой GUILayout.Window(...) с отдельным ID.
    /// Теперь содержимое рисуется из MainController.OnGUI внутри окна MainController
    /// через метод DrawContent() — чтобы окно вело себя как все остальные меню.
    /// </summary>
    public class ServerBrowserWindow
    {
        public bool IsOpen;

        private Vector2 _scroll;
        private string _langFilter = "";
        private string _regionFilter = "";

        public void SetVisible(bool visible) => IsOpen = visible;

        /// <summary>
        /// Рисует только СОДЕРЖИМОЕ. Вызывается из GUI.Window(...),
        /// которое уже создал MainController.OnGUI.
        /// </summary>
        public void DrawContent()
        {
            // ─── БЛОК 1: ТЕКУЩИЕ ДАННЫЕ МАТЧМЕЙКИНГА ───
            UITheme.SectionLabel("Matchmaking Data (real values)");

            GUILayout.BeginVertical("box");
            GUILayout.Label($"Version:      {MatchmakingSpoof.GetRealVersion()}", UITheme.Label);
            GUILayout.Label($"MainLanguage: {MatchmakingSpoof.GetRealLanguage()}", UITheme.Label);
            GUILayout.Label($"Plugins:      {Short(MatchmakingSpoof.GetRealPluginHash(), 40)}", UITheme.Label);
            GUILayout.EndVertical();

            UITheme.Divider(8f);

            // ─── БЛОК 2: OVERRIDE LANGUAGE / PLUGINS ───
            UITheme.SectionLabel("Override on HOST");

            // Язык
            GUILayout.BeginHorizontal();
            bool newLangOv = UITheme.DrawToggleButton(
                MatchmakingSpoof.OverrideLanguage ? "Override Language: ON" : "Override Language: OFF",
                MatchmakingSpoof.OverrideLanguage, 28f);
            if (newLangOv != MatchmakingSpoof.OverrideLanguage) MatchmakingSpoof.OverrideLanguage = newLangOv;

            bool newLangSkip = UITheme.DrawToggleButton(
                MatchmakingSpoof.SkipLanguageFilter ? "Skip Filter: ON" : "Skip Filter: OFF",
                MatchmakingSpoof.SkipLanguageFilter, 28f);
            if (newLangSkip != MatchmakingSpoof.SkipLanguageFilter) MatchmakingSpoof.SkipLanguageFilter = newLangSkip;
            GUILayout.EndHorizontal();

            GUILayout.Label("MainLanguage:", UITheme.Label);
            int col = 0;
            GUILayout.BeginHorizontal();
            foreach (var lang in MatchmakingSpoof.KnownLanguages)
            {
                bool sel = MatchmakingSpoof.SpoofLanguage == lang;
                GUI.backgroundColor = sel ? UITheme.Accent : Color.gray;
                if (UITheme.DrawButton(lang, 24f)) MatchmakingSpoof.SpoofLanguage = lang;
                GUI.backgroundColor = Color.gray;

                col++;
                if (col % 5 == 0)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Label($"Selected: {MatchmakingSpoof.SpoofLanguage}", UITheme.Header);

            UITheme.Divider(5f);

            // Плагины
            GUILayout.BeginHorizontal();
            bool newPlugOv = UITheme.DrawToggleButton(
                MatchmakingSpoof.OverridePlugins ? "Override Plugins: ON" : "Override Plugins: OFF",
                MatchmakingSpoof.OverridePlugins, 28f);
            if (newPlugOv != MatchmakingSpoof.OverridePlugins) MatchmakingSpoof.OverridePlugins = newPlugOv;

            bool newPlugSkip = UITheme.DrawToggleButton(
                MatchmakingSpoof.SkipPluginsFilter ? "Skip Filter: ON" : "Skip Filter: OFF",
                MatchmakingSpoof.SkipPluginsFilter, 28f);
            if (newPlugSkip != MatchmakingSpoof.SkipPluginsFilter) MatchmakingSpoof.SkipPluginsFilter = newPlugSkip;
            GUILayout.EndHorizontal();

            GUILayout.Label("Plugin Hash:", UITheme.Label);
            MatchmakingSpoof.SpoofPluginHash = GUILayout.TextField(
                MatchmakingSpoof.SpoofPluginHash ?? "", GUILayout.Height(26));

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("🧹 Clear", 26f)) MatchmakingSpoof.SpoofPluginHash = "";
            if (UITheme.DrawButton("📋 Copy real", 26f))
                GUIUtility.systemCopyBuffer = MatchmakingSpoof.GetRealPluginHash();
            if (UITheme.DrawButton("📥 Paste real", 26f))
                MatchmakingSpoof.SpoofPluginHash = MatchmakingSpoof.GetRealPluginHash();
            GUILayout.EndHorizontal();

            UITheme.Divider(10f);

            // ─── БЛОК 3: СЕРВЕР-БРАУЗЕР ───
            UITheme.SectionLabel("Server Browser");

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("🔄 Refresh", 30f)) LobbyBrowser.Refresh();
            bool newOnlyPlayers = UITheme.DrawToggleButton(
                LobbyBrowser.OnlyWithPlayers ? "Only with players: ON" : "Only with players: OFF",
                LobbyBrowser.OnlyWithPlayers, 30f);
            if (newOnlyPlayers != LobbyBrowser.OnlyWithPlayers) LobbyBrowser.OnlyWithPlayers = newOnlyPlayers;

            bool newOnlyRegion = UITheme.DrawToggleButton(
                LobbyBrowser.OnlyCurrentRegion ? "Only my region: ON" : "Only my region: OFF",
                LobbyBrowser.OnlyCurrentRegion, 30f);
            if (newOnlyRegion != LobbyBrowser.OnlyCurrentRegion) LobbyBrowser.OnlyCurrentRegion = newOnlyRegion;
            GUILayout.EndHorizontal();

            if (LobbyBrowser.IsRefreshing)
            {
                GUI.color = Color.yellow;
                GUILayout.Label("Loading...", UITheme.Label);
                GUI.color = Color.white;
            }

            if (!string.IsNullOrEmpty(LobbyBrowser.LastError))
            {
                GUI.color = Color.red;
                GUILayout.Label($"Error: {LobbyBrowser.LastError}", UITheme.Label);
                GUI.color = Color.white;
            }

            GUILayout.Label($"Found: {LobbyBrowser.Lobbies.Count}", UITheme.Header);

            // Фильтры по строке
            GUILayout.BeginHorizontal();
            GUILayout.Label("Lang:", UITheme.Label, GUILayout.Width(40));
            _langFilter = GUILayout.TextField(_langFilter ?? "", GUILayout.Width(100));
            GUILayout.Label("Region:", UITheme.Label, GUILayout.Width(50));
            _regionFilter = GUILayout.TextField(_regionFilter ?? "", GUILayout.Width(100));
            GUILayout.EndHorizontal();

            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(220));
            foreach (var lobby in LobbyBrowser.Lobbies)
            {
                if (!string.IsNullOrEmpty(_langFilter) &&
                    (lobby.Language == null || !lobby.Language.ToLower().Contains(_langFilter.ToLower())))
                    continue;
                if (!string.IsNullOrEmpty(_regionFilter) &&
                    (lobby.Region == null || !lobby.Region.ToLower().Contains(_regionFilter.ToLower())))
                    continue;

                GUI.color = lobby.PlayerCount >= 2 ? Color.green : Color.white;
                if (UITheme.DrawButton(lobby.DisplayName, 26f))
                    LobbyBrowser.Join(lobby.LobbyId);
                GUI.color = Color.white;
            }
            GUILayout.EndScrollView();

            if (UITheme.DrawButton("🎯 Join Best (most players)", 30f))
            {
                if (LobbyBrowser.Lobbies.Count > 0)
                    LobbyBrowser.Join(LobbyBrowser.Lobbies[0].LobbyId);
            }
        }

        private static string Short(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "—";
            return s.Length <= max ? s : s.Substring(0, max) + "…";
        }
    }
}