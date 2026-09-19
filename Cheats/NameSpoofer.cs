using Photon.Pun;
using System.Collections.Generic;
using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Спуфер ников для игроков
    /// </summary>
    public static class NameSpoofer
    {
        private static bool isEnabled = false;
        private static Dictionary<Player, string> spoofedNames = new Dictionary<Player, string>();
        private static string customName = "";

        public static bool IsEnabled => isEnabled;

        /// <summary>
        /// Включить/выключить спуфер
        /// </summary>
        public static void Toggle()
        {
            if (isEnabled)
                Disable();
            else
                Enable();
        }

        /// <summary>
        /// Включить спуфер
        /// </summary>
        public static void Enable()
        {
            if (isEnabled) return;
            isEnabled = true;
            spoofedNames.Clear();
            MainController.logger.LogInfo("📝 NameSpoofer ENABLED");
        }

        /// <summary>
        /// Выключить спуфер (восстанавливаем оригинальные имена)
        /// </summary>
        public static void Disable()
        {
            if (!isEnabled) return;

            // Восстанавливаем оригинальные имена
            foreach (var player in spoofedNames.Keys)
            {
                if (player != null && player.refs?.view?.Controller != null)
                {
                    string originalName = GetOriginalName(player);
                    if (!string.IsNullOrEmpty(originalName))
                    {
                        player.refs.view.Controller.NickName = originalName;
                    }
                }
            }

            spoofedNames.Clear();
            isEnabled = false;
            MainController.logger.LogInfo("📝 NameSpoofer DISABLED");
        }

        /// <summary>
        /// Установить ник для игрока
        /// </summary>
        public static void SetPlayerName(Player player, string newName)
        {
            if (player == null) return;
            if (player.ai) return;
            if (player.refs?.view?.Controller == null) return;

            try
            {
                // Сохраняем оригинальное имя если еще не сохранено
                if (!spoofedNames.ContainsKey(player))
                {
                    string originalName = GetOriginalName(player);
                    if (string.IsNullOrEmpty(originalName))
                    {
                        originalName = player.refs.view.Controller.NickName;
                    }
                    spoofedNames[player] = originalName;
                }

                // Ограничиваем длину (Photon ограничение)
                if (newName.Length > 20)
                    newName = newName.Substring(0, 20);

                // Меняем ник
                player.refs.view.Controller.NickName = newName;

                // Принудительно обновляем Photon
                if (PhotonNetwork.LocalPlayer != null && PhotonNetwork.LocalPlayer == player.refs.view.Controller)
                {
                    PhotonNetwork.LocalPlayer.NickName = newName;
                }

                MainController.logger.LogInfo($"📝 Changed name of {GetOriginalName(player)} to {newName}");
            }
            catch (System.Exception ex)
            {
                MainController.logger.LogError($"❌ Failed to change name: {ex.Message}");
            }
        }

        /// <summary>
        /// Восстановить оригинальный ник игрока
        /// </summary>
        public static void ResetPlayerName(Player player)
        {
            if (player == null) return;
            if (!spoofedNames.ContainsKey(player)) return;

            try
            {
                string originalName = spoofedNames[player];
                if (player.refs?.view?.Controller != null)
                {
                    player.refs.view.Controller.NickName = originalName;

                    if (PhotonNetwork.LocalPlayer != null && PhotonNetwork.LocalPlayer == player.refs.view.Controller)
                    {
                        PhotonNetwork.LocalPlayer.NickName = originalName;
                    }
                }

                spoofedNames.Remove(player);
                MainController.logger.LogInfo($"📝 Reset name to {originalName}");
            }
            catch (System.Exception ex)
            {
                MainController.logger.LogError($"❌ Failed to reset name: {ex.Message}");
            }
        }

        /// <summary>
        /// Получить оригинальное имя игрока
        /// </summary>
        private static string GetOriginalName(Player player)
        {
            if (player == null) return "";

            try
            {
                if (player.refs?.view?.Controller != null)
                {
                    return player.refs.view.Controller.NickName;
                }
            }
            catch { }

            return player.name;
        }

        /// <summary>
        /// Получить текущий отображаемый ник игрока
        /// </summary>
        public static string GetDisplayName(Player player)
        {
            if (player == null) return "Unknown";

            try
            {
                if (player.refs?.view?.Controller != null)
                {
                    return player.refs.view.Controller.NickName;
                }
            }
            catch { }

            return player.name;
        }

        /// <summary>
        /// Проверить, изменен ли ник у игрока
        /// </summary>
        public static bool IsNameSpoofed(Player player)
        {
            if (player == null) return false;
            return spoofedNames.ContainsKey(player);
        }

        /// <summary>
        /// Применить ник ко всем игрокам
        /// </summary>
        public static void SetAllPlayersName(string newName)
        {
            var players = UnityEngine.Object.FindObjectsOfType<Player>();
            int count = 0;

            foreach (var player in players)
            {
                if (player != null && !player.ai)
                {
                    SetPlayerName(player, newName);
                    count++;
                }
            }

            MainController.logger.LogInfo($"📝 Applied name '{newName}' to {count} players");
        }

        /// <summary>
        /// Восстановить все имена
        /// </summary>
        public static void ResetAllNames()
        {
            var players = new List<Player>(spoofedNames.Keys);
            foreach (var player in players)
            {
                if (player != null)
                {
                    ResetPlayerName(player);
                }
            }

            spoofedNames.Clear();
            MainController.logger.LogInfo("📝 Reset all names");
        }
    }
}