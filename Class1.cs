using BepInEx;
using BepInEx.Logging;
using ExitGames.Client.Photon;
using HarmonyLib;
using Photon.Realtime;
using UnityEngine;

namespace ContentWarning
{
    [BepInPlugin("ins.insert.insightware", "Insightware", "1.0.0")]
    public class ContentMain : BaseUnityPlugin
    {
        public static ManualLogSource logger = BepInEx.Logging.Logger.CreateLogSource("INSERT.CC");
        public static GameObject gameObject;
        private static Harmony harmony;
        private static Harmony antiKickHarmony;

        public void Awake()
        {
            Logger.LogInfo("Plugin Awake method called");

            try
            {
                // Инициализируем Harmony для денежных патчей
                harmony = new Harmony("ins.insert.insightware.moneyhacks");

                // Инициализируем Harmony для AntiKick (отдельный ID чтобы можно было отключить отдельно)
                antiKickHarmony = new Harmony("ins.insert.insightware.antikick");
                antiKickHarmony.PatchAll(typeof(AntiKickPatch));

                Logger.LogInfo("[AntiKick] Загружен и всегда активен!");

                // НЕ ПАТЧИМ ВСЕ! Только те что нужны
                // Патчи будут включаться по нажатию кнопок

                gameObject = new GameObject("ContentWarningObject");
                DontDestroyOnLoad(gameObject);

                if (gameObject != null)
                {
                    gameObject.AddComponent<MainController>();
                    Logger.LogInfo("MainController created");
                }
                else
                {
                    Logger.LogFatal("Failed to create GameObject");
                }

                Logger.LogInfo("Initialized!");
            }
            catch (System.Exception ex)
            {
                Logger.LogFatal("Error during Awake: " + ex.Message);
                Logger.LogFatal(ex.StackTrace);
            }
        }
    }

    // ===================== ANTI-KICK PATCH =====================
    [HarmonyPatch]
    public static class AntiKickPatch
    {
        private static bool wasKicked = false;
        private static string lastRoomName = "";

        [HarmonyPrefix]
        [HarmonyPatch(typeof(LoadBalancingClient), "OnEvent")]
        public static bool OnEvent(LoadBalancingClient __instance, EventData photonEvent)
        {
            if (photonEvent.Code == 21) // 21 = KickPlayer
            {
                ContentMain.logger.LogWarning("[AntiKick] Хост пытался кикнуть! Блокируем.");
                wasKicked = true;

                // Сохраняем название комнаты если есть доступ
                try
                {
                    var currentRoom = __instance.CurrentRoom;
                    if (currentRoom != null)
                        lastRoomName = currentRoom.Name;
                }
                catch { }

                return false; // Блокируем обработку события кика
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PhotonPeer), "Disconnect")]
        public static bool Disconnect(PhotonPeer __instance)
        {
            if (wasKicked)
            {
                ContentMain.logger.LogDebug("[AntiKick] Блокируем Disconnect после кика");
                return false; // Не даем отключиться
            }
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(LoadBalancingClient), "Disconnect")]
        public static void OnDisconnect(LoadBalancingClient __instance)
        {
            if (wasKicked)
            {
                ContentMain.logger.LogInfo($"[AntiKick] Переподключаемся в {lastRoomName}");
                wasKicked = false;

                // Пытаемся переподключиться
                try
                {
                    __instance.ReconnectToMaster();
                }
                catch (System.Exception ex)
                {
                    ContentMain.logger.LogError($"[AntiKick] Ошибка переподключения: {ex.Message}");
                }
            }
        }
    }
}