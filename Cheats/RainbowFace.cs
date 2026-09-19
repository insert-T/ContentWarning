using Photon.Pun;
using System.Collections.Generic;
using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Радужный эффект на визоре
    /// </summary>
    public static class RainbowFace
    {
        private static bool isEnabled = false;
        private static float speed = 0.1f;
        private static float hue = 0f;
        private static float updateTimer = 0f;
        private const float UpdateInterval = 0.05f;

        // Храним состояние для каждого игрока
        private static Dictionary<Player, bool> playerRainbowState = new Dictionary<Player, bool>();

        public static bool IsEnabled => isEnabled;
        public static float Speed
        {
            get => speed;
            set => speed = Mathf.Clamp(value, 0.01f, 1f);
        }

        public static void Toggle()
        {
            if (isEnabled)
                Disable();
            else
                Enable();
        }

        public static void Enable()
        {
            if (isEnabled) return;
            if (Player.localPlayer == null)
            {
                MainController.logger.LogError("RainbowFace: LocalPlayer is null!");
                return;
            }

            isEnabled = true;
            hue = 0f;
            playerRainbowState.Clear();

            MainController.logger.LogInfo($"🌈 RainbowFace ENABLED (Speed: {speed:F2})");
        }

        public static void Disable()
        {
            if (!isEnabled) return;
            isEnabled = false;

            // Восстанавливаем белый цвет для всех игроков
            var allPlayers = UnityEngine.Object.FindObjectsOfType<Player>();
            foreach (var player in allPlayers)
            {
                if (player != null && !player.ai && player.refs?.visor != null)
                {
                    SetPlayerRainbowState(player, false);
                    player.refs.visor.ApplyVisorColor(Color.white);
                }
            }

            playerRainbowState.Clear();
            MainController.logger.LogInfo("🌈 RainbowFace DISABLED");
        }

        public static void Update()
        {
            if (!isEnabled || Player.localPlayer == null) return;

            updateTimer += Time.deltaTime;
            if (updateTimer >= UpdateInterval)
            {
                updateTimer = 0f;

                // Обновляем оттенок (hue) с заданной скоростью
                hue += speed * Time.deltaTime * 10f;
                if (hue > 1f) hue -= 1f;

                // Применяем ко всем игрокам
                ApplyToAllPlayers();
            }
        }

        /// <summary>
        /// Применить радужный эффект ко всем игрокам
        /// </summary>
        private static void ApplyToAllPlayers()
        {
            var allPlayers = UnityEngine.Object.FindObjectsOfType<Player>();

            foreach (var player in allPlayers)
            {
                if (player == null || player.ai) continue;
                if (player.refs?.visor == null) continue;

                // Проверяем, включена ли радуга для этого игрока
                if (!IsPlayerRainbowEnabled(player)) continue;

                Color rainbowColor = Color.HSVToRGB(hue, 1f, 1f);

                // Для локального игрока - применяем напрямую
                if (player == Player.localPlayer)
                {
                    player.refs.visor.ApplyVisorColor(rainbowColor);
                }
                else
                {
                    // Для других игроков - через RPC
                    VisorController.SetVisorColor(player, rainbowColor);
                }
            }
        }

        /// <summary>
        /// Включить/выключить радугу для конкретного игрока
        /// </summary>
        public static void SetPlayerRainbowState(Player player, bool enabled)
        {
            if (player == null) return;

            if (playerRainbowState.ContainsKey(player))
                playerRainbowState[player] = enabled;
            else
                playerRainbowState.Add(player, enabled);

            if (!enabled)
            {
                // Сбрасываем цвет
                if (player.refs?.visor != null)
                {
                    player.refs.visor.ApplyVisorColor(Color.white);
                }
            }
        }

        /// <summary>
        /// Проверить, включена ли радуга для игрока
        /// </summary>
        public static bool IsPlayerRainbowEnabled(Player player)
        {
            if (player == null) return false;
            return playerRainbowState.ContainsKey(player) && playerRainbowState[player];
        }
    }
}