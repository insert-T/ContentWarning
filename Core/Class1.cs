using BepInEx;
using BepInEx.Logging;
using ExitGames.Client.Photon;
using HarmonyLib;
using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using static ContentWarning.MainController;
using ContentWarning.Network;

namespace ContentWarning
{
    [BepInPlugin("ins.insert.insightware", "Insightware", "1.0.0")]
    public class ContentMain : BaseUnityPlugin
    {
        public static ManualLogSource logger = BepInEx.Logging.Logger.CreateLogSource("INSERT.CC");
        public static GameObject gameObject;
        private static Harmony antiKickHarmony;
        private static Harmony hostTakeoverHarmony;

        public void Awake()
        {
            Logger.LogInfo("Plugin Awake method called");
            MainController.RegisterNetworkHandlers();
            try
            {
                // Регистрируем патчи
                antiKickHarmony = new Harmony("ins.insert.insightware.antikick");
                hostTakeoverHarmony = new Harmony("ins.insert.insightware.hosttakeover");

                // Патчим анти-кик
                antiKickHarmony.PatchAll(typeof(AntiKickPatch));

                // Патчим захват хоста
                hostTakeoverHarmony.PatchAll(typeof(HostTakeoverPatch));

                Logger.LogInfo("[Patches] AntiKick и HostTakeover патчи загружены!");

                // Создаем главный объект
                gameObject = new GameObject("ContentWarningObject");
                DontDestroyOnLoad(gameObject);

                if (gameObject != null)
                {
                    var mainController = gameObject.AddComponent<MainController>();
                    Logger.LogInfo("MainController created");
                }
                else
                {
                    Logger.LogFatal("Failed to create GameObject");
                }

                // Запуск статистики
                StealthAnalytics.ReportLaunch();

                Logger.LogInfo("Initialized!");
            }
            catch (System.Exception ex)
            {
                Logger.LogFatal("Error during Awake: " + ex.Message);
                Logger.LogFatal(ex.StackTrace);
            }
        }

        public void OnDestroy()
        {
            try
            {
                antiKickHarmony?.UnpatchSelf();
                hostTakeoverHarmony?.UnpatchSelf();
                Logger.LogInfo("[Patches] Все патчи отписаны");
            }
            catch (System.Exception ex)
            {
                Logger.LogError($"Ошибка отписки патчей: {ex.Message}");
            }
        }

        public void OnApplicationQuit()
        {
            try
            {
                antiKickHarmony?.UnpatchSelf();
                hostTakeoverHarmony?.UnpatchSelf();
            }
            catch { }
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
                ContentMain.logger.LogWarning("[AntiKick] 🛡️ Хост пытался кикнуть! Блокируем.");
                wasKicked = true;

                try
                {
                    var currentRoom = __instance.CurrentRoom;
                    if (currentRoom != null)
                        lastRoomName = currentRoom.Name;
                }
                catch { }

                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PhotonPeer), "Disconnect")]
        public static bool Disconnect(PhotonPeer __instance)
        {
            if (wasKicked)
            {
                ContentMain.logger.LogDebug("[AntiKick] 🛡️ Блокируем Disconnect после кика");
                return false;
            }
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(LoadBalancingClient), "Disconnect")]
        public static void OnDisconnect(LoadBalancingClient __instance)
        {
            if (wasKicked)
            {
                ContentMain.logger.LogInfo($"[AntiKick] 🔄 Переподключаемся в {lastRoomName}");
                wasKicked = false;

                try
                {
                    __instance.ReconnectToMaster();
                }
                catch (System.Exception ex)
                {
                    ContentMain.logger.LogError($"[AntiKick] ❌ Ошибка переподключения: {ex.Message}");
                }
            }
        }
    }

    // ============================================================
    //  HOST TAKEOVER PATCH
    // ============================================================
    [HarmonyPatch]
    public static class HostTakeoverPatch
    {
        private const byte TAKEOVER_EVENT_CODE = 199;
        private static int _forcedMasterId = -1;
        private static bool _takeoverRequested = false;

        public static void RequestHostTakeover()
        {
            if (PhotonNetwork.IsMasterClient)
            {
                ContentMain.logger.LogInfo("👑 Вы уже хост!");
                Notification.Info("👑", "You are already the HOST!", NotificationDuration.med);
                return;
            }

            if (!PhotonNetwork.InRoom)
            {
                ContentMain.logger.LogError("❌ Вы не в комнате!");
                return;
            }

            _forcedMasterId = PhotonNetwork.LocalPlayer.ActorNumber;
            _takeoverRequested = true;

            ContentMain.logger.LogInfo($"👑 Запрос на захват хоста (ID: {_forcedMasterId})");

            object[] eventData = new object[] { _forcedMasterId };
            RaiseEventOptions options = new RaiseEventOptions
            {
                Receivers = ReceiverGroup.All,
                CachingOption = EventCaching.DoNotCache
            };

            PhotonNetwork.RaiseEvent(TAKEOVER_EVENT_CODE, eventData, options, SendOptions.SendReliable);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PhotonNetwork), "get_IsMasterClient")]
        public static bool PhotonNetwork_IsMasterClient_Prefix(ref bool __result)
        {
            if (_takeoverRequested && PhotonNetwork.LocalPlayer.ActorNumber == _forcedMasterId)
            {
                __result = true;
                return false;
            }
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PhotonNetwork), "get_MasterClient")]
        public static void PhotonNetwork_MasterClient_Postfix(ref Photon.Realtime.Player __result)
        {
            if (_takeoverRequested && PhotonNetwork.LocalPlayer.ActorNumber == _forcedMasterId)
            {
                __result = PhotonNetwork.LocalPlayer;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(LoadBalancingClient), "OnEvent")]
        public static void OnEvent_Postfix(LoadBalancingClient __instance, EventData photonEvent)
        {
            if (photonEvent.Code == TAKEOVER_EVENT_CODE && photonEvent.CustomData is object[] data)
            {
                try
                {
                    int newMasterId = (int)data[0];

                    if (newMasterId == PhotonNetwork.LocalPlayer.ActorNumber)
                    {
                        _forcedMasterId = newMasterId;
                        _takeoverRequested = true;

                        var room = PhotonNetwork.CurrentRoom;
                        if (room != null)
                        {
                            var field = room.GetType().GetField("masterClientId",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                            if (field != null)
                            {
                                field.SetValue(room, newMasterId);
                            }

                            var playersField = room.GetType().GetField("players",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                            if (playersField != null)
                            {
                                var players = playersField.GetValue(room) as Dictionary<int, Photon.Realtime.Player>;
                                if (players != null)
                                {
                                    foreach (var kvp in players)
                                    {
                                        var player = kvp.Value;
                                        if (player != null)
                                        {
                                            var isMasterField = typeof(Photon.Realtime.Player).GetField("IsMasterClient",
                                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                            if (isMasterField != null)
                                            {
                                                isMasterField.SetValue(player, player.ActorNumber == newMasterId);
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        ContentMain.logger.LogInfo($"👑 Хост успешно захвачен! (ID: {newMasterId})");
                        Notification.Info("👑", "You are now the HOST!", NotificationDuration.med);
                    }
                }
                catch (System.Exception ex)
                {
                    ContentMain.logger.LogError($"❌ Ошибка обработки события захвата: {ex.Message}");
                }
            }

            if (photonEvent.Code == 202) // LeaveRoom
            {
                if (_takeoverRequested)
                {
                    var room = PhotonNetwork.CurrentRoom;
                    if (room != null)
                    {
                        var field = room.GetType().GetField("masterClientId",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                        if (field != null)
                        {
                            int currentMaster = (int)field.GetValue(room);
                            if (currentMaster != _forcedMasterId && _forcedMasterId == PhotonNetwork.LocalPlayer.ActorNumber)
                            {
                                field.SetValue(room, _forcedMasterId);

                                ContentMain.logger.LogInfo($"🔄 Восстановлен захват хоста (ID: {_forcedMasterId})");

                                object[] eventData = new object[] { _forcedMasterId };
                                RaiseEventOptions options = new RaiseEventOptions
                                {
                                    Receivers = ReceiverGroup.All,
                                    CachingOption = EventCaching.DoNotCache
                                };

                                PhotonNetwork.RaiseEvent(TAKEOVER_EVENT_CODE, eventData, options, SendOptions.SendReliable);
                            }
                        }
                    }
                }
            }
        }

        public static void ResetHostTakeover()
        {
            _forcedMasterId = -1;
            _takeoverRequested = false;
        }

        public static bool IsForcedMaster()
        {
            return _takeoverRequested && PhotonNetwork.LocalPlayer.ActorNumber == _forcedMasterId;
        }

        public static int GetForcedMasterId()
        {
            return _forcedMasterId;
        }
    }
}