using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

namespace ContentWarning
{
    public static class LobbyBrowser
    {
        public class LobbyEntry
        {
            public CSteamID LobbyId;
            public string SteamId;
            public string GameVersion;
            public string Region;
            public string Language;
            public int PlayerCount;
            public int MaxPlayers;

            public string DisplayName
            {
                get
                {
                    string shortId = string.IsNullOrEmpty(SteamId) ? "?" :
                        (SteamId.Length > 8 ? SteamId.Substring(0, 8) : SteamId);
                    return $"{shortId} · {Language} · {Region} · {PlayerCount}/{MaxPlayers}";
                }
            }
        }

        public static List<LobbyEntry> Lobbies { get; private set; } = new List<LobbyEntry>();
        public static bool IsRefreshing { get; private set; }
        public static string LastError { get; private set; }
        public static bool OnlyWithPlayers { get; set; } = true;
        public static bool OnlyCurrentRegion { get; set; } = false;

        private static CallResult<LobbyMatchList_t> _matchListResult;
        private static bool _isJoining;

        // ============================================================
        //  REFRESH
        // ============================================================
        public static void Refresh()
        {
            if (IsRefreshing) return;
            IsRefreshing = true;
            LastError = null;
            Lobbies.Clear();

            try
            {
                if (_matchListResult == null)
                    _matchListResult = CallResult<LobbyMatchList_t>.Create(OnMatchListReceived);

                SteamMatchmaking.AddRequestLobbyListStringFilter(
                    "ContentWarningVersion", GetMatchmakingVersionSafe(),
                    ELobbyComparison.k_ELobbyComparisonEqual);

                SteamMatchmaking.AddRequestLobbyListResultCountFilter(100);
                SteamMatchmaking.AddRequestLobbyListDistanceFilter(
                    ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);

                SteamAPICall_t call = SteamMatchmaking.RequestLobbyList();
                _matchListResult.Set(call, null);
            }
            catch (Exception ex)
            {
                IsRefreshing = false;
                LastError = ex.Message;
                MainController.logger.LogError($"[LobbyBrowser] Refresh error: {ex.Message}");
            }
        }

        private static void OnMatchListReceived(LobbyMatchList_t result, bool biofailure)
        {
            try
            {
                if (biofailure) { LastError = "Steam biofail"; return; }

                Lobbies.Clear();
                string myRegion = PhotonNetwork.CloudRegion;

                for (uint i = 0; i < result.m_nLobbiesMatching; i++)
                {
                    CSteamID lobbyId = SteamMatchmaking.GetLobbyByIndex((int)i);
                    if (lobbyId == CSteamID.Nil) continue;

                    int players = SteamMatchmaking.GetNumLobbyMembers(lobbyId);
                    int max = SteamMatchmaking.GetLobbyMemberLimit(lobbyId);

                    if (OnlyWithPlayers && players <= 0) continue;

                    string region = SteamMatchmaking.GetLobbyData(lobbyId, "PhotonRegion");
                    if (OnlyCurrentRegion && !string.IsNullOrEmpty(myRegion) && region != myRegion) continue;

                    Lobbies.Add(new LobbyEntry
                    {
                        LobbyId = lobbyId,
                        SteamId = lobbyId.ToString(),
                        GameVersion = SteamMatchmaking.GetLobbyData(lobbyId, "ContentWarningVersion"),
                        Region = region,
                        Language = SteamMatchmaking.GetLobbyData(lobbyId, "MainLanguage"),
                        PlayerCount = players,
                        MaxPlayers = max,
                    });
                }

                Lobbies.Sort((a, b) => b.PlayerCount.CompareTo(a.PlayerCount));
                MainController.logger.LogInfo($"[LobbyBrowser] Найдено лобби: {Lobbies.Count}");
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                MainController.logger.LogError($"[LobbyBrowser] OnMatchListReceived: {ex.Message}");
            }
            finally { IsRefreshing = false; }
        }

        public static void Join(CSteamID lobbyId)
        {
            if (_isJoining)
            {
                MainController.logger.LogInfo("[LobbyBrowser] Уже подключаемся, игнорируем клик.");
                return;
            }

            _isJoining = true;
            LastError = null;

            MainController.logger.LogInfo($"[LobbyBrowser] Запускаем подключение к лобби {lobbyId}...");

            // ← ВОТ ЭТО ОТКРЫВАЕТ ОКНО
            MainController.ShowConnecting("Подготовка...");
            MainController.UpdateConnecting(0.02f, "Подготовка...", $"Lobby: {lobbyId}");

            try
            {
                var hook = ServerBrowserHook.Instance;
                if (hook == null)
                {
                    Fail("ServerBrowserHook not created");
                    MainController.HideConnecting();
                    return;
                }

                MainController.ActiveJoinCoroutine = hook.StartCoroutine(JoinCoroutine(lobbyId));
            }
            catch (Exception ex)
            {
                Fail(ex.Message);
                MainController.HideConnecting();
            }
        }

        private static IEnumerator JoinCoroutine(CSteamID lobbyId)
        {
            try
            {
                const float TIMEOUT = 30f;
                float elapsed = 0f;

                // Шаг 1 — ждём MainMenuHandler
                MainController.UpdateConnecting(0.05f, "Поиск MainMenuHandler...", "");
                MainMenuHandler mm = null;
                while (mm == null && elapsed < TIMEOUT)
                {
                    mm = UnityEngine.Object.FindObjectOfType<MainMenuHandler>();
                    if (mm == null) { elapsed += 0.1f; yield return new WaitForSeconds(0.1f); }
                }
                if (mm == null) { Fail("MainMenuHandler not found"); yield break; }

                // Шаг 2 — проверка лобби
                MainController.UpdateConnecting(0.10f, "Проверка лобби...", $"Lobby: {lobbyId}");
                if (!IsLobbyAlive(lobbyId))
                {
                    Fail("Lobby is closed / no longer exists");
                    Notification.Info("Lobby", "This lobby is no longer available", NotificationDuration.med);
                    yield break;
                }

                // Шаг 3 — сброс Photon при необходимости
                var state = PhotonNetwork.NetworkClientState;
                if (state != ClientState.Disconnected && state != ClientState.PeerCreated)
                {
                    MainController.UpdateConnecting(0.15f, "Сброс Photon...", $"Было: {state}");
                    try { PhotonNetwork.Disconnect(); } catch { }

                    elapsed = 0f;
                    while (PhotonNetwork.NetworkClientState != ClientState.Disconnected
                           && PhotonNetwork.NetworkClientState != ClientState.PeerCreated
                           && elapsed < 5f)
                    {
                        elapsed += 0.1f;
                        yield return new WaitForSeconds(0.1f);
                    }
                }

                // Шаг 4 — PhotonAuth lookup
                MainController.UpdateConnecting(0.20f, "Получение PhotonAuth...", "");
                object photonAuth = null;
                Exception authEx = null;
                try
                {
                    Type authMgrType = FindType("Portningsbolaget.Photon.PhotonAuthManager")
                                       ?? FindType("PhotonAuthManager");
                    if (authMgrType == null) { Fail("PhotonAuthManager not found"); yield break; }

                    var prop = authMgrType.GetProperty("PhotonAuth",
                        BindingFlags.Public | BindingFlags.Static | BindingFlags.NonPublic);
                    if (prop != null) photonAuth = prop.GetValue(null);
                    if (photonAuth == null)
                    {
                        var field = authMgrType.GetField("PHOTON_AUTH",
                            BindingFlags.NonPublic | BindingFlags.Static);
                        if (field != null) photonAuth = field.GetValue(null);
                    }
                }
                catch (Exception ex) { authEx = ex; }

                if (authEx != null) { Fail($"PhotonAuth lookup: {authEx.Message}"); yield break; }
                if (photonAuth == null) { Fail("PhotonAuth is null"); yield break; }

                // Шаг 5 — Authenticate
                MainController.UpdateConnecting(0.25f, "Авторизация Steam...", "");
                var onAuth = typeof(MainMenuHandler).GetMethod(
                    "OnPhotonAuthenticated", BindingFlags.NonPublic | BindingFlags.Instance);
                if (onAuth == null) { Fail("OnPhotonAuthenticated not found"); yield break; }

                Action authCallback = () => onAuth.Invoke(mm, null);

                IEnumerator authCoroutine = null;
                Exception authRunEx = null;
                try
                {
                    var authenticateMethod = photonAuth.GetType().GetMethod("Authenticate",
                        BindingFlags.Public | BindingFlags.Instance);
                    if (authenticateMethod == null) { Fail("Authenticate not found"); yield break; }

                    authCoroutine = authenticateMethod.Invoke(
                        photonAuth, new object[] { authCallback }) as IEnumerator;
                }
                catch (Exception ex) { authRunEx = ex; }

                if (authRunEx != null) { Fail($"Authenticate: {authRunEx.Message}"); yield break; }
                if (authCoroutine == null) { Fail("Authenticate returned null"); yield break; }

                mm.StartCoroutine(authCoroutine);

                // Шаг 6 — ждём ConnectedToMasterServer
                MainController.UpdateConnecting(0.35f, "Подключение к Photon...", "ConnectedToMasterServer");
                elapsed = 0f;
                while (PhotonNetwork.NetworkClientState != ClientState.ConnectedToMasterServer
                       && elapsed < TIMEOUT)
                {
                    elapsed += 0.1f;
                    yield return new WaitForSeconds(0.1f);
                }
                if (PhotonNetwork.NetworkClientState != ClientState.ConnectedToMasterServer)
                {
                    Fail($"Photon not ready ({PhotonNetwork.NetworkClientState})");
                    yield break;
                }

                // Шаг 7 — ждём SteamLobbyHandler
                MainController.UpdateConnecting(0.55f, "Подготовка Steam...", "SteamLobbyHandler");
                elapsed = 0f;
                while (MainMenuHandler.SteamLobbyHandler == null && elapsed < 5f)
                {
                    elapsed += 0.1f;
                    yield return new WaitForSeconds(0.1f);
                }
                if (MainMenuHandler.SteamLobbyHandler == null)
                {
                    Fail("SteamLobbyHandler not created");
                    yield break;
                }

                // Шаг 8 — Leave старого лобби
                CSteamID current = CSteamID.Nil;
                try
                {
                    current = GetCurrentSteamLobbyId();
                    if (current != CSteamID.Nil)
                    {
                        MainController.UpdateConnecting(0.65f, "Выход из старого лобби...", $"{current}");
                        MainMenuHandler.SteamLobbyHandler.LeaveLobby();
                    }
                }
                catch (Exception ex)
                {
                    MainController.logger.LogWarning($"[LobbyBrowser] LeaveLobby: {ex.Message}");
                    current = CSteamID.Nil;
                }

                if (current != CSteamID.Nil)
                {
                    elapsed = 0f;
                    while (GetCurrentSteamLobbyId() != CSteamID.Nil && elapsed < 2f)
                    {
                        elapsed += 0.05f;
                        yield return new WaitForSeconds(0.05f);
                    }
                }

                // Шаг 9 — финальная проверка лобби
                MainController.UpdateConnecting(0.72f, "Проверка лобби...", "");
                if (!IsLobbyAlive(lobbyId))
                {
                    Fail("Lobby closed before join");
                    Notification.Info("Lobby", "This lobby is no longer available", NotificationDuration.med);
                    yield break;
                }

                // Шаг 10 — JoinLobby
                MainController.UpdateConnecting(0.78f, "Подключение к Steam-лобби...", $"{lobbyId}");
                bool joinOk = false;
                Exception joinEx = null;
                try
                {
                    MainMenuHandler.SteamLobbyHandler.JoinLobby(lobbyId);
                    joinOk = true;
                }
                catch (Exception ex) { joinEx = ex; }

                if (!joinOk) { Fail($"JoinLobby: {joinEx?.Message}"); yield break; }

                // Шаг 11 — ждём Photon JoinRoom
                MainController.UpdateConnecting(0.85f, "Вход в Photon-комнату...", "");
                elapsed = 0f;
                const float JOIN_TIMEOUT = 20f;
                while (elapsed < JOIN_TIMEOUT)
                {
                    if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
                    {
                        MainController.UpdateConnecting(1f, "Готово!", $"Комната: {PhotonNetwork.CurrentRoom.Name}");
                        yield return new WaitForSeconds(0.4f);
                        yield break;
                    }

                    if (PhotonNetwork.NetworkClientState == ClientState.Disconnected
                        || PhotonNetwork.NetworkClientState == ClientState.PeerCreated)
                    {
                        Fail("Join failed (lobby closed or denied)");
                        Notification.Info("Lobby", "Failed to join lobby", NotificationDuration.med);
                        yield break;
                    }

                    elapsed += 0.1f;
                    yield return new WaitForSeconds(0.1f);
                }

                MainController.logger.LogWarning("[LobbyBrowser] ⚠ Join timeout.");
                LastError = "Join timeout";
            }
            finally
            {
                _isJoining = false;
                MainController.ActiveJoinCoroutine = null;

                // Скрываем окно подключения
                MainController.HideConnecting();
            }
        }

        private static CSteamID GetCurrentSteamLobbyId()
        {
            try
            {
                if (MainMenuHandler.SteamLobbyHandler == null) return CSteamID.Nil;

                var f = typeof(SteamLobbyHandler).GetField("m_CurrentLobby",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (f != null)
                {
                    object v = f.GetValue(MainMenuHandler.SteamLobbyHandler);
                    if (v is CSteamID id) return id;
                }
            }
            catch { }
            return CSteamID.Nil;
        }

        private static bool IsLobbyAlive(CSteamID lobbyId)
        {
            try
            {
                SteamMatchmaking.RequestLobbyData(lobbyId);

                int members = SteamMatchmaking.GetNumLobbyMembers(lobbyId);
                int max = SteamMatchmaking.GetLobbyMemberLimit(lobbyId);

                if (max <= 0 && members <= 0) return false;
                if (members >= max && max > 0) return false;

                return true;
            }
            catch (Exception ex)
            {
                MainController.logger.LogWarning($"[LobbyBrowser] IsLobbyAlive: {ex.Message}");
                return false;
            }
        }

        private static void Fail(string reason)
        {
            LastError = reason;
            _isJoining = false;
            MainController.logger.LogError($"[LobbyBrowser] Join fail: {reason}");
        }

        // ============================================================
        //  Утилиты
        // ============================================================
        private static string GetMatchmakingVersionSafe()
        {
            try
            {
                Type t = FindType("Portningsbolaget.PlatformsConfig") ?? FindType("PlatformsConfig");
                if (t == null) return "unknown";
                var m = t.GetMethod("GetMatchmakingVersion",
                    BindingFlags.Public | BindingFlags.Static | BindingFlags.NonPublic);
                return m?.Invoke(null, null)?.ToString() ?? "unknown";
            }
            catch { return "unknown"; }
        }

        private static Type FindType(string name)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    var t = asm.GetType(name, false);
                    if (t != null) return t;
                }
                catch { }
            }
            return null;
        }
       

        /// <summary>
        /// Вызывается из MainController, когда пользователь нажал «Отмена».
        /// </summary>
        public static void CancelJoin()
        {
            MainController.logger.LogWarning("[LobbyBrowser] Join отменён пользователем");

            if (MainController.ActiveJoinCoroutine != null)
            {
                var hook = ServerBrowserHook.Instance;
                if (hook != null)
                    hook.StopCoroutine(MainController.ActiveJoinCoroutine);
                MainController.ActiveJoinCoroutine = null;
            }

            _isJoining = false;
            LastError = "Cancelled";
        }

    }
}