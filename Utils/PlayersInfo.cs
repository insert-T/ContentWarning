using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ContentWarning
{
    public static class PlayerInfoManager
    {
        // ============================================================
        //  ОСНОВНЫЕ МЕТОДЫ
        // ============================================================

        /// <summary>
        /// Получить максимально полную информацию об игроке
        /// </summary>
        /// <summary>
        /// Получить максимально полную информацию об игроке (только то, что реально доступно)
        /// </summary>
        public static string GetFullPlayerInfo(Player player)
        {
            if (player == null) return "❌ Player is null!";

            try
            {
                // Основная информация
                string playerName = MainController.GetPlayerName(player);
                bool isLocal = player == Player.localPlayer;
                bool isAI = player.ai;

                // Photon информация
                PhotonView view = player.refs?.view;
                int actorNumber = view != null ? view.OwnerActorNr : -1;
                string userId = view != null && view.Controller != null ? view.Controller.UserId : "Unknown";
                string nickName = view != null && view.Controller != null ? view.Controller.NickName : "Unknown";

                // Steam ID
                string steamId = GetPlayerSteamID(player);
                string steamProfile = !string.IsNullOrEmpty(steamId) ? $"https://steamcommunity.com/profiles/{steamId}" : "Unknown";

                // Сетевая информация (только то, что доступно)
                int ping = -1;
                string serverAddress = PhotonNetwork.ServerAddress ?? "Unknown";
                string cloudRegion = PhotonNetwork.CloudRegion ?? "Unknown";
                string connectionState = PhotonNetwork.NetworkClientState.ToString();
                string roomName = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom?.Name ?? "Unknown" : "Not in room";
                int roomCount = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom?.PlayerCount ?? 0 : 0;

                try
                {
                    if (view != null && PhotonNetwork.CurrentRoom != null)
                    {
                        var players = PhotonNetwork.CurrentRoom.Players;
                        if (players != null && players.ContainsKey(actorNumber))
                        {
                            var photonPlayer = players[actorNumber];
                            if (photonPlayer != null)
                                ping = -1;
                        }
                    }
                }
                catch { }

                // Информация о GameObject
                int instanceId = player.gameObject.GetInstanceID();
                string tag = player.gameObject.tag;
                string layer = LayerMask.LayerToName(player.gameObject.layer);
                bool active = player.gameObject.activeSelf;
                string parent = player.transform.parent != null ? player.transform.parent.name : "None";
                int childCount = player.transform.childCount;

                // Информация о компонентах
                Component[] components = player.GetComponents<Component>();
                List<string> componentNames = new List<string>();
                foreach (var comp in components)
                {
                    if (comp != null)
                        componentNames.Add(comp.GetType().Name);
                }

                // Photon информация
                string photonViewID = view != null ? view.ViewID.ToString() : "Unknown";
                int photonCreator = view != null ? view.CreatorActorNr : -1;
                bool photonIsMine = view != null && view.IsMine;
                bool isMaster = PhotonNetwork.IsMasterClient && isLocal;

                // Время
                float timePlayed = Time.time;
                float timeSinceStart = Time.realtimeSinceStartup;
                int frameCount = Time.frameCount;
                float fps = 1f / Time.deltaTime;

                // Построение результата
                string result = $"╔═══════════════════════════════════════════════════════╗\n";
                result += $"║              👤 PLAYER FULL INFORMATION                 ║\n";
                result += $"╚═══════════════════════════════════════════════════════╝\n\n";

                // Блок 1: Идентификация
                result += $"┌───────────────────────────────────────────────────────────┐\n";
                result += $"│  🆔 IDENTIFICATION                                       │\n";
                result += $"├───────────────────────────────────────────────────────────┤\n";
                result += $"│  Name:        {playerName}\n";
                result += $"│  Nickname:    {nickName}\n";
                result += $"│  Actor ID:    {actorNumber}\n";
                result += $"│  User ID:     {userId}\n";
                result += $"│  Is Local:    {(isLocal ? "✅ YES" : "❌ NO")}\n";
                result += $"│  Is AI:       {(isAI ? "✅ YES" : "❌ NO")}\n";
                result += $"└───────────────────────────────────────────────────────────┘\n\n";

                // Блок 2: Steam
                result += $"┌───────────────────────────────────────────────────────────┐\n";
                result += $"│  🎮 STEAM                                                │\n";
                result += $"├───────────────────────────────────────────────────────────┤\n";
                result += $"│  Steam ID:    {steamId ?? "❌ Not found"}\n";
                result += $"│  Profile:     {steamProfile}\n";
                result += $"└───────────────────────────────────────────────────────────┘\n\n";

                // Блок 3: Сеть (только доступная информация)
                result += $"┌───────────────────────────────────────────────────────────┐\n";
                result += $"│  🌐 NETWORK                                              │\n";
                result += $"├───────────────────────────────────────────────────────────┤\n";
                result += $"│  Ping:        {(ping >= 0 ? ping.ToString() + " ms" : "❌ Unknown")}\n";
                result += $"│  Server:      {serverAddress}\n";
                result += $"│  Cloud:       {cloudRegion}\n";
                result += $"│  State:       {connectionState}\n";
                result += $"└───────────────────────────────────────────────────────────┘\n\n";

                // Блок 4: Photon
                result += $"┌───────────────────────────────────────────────────────────┐\n";
                result += $"│  📡 PHOTON                                               │\n";
                result += $"├───────────────────────────────────────────────────────────┤\n";
                result += $"│  View ID:     {photonViewID}\n";
                result += $"│  Creator:     {photonCreator}\n";
                result += $"│  Is Mine:     {(photonIsMine ? "✅ YES" : "❌ NO")}\n";
                result += $"│  Room:        {roomName}\n";
                result += $"│  Room Count:  {roomCount}\n";
                result += $"│  Is Master:   {(isMaster ? "✅ YES" : "❌ NO")}\n";
                result += $"└───────────────────────────────────────────────────────────┘\n\n";

                // Блок 5: GameObject
                result += $"┌───────────────────────────────────────────────────────────┐\n";
                result += $"│  📦 GAMEOBJECT                                            │\n";
                result += $"├───────────────────────────────────────────────────────────┤\n";
                result += $"│  Instance ID: {instanceId}\n";
                result += $"│  Active:      {(active ? "✅ YES" : "❌ NO")}\n";
                result += $"│  Tag:         {tag}\n";
                result += $"│  Layer:       {layer}\n";
                result += $"│  Parent:      {parent}\n";
                result += $"│  Children:    {childCount}\n";
                result += $"└───────────────────────────────────────────────────────────┘\n\n";

                // Блок 6: Компоненты
                result += $"┌───────────────────────────────────────────────────────────┐\n";
                result += $"│  ⚙️ COMPONENTS                                           │\n";
                result += $"├───────────────────────────────────────────────────────────┤\n";
                result += $"│  Total: {componentNames.Count}\n";
                foreach (var compName in componentNames)
                {
                    result += $"│  • {compName}\n";
                }
                result += $"└───────────────────────────────────────────────────────────┘\n\n";

                // Блок 7: Статистика
                result += $"┌───────────────────────────────────────────────────────────┐\n";
                result += $"│  📊 STATISTICS                                           │\n";
                result += $"├───────────────────────────────────────────────────────────┤\n";
                result += $"│  Play Time:   {TimeSpan.FromSeconds(timePlayed):hh\\:mm\\:ss}\n";
                result += $"│  Session:     {TimeSpan.FromSeconds(timeSinceStart):hh\\:mm\\:ss}\n";
                result += $"│  Frame:       {frameCount}\n";
                result += $"│  FPS:         {fps.ToString("F0")}\n";
                result += $"└───────────────────────────────────────────────────────────┘\n";

                return result;
            }
            catch (Exception ex)
            {
                return $"❌ Error: {ex.Message}";
            }
        }

        /// <summary>
        /// Получить краткую информацию об игроке для уведомления
        /// </summary>
        public static string GetPlayerInfoShort(Player player)
        {
            if (player == null) return "❌ Player is null!";

            try
            {
                string playerName = MainController.GetPlayerName(player);
                string steamId = GetPlayerSteamID(player);
                bool isLocal = player == Player.localPlayer;
                bool isAI = player.ai;
                int ping = -1;

                try
                {
                    var view = player.refs?.view;
                    if (view != null && view.Controller != null)
                    {
                        var players = PhotonNetwork.CurrentRoom?.Players;
                        if (players != null && players.ContainsKey(view.OwnerActorNr))
                        {
                            var photonPlayer = players[view.OwnerActorNr];
                            if (photonPlayer != null)
                                ping = -1;
                        }
                    }
                }
                catch { }

                return $"👤 {playerName}\n" +
                       $"🆔 {player.refs?.view?.OwnerActorNr ?? -1}\n" +
                       $"🎮 {steamId ?? "❌"}\n" +
                       $"📶 {(ping >= 0 ? ping + "ms" : "Unknown")}\n" +
                       $"{(isLocal ? "🏠 LOCAL" : "")}{(isAI ? "🤖 AI" : "")}";
            }
            catch { return "❌ Error"; }
        }

        // ============================================================
        //  STEAM МЕТОДЫ
        // ============================================================

        /// <summary>
        /// Получить Steam ID игрока
        /// </summary>
        public static string GetPlayerSteamID(Player player)
        {
            if (player == null) return null;

            try
            {
                if (player.refs?.view?.Controller != null)
                {
                    string userId = player.refs.view.Controller.UserId;
                    if (!string.IsNullOrEmpty(userId))
                    {
                        return userId.StartsWith("steam:") ? userId.Replace("steam:", "") : userId;
                    }
                }

                if (PhotonNetwork.CurrentRoom != null)
                {
                    string playerName = MainController.GetPlayerName(player);
                    foreach (var kvp in PhotonNetwork.CurrentRoom.Players)
                    {
                        if (kvp.Value?.NickName == playerName)
                        {
                            string userId = kvp.Value.UserId;
                            if (!string.IsNullOrEmpty(userId))
                            {
                                return userId.StartsWith("steam:") ? userId.Replace("steam:", "") : userId;
                            }
                        }
                    }
                }
            }
            catch { }

            return null;
        }

        /// <summary>
        /// Получить ссылку на Steam профиль
        /// </summary>
        public static string GetPlayerSteamProfileUrl(Player player)
        {
            string steamId = GetPlayerSteamID(player);
            return !string.IsNullOrEmpty(steamId) ? $"https://steamcommunity.com/profiles/{steamId}" : null;
        }

        /// <summary>
        /// Получить Steam ID по имени
        /// </summary>
        public static string GetSteamIDByName(string playerName)
        {
            try
            {
                if (PhotonNetwork.CurrentRoom != null)
                {
                    foreach (var kvp in PhotonNetwork.CurrentRoom.Players)
                    {
                        if (kvp.Value?.NickName == playerName)
                        {
                            string userId = kvp.Value.UserId;
                            if (!string.IsNullOrEmpty(userId))
                            {
                                return userId.StartsWith("steam:") ? userId.Replace("steam:", "") : userId;
                            }
                        }
                    }
                }
            }
            catch { }

            return null;
        }

        // ============================================================
        //  МЕТОДЫ ДЛЯ ВСЕХ ИГРОКОВ
        // ============================================================

        /// <summary>
        /// Получить информацию о всех игроках
        /// </summary>
        public static string GetAllPlayersInfo()
        {
            var handler = PlayerHandler.instance;
            if (handler == null || handler.players.Count == 0)
                return "❌ No players found!";

            string result = $"╔══════════════════════════════════════╗\n";
            result += $"║  👥 ALL PLAYERS ({handler.players.Count})   ║\n";
            result += $"╚══════════════════════════════════════╝\n\n";

            foreach (var player in handler.players)
            {
                if (player != null)
                {
                    string name = MainController.GetPlayerName(player);
                    string steamId = GetPlayerSteamID(player);
                    bool isLocal = player == Player.localPlayer;

                    result += $"┌──────────────────────────────────────────┐\n";
                    result += $"│  {name}{(isLocal ? " (YOU)" : "")}\n";
                    result += $"│  Steam: {steamId ?? "❌"}\n";
                    result += $"└──────────────────────────────────────────┘\n\n";
                }
            }

            return result;
        }

        // ============================================================
        //  МЕТОДЫ ДЛЯ UI
        // ============================================================

        /// <summary>
        /// Скопировать полную информацию об игроке в буфер обмена
        /// </summary>
        public static void CopyFullPlayerInfoToClipboard(Player player)
        {
            if (player == null)
            {
                MainController.logger.LogError("❌ Player is null!");
                return;
            }

            string info = GetFullPlayerInfo(player);
            GUIUtility.systemCopyBuffer = info;

            MainController.logger.LogInfo($"📋 Player info copied to clipboard!");
            Notification.Info("Info", "📋 Player info copied!", NotificationDuration.med);
        }

        /// <summary>
        /// Показать краткую информацию об игроке в уведомлении
        /// </summary>
        public static void ShowPlayerInfo(Player player)
        {
            if (player == null)
            {
                MainController.logger.LogError("❌ Player is null!");
                return;
            }

            string info = GetPlayerInfoShort(player);
            Notification.Info("Player Info", info, NotificationDuration.med);
        }

        /// <summary>
        /// Скопировать информацию о всех игроках в буфер обмена
        /// </summary>
        public static void CopyAllPlayersInfoToClipboard()
        {
            string info = GetAllPlayersInfo();
            GUIUtility.systemCopyBuffer = info;

            MainController.logger.LogInfo($"📋 All players info copied to clipboard!");
            Notification.Info("Players", "📋 All players info copied!", NotificationDuration.med);
        }

        /// <summary>
        /// Открыть Steam профиль игрока
        /// </summary>
        public static void OpenSteamProfile(Player player)
        {
            if (player == null)
            {
                MainController.logger.LogError("❌ Player is null!");
                return;
            }

            string url = GetPlayerSteamProfileUrl(player);
            if (!string.IsNullOrEmpty(url))
            {
                Application.OpenURL(url);
                MainController.logger.LogInfo($"🌐 Opened Steam profile: {url}");
                Notification.Info("Steam", "🌐 Profile opened!", NotificationDuration.sh);
            }
            else
            {
                Notification.Info("❌", "Steam ID not found!", NotificationDuration.med);
            }
        }

        /// <summary>
        /// Скопировать Steam ссылку игрока
        /// </summary>
        public static void CopySteamLink(Player player)
        {
            if (player == null)
            {
                MainController.logger.LogError("❌ Player is null!");
                return;
            }

            string url = GetPlayerSteamProfileUrl(player);
            if (!string.IsNullOrEmpty(url))
            {
                GUIUtility.systemCopyBuffer = url;
                MainController.logger.LogInfo($"📋 Steam link copied: {url}");
                Notification.Info("Steam", "📋 Steam link copied!", NotificationDuration.med);
            }
            else
            {
                Notification.Info("❌", "Steam ID not found!", NotificationDuration.med);
            }
        }

        /// <summary>
        /// Найти игрока по имени
        /// </summary>
        public static Player FindPlayerByName(string name)
        {
            var handler = PlayerHandler.instance;
            if (handler == null) return null;

            foreach (var player in handler.players)
            {
                if (player != null && !player.ai)
                {
                    string playerName = MainController.GetPlayerName(player);
                    if (playerName.ToLower().Contains(name.ToLower()))
                    {
                        return player;
                    }
                }
            }
            return null;
        }
    }
}