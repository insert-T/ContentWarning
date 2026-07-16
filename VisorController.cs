using System;
using Photon.Pun;
using UnityEngine;

namespace ContentWarning
{
    public static class VisorController
    {
        /// <summary>
        /// Установить текст на визоре игрока (через RPC)
        /// </summary>
        public static void SetVisorText(Player player, string text)
        {
            if (player == null)
            {
                MainController.logger.LogError("❌ Player is null!");
                return;
            }

            if (player.ai)
            {
                MainController.logger.LogWarning("⚠️ Cannot set visor text on AI player!");
                return;
            }

            try
            {
                // Получаем PlayerVisor через refs
                PlayerVisor visor = player.refs?.visor;

                if (visor == null)
                {
                    MainController.logger.LogError($"❌ Visor not found for player: {player.name}");
                    return;
                }

                // Ограничиваем длину текста (игра ограничивает 3 символа)
                if (text.Length > 3)
                {
                    text = text.Substring(0, 3);
                }

                // Вызываем RPC метод для всех игроков
                player.refs.view.RPC("RPCA_SetVisorText", RpcTarget.AllBuffered, new object[] { text });

                MainController.logger.LogInfo($"✅ Visor text set to '{text}' for {GetPlayerName(player)}");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Error setting visor text: {ex.Message}");
            }
        }

        /// <summary>
        /// Получить текущий текст на визоре игрока (через рефлексию)
        /// </summary>
        public static string GetVisorText(Player player)
        {
            if (player == null || player.ai) return "";

            try
            {
                PlayerVisor visor = player.refs?.visor;
                if (visor == null) return "";

                // Получаем текст через рефлексию (без прямой ссылки на TextMeshPro)
                var faceTextField = typeof(PlayerVisor).GetField("visorFaceText",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (faceTextField != null)
                {
                    object faceText = faceTextField.GetValue(visor);
                    if (faceText != null)
                    {
                        // Получаем свойство text через рефлексию
                        var textProperty = faceText.GetType().GetProperty("text");
                        if (textProperty != null)
                        {
                            return textProperty.GetValue(faceText) as string ?? "";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Error getting visor text: {ex.Message}");
            }

            return "";
        }

        /// <summary>
        /// Установить цвет визора игрока
        /// </summary>
        public static void SetVisorColor(Player player, Color color)
        {
            if (player == null || player.ai) return;

            try
            {
                PlayerVisor visor = player.refs?.visor;
                if (visor == null) return;

                float hue = PlayerVisor.GetHueFromColor(color);
                player.refs.view.RPC("SetVisorColor", RpcTarget.AllBuffered, new object[] { hue });

                MainController.logger.LogInfo($"✅ Visor color set for {GetPlayerName(player)}");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Error setting visor color: {ex.Message}");
            }
        }

        /// <summary>
        /// Установить все настройки визора (текст, цвет, размер, поворот)
        /// </summary>
        public static void SetAllVisorSettings(Player player, float hue, int colorIndex, string text, float rotation, float size)
        {
            if (player == null || player.ai) return;

            try
            {
                if (text.Length > 3) text = text.Substring(0, 3);

                player.refs.view.RPC("RPCA_SetAllFaceSettings", RpcTarget.AllBuffered, new object[]
                {
                    hue,
                    colorIndex,
                    text,
                    rotation,
                    size
                });

                MainController.logger.LogInfo($"✅ All visor settings set for {GetPlayerName(player)}");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Error setting all visor settings: {ex.Message}");
            }
        }

        /// <summary>
        /// Получить имя игрока (публичный метод)
        /// </summary>
        public static string GetPlayerName(Player player)
        {
            if (player == null) return "Unknown";

            try
            {
                if (player.refs?.view?.Controller != null)
                {
                    string name = player.refs.view.Controller.NickName;
                    if (!string.IsNullOrEmpty(name)) return name;
                }
            }
            catch { }

            return player.name;
        }

        /// <summary>
        /// Сбросить текст на визоре к ":)"
        /// </summary>
        public static void ResetVisorText(Player player)
        {
            SetVisorText(player, ":)");
        }

        /// <summary>
        /// Очистить текст на визоре (пустая строка)
        /// </summary>
        public static void ClearVisorText(Player player)
        {
            SetVisorText(player, "");
        }

        /// <summary>
        /// Применить текст ко всем игрокам
        /// </summary>
        public static void SetVisorTextAll(string text)
        {
            if (text.Length > 3) text = text.Substring(0, 3);

            Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
            int count = 0;

            foreach (Player player in players)
            {
                if (player != null && !player.ai)
                {
                    SetVisorText(player, text);
                    count++;
                }
            }

            MainController.logger.LogInfo($"✅ Visor text set to '{text}' for {count} players");
        }

        /// <summary>
        /// Установить случайный текст всем игрокам
        /// </summary>
        public static void SetRandomVisorTextAll()
        {
            string[] randomTexts = new string[] { "X", "?!", "O_O", ">-<", "*_*", "T_T", "^_^", ":O", ">_>", "<_<", ":D", "O.o" };

            Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
            int count = 0;

            foreach (Player player in players)
            {
                if (player != null && !player.ai)
                {
                    string random = randomTexts[UnityEngine.Random.Range(0, randomTexts.Length)];
                    SetVisorText(player, random);
                    count++;
                }
            }

            MainController.logger.LogInfo($"✅ Random visor text applied to {count} players");
        }

        // ===== НОВЫЕ МЕТОДЫ ДЛЯ РАДУЖНОГО ВИЗОРА =====

        /// <summary>
        /// Установить радужный визор для всех игроков
        /// </summary>
        public static void SetRainbowForAll(bool enabled, float speed = 0.1f)
        {
            RainbowFace.Speed = speed;

            if (enabled)
            {
                RainbowFace.Enable();
                MainController.logger.LogInfo($"🌈 Радужный визор включен для всех игроков (скорость: {speed:F2})");
            }
            else
            {
                RainbowFace.Disable();
                MainController.logger.LogInfo("🌈 Радужный визор выключен для всех игроков");
            }
        }

        /// <summary>
        /// Установить радужный визор для конкретного игрока
        /// </summary>
        public static void SetRainbowForPlayer(Player player, bool enabled, float speed = 0.1f)
        {
            if (player == null) return;

            if (enabled)
            {
                RainbowFace.SetPlayerRainbowState(player, true);

                // Немедленно применяем цвет
                Color randomColor = Color.HSVToRGB(UnityEngine.Random.value, 1f, 1f);
                SetVisorColor(player, randomColor);

                MainController.logger.LogInfo($"🌈 Радужный визор включен для {GetPlayerName(player)}");
            }
            else
            {
                RainbowFace.SetPlayerRainbowState(player, false);
                SetVisorColor(player, Color.white);
                MainController.logger.LogInfo($"🌈 Радужный визор выключен для {GetPlayerName(player)}");
            }
        }
    }
}