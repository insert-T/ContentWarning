using BepInEx;
using BepInEx.Logging;
using ExitGames.Client.Photon;
using HarmonyLib;
using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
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


            // MainController.RegisterNetworkHandlers()

            try
            {
                // antiKickHarmony = new Harmony("ins.insert.insightware.antikick");
                // hostTakeoverHarmony = new Harmony("ins.insert.insightware.hosttakeover")

                // ── ШАГ 5: раскомментировать после проверки шага 4 ──
                // hostTakeoverHarmony.PatchAll(typeof(HostTakeoverPatch));

                // ── Патч-блокировщик CW-загрузчика — ОСТАВЛЯЕМ ВСЕГДА АКТИВНЫМ ──
                var blockerHarmony = new Harmony("ins.insert.insightware.extblocker");
                ExternalPluginBlocker.Apply(blockerHarmony);

                Logger.LogInfo("[Patches] Патчи ОТКЛЮЧЕНЫ (диагностический режим)");

                // Главный объект мода
                gameObject = new GameObject("ContentWarningObject");
                DontDestroyOnLoad(gameObject);
                ServerBrowserHook.Instance.gameObject.SetActive(true);
                var matchmakingHarmony = new Harmony("ins.insert.insightware.matchmaking");
                matchmakingHarmony.PatchAll(typeof(LobbyDataSetPatch));
                matchmakingHarmony.PatchAll(typeof(LobbyListFilterPatch));
                Logger.LogInfo("[Patches] MatchmakingSpoof + ServerBrowser загружены");

                if (gameObject != null)
                {
                    gameObject.AddComponent<MainController>();
                    gameObject.AddComponent<ServerBrowserHook>();
                    Logger.LogInfo("MainController created");


                   // gameObject.AddComponent<HostTakeoverResetListener>();
                }
                else
                {
                    Logger.LogFatal("Failed to create GameObject");
                }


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

    // ============================================================
    //  ANTI-KICK PATCH (переписан — больше не блокирует события Photon)
    [HarmonyPatch]
    public static class AntiKickPatch
    {
        private static bool wasKicked = false;
        private static string lastRoomName = "";

        [HarmonyPrefix]
        [HarmonyPatch(typeof(LoadBalancingClient), "OnEvent")]
        public static bool OnEvent(LoadBalancingClient __instance, EventData photonEvent)
        {
            // event 21 = KickPlayerNotificationPackage
            if (photonEvent.Code == 21)
            {
                try
                {
                    var currentRoom = __instance.CurrentRoom;
                    if (currentRoom != null)
                        lastRoomName = currentRoom.Name;
                }
                catch { }

                ContentMain.logger.LogWarning(
                    "[AntiKick] 🛡️ Event 21 (kick) — ЗАБЛОКИРОВАН");
                wasKicked = true;

                // ❌ НЕ пускаем событие дальше — кик не сработает
                return false;
            }

            return true;
        }
    }

    // ============================================================
    //  HOST TAKEOVER PATCH (РАСКОММЕНТИРОВАН)
    // ============================================================
    [HarmonyPatch]
    public static class HostTakeoverPatch
    {
        private const byte TAKEOVER_EVENT_CODE = 199;

        private static int _forcedMasterId = -1;
        private static bool _takeoverRequested = false;
        private static string _takeoverRoom = null;

        public static void RequestHostTakeover()
        {
            if (PhotonNetwork.IsMasterClient)
            {
                Notification.Info("👑", "You are already the HOST!", NotificationDuration.med);
                return;
            }

            if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
            {
                Notification.Info("👑", "You must be in a room!", NotificationDuration.med);
                return;
            }

            _forcedMasterId = PhotonNetwork.LocalPlayer.ActorNumber;
            _takeoverRequested = true;
            _takeoverRoom = PhotonNetwork.CurrentRoom.Name;

            object[] eventData = new object[] { _forcedMasterId, _takeoverRoom };
            RaiseEventOptions options = new RaiseEventOptions
            {
                Receivers = ReceiverGroup.All,
                CachingOption = EventCaching.DoNotCache
            };

            PhotonNetwork.RaiseEvent(TAKEOVER_EVENT_CODE, eventData, options, SendOptions.SendReliable);
        }

        public static void ResetHostTakeover()
        {
            _forcedMasterId = -1;
            _takeoverRequested = false;
            _takeoverRoom = null;
        }

        public static bool IsForcedMaster()
        {
            return _takeoverRequested
                && PhotonNetwork.InRoom
                && PhotonNetwork.CurrentRoom != null
                && PhotonNetwork.CurrentRoom.Name == _takeoverRoom
                && PhotonNetwork.LocalPlayer.ActorNumber == _forcedMasterId;
        }

        public static int GetForcedMasterId() => _forcedMasterId;

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PhotonNetwork), "get_IsMasterClient")]
        public static bool PhotonNetwork_IsMasterClient_Prefix(ref bool __result)
        {
            if (!_takeoverRequested) return true;

            var room = PhotonNetwork.CurrentRoom;
            if (room == null || room.Name != _takeoverRoom)
            {
                ResetHostTakeover();
                return true;
            }

            if (PhotonNetwork.LocalPlayer.ActorNumber == _forcedMasterId)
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
            if (!_takeoverRequested) return;

            var room = PhotonNetwork.CurrentRoom;
            if (room == null || room.Name != _takeoverRoom)
            {
                ResetHostTakeover();
                return;
            }

            if (PhotonNetwork.LocalPlayer.ActorNumber == _forcedMasterId)
            {
                __result = PhotonNetwork.LocalPlayer;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(LoadBalancingClient), "OnEvent")]
        public static void OnEvent_Postfix(LoadBalancingClient __instance, EventData photonEvent)
        {
            if (photonEvent.Code != TAKEOVER_EVENT_CODE) return;
            if (!(photonEvent.CustomData is object[] data) || data.Length < 2) return;

            try
            {
                int newMasterId = (int)data[0];
                string roomName = (string)data[1];

                var room = PhotonNetwork.CurrentRoom;
                if (room == null || room.Name != roomName) return;

                if (newMasterId == PhotonNetwork.LocalPlayer.ActorNumber)
                {
                    _forcedMasterId = newMasterId;
                    _takeoverRequested = true;
                    _takeoverRoom = roomName;

                    try
                    {
                        var masterField = room.GetType().GetField("masterClientId",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                        if (masterField != null)
                            masterField.SetValue(room, newMasterId);

                        var playersField = room.GetType().GetField("players",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                        if (playersField != null)
                        {
                            var players = playersField.GetValue(room) as Dictionary<int, Photon.Realtime.Player>;
                            if (players != null)
                            {
                                var isMasterField = typeof(Photon.Realtime.Player).GetField("IsMasterClient",
                                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                if (isMasterField != null)
                                {
                                    foreach (var kvp in players)
                                    {
                                        var p = kvp.Value;
                                        if (p != null)
                                            isMasterField.SetValue(p, p.ActorNumber == newMasterId);
                                    }
                                }
                            }
                        }
                    }
                    catch (System.Exception ex)
                    {
                        ContentMain.logger.LogWarning($"Не удалось синхронизировать masterClientId: {ex.Message}");
                    }

                    Notification.Info("👑", "You are now the HOST!", NotificationDuration.med);
                }
                else if (_takeoverRequested)
                {
                    ResetHostTakeover();
                }
            }
            catch (System.Exception ex)
            {
                ContentMain.logger.LogError($"Ошибка обработки события захвата: {ex.Message}");
            }
        }
    }

    // ============================================================
    //  HOST TAKEOVER RESET LISTENER (РАСКОММЕНТИРОВАН)
    // ============================================================
    public class HostTakeoverResetListener : MonoBehaviourPunCallbacks
    {
        public override void OnJoinedRoom() => HostTakeoverPatch.ResetHostTakeover();
        public override void OnLeftRoom() => HostTakeoverPatch.ResetHostTakeover();
        public override void OnCreatedRoom() => HostTakeoverPatch.ResetHostTakeover();
        public override void OnDisconnected(DisconnectCause cause) => HostTakeoverPatch.ResetHostTakeover();
        public override void OnConnectedToMaster() => HostTakeoverPatch.ResetHostTakeover();
    }
}