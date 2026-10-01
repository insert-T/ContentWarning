using System;
using System.Reflection;
using ExitGames.Client.Photon;
using HarmonyLib;
using Photon.Realtime;

namespace Content.CommandPatcher
{
    internal static class AntiKickShield
    {
        private const string HarmonyId = "Insightware.AntiKickShield";

        private static Harmony harmony;
        private static bool initialized;

        public static bool Enabled { get; private set; }

        private static byte kickNotificationEventCode;

        public static void Initialize()
        {
            if (initialized)
                return;

            initialized = true;

            try
            {
                // Получаем реальный event code пакета,
                // а не хардкодим его.
                kickNotificationEventCode =
                    new KickPlayerNotificationPackage()
                        .GetCommandEventCode();

                harmony = new Harmony(HarmonyId);

                harmony.Patch(
                    GetPhotonOnEventMethod(),
                    prefix: new HarmonyMethod(
                        typeof(AntiKickShield),
                        nameof(OnPhotonEvent)
                    )
                );

                Enabled = true;

                UnityEngine.Debug.Log(
                    $"[AntiKickShield] Initialized. " +
                    $"Kick event: {(byte)CustomCommandType.KickPlayer}, " +
                    $"Notification event: {kickNotificationEventCode}"
                );
            }
            catch (Exception ex)
            {
                initialized = false;
                Enabled = false;

                UnityEngine.Debug.LogError(
                    $"[AntiKickShield] Initialization failed: {ex}"
                );
            }
        }

        public static void SetEnabled(bool enabled)
        {
            if (!initialized)
                Initialize();

            Enabled = enabled;

            UnityEngine.Debug.Log(
                $"[AntiKickShield] {(Enabled ? "ENABLED" : "DISABLED")}"
            );
        }

        private static MethodBase GetPhotonOnEventMethod()
        {
            MethodInfo method = AccessTools.Method(
                typeof(LoadBalancingClient),
                "OnEvent",
                new[] { typeof(EventData) }
            );

            if (method == null)
            {
                throw new MissingMethodException(
                    typeof(LoadBalancingClient).FullName,
                    "OnEvent(EventData)"
                );
            }

            return method;
        }

        private static bool OnPhotonEvent(EventData photonEvent)
        {
            if (!Enabled || photonEvent == null)
                return true;

            byte code = photonEvent.Code;

            // Основной kick event.
            if (code == (byte)CustomCommandType.KickPlayer)
            {
                UnityEngine.Debug.Log(
                    "[AntiKickShield] Blocked incoming KickPlayer event."
                );

                return false;
            }

            // KickPlayerNotificationPackage.
            if (code == kickNotificationEventCode)
            {
                UnityEngine.Debug.Log(
                    "[AntiKickShield] Blocked incoming KickPlayerNotification."
                );

                return false;
            }

            return true;
        }
    }
}