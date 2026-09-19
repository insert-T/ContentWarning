using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;

namespace ContentWarning
{
    public static class MoneyHacks
    {
        private static Harmony harmonyInstance;
        private static bool isRemoveMoneyPatched = false;
        private static bool isRemoveMCPatched = false;
        private static bool isFreeShopPatched = false;

        // ==========================================
        // ===== TOGGLE FUNCTIONS =====
        // ==========================================

        public static void ToggleDisableRemoveMoney()
        {
            var controller = UnityEngine.Object.FindObjectOfType<MainController>();
            if (controller == null) return;

            controller.disableRemoveMoney = !controller.disableRemoveMoney;
            MainController.logger.LogInfo($"Disable Remove Money: {(controller.disableRemoveMoney ? "ON ✅" : "OFF ❌")}");

            if (controller.disableRemoveMoney)
                EnableRemoveMoneyPatch();
            else
                DisableRemoveMoneyPatch();
        }

        public static void ToggleDisableRemoveMC()
        {
            var controller = UnityEngine.Object.FindObjectOfType<MainController>();
            if (controller == null) return;

            controller.disableRemoveMC = !controller.disableRemoveMC;
            MainController.logger.LogInfo($"Disable Remove MC: {(controller.disableRemoveMC ? "ON ✅" : "OFF ❌")}");

            if (controller.disableRemoveMC)
                EnableRemoveMCPatch();
            else
                DisableRemoveMCPatch();
        }

        public static void ToggleFreeShopItems()
        {
            var controller = UnityEngine.Object.FindObjectOfType<MainController>();
            if (controller == null) return;

            controller.freeShopItems = !controller.freeShopItems;
            MainController.logger.LogInfo($"Free Shop Items: {(controller.freeShopItems ? "ON ✅" : "OFF ❌")}");

            if (controller.freeShopItems)
                EnableFreeShopPatch();
            else
                DisableFreeShopPatch();
        }

        // ==========================================
        // ===== PATCH ENABLE/DISABLE =====
        // ==========================================

        private static void EnableRemoveMoneyPatch()
        {
            if (isRemoveMoneyPatched) return;

            try
            {
                if (harmonyInstance == null)
                    harmonyInstance = new Harmony("ins.insert.insightware.moneyhacks");

                var method = typeof(RoomStatsHolder).GetMethod("RemoveMoney",
                    BindingFlags.Public | BindingFlags.Instance);

                if (method == null)
                {
                    MainController.logger.LogError("❌ RemoveMoney method not found!");
                    return;
                }

                harmonyInstance.Patch(
                    method,
                    prefix: new HarmonyMethod(typeof(RemoveMoneyPatch).GetMethod("Prefix"))
                );

                isRemoveMoneyPatched = true;
                MainController.logger.LogInfo("✅ RemoveMoney patch ENABLED");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Failed to enable RemoveMoney patch: {ex.Message}");
            }
        }

        private static void DisableRemoveMoneyPatch()
        {
            if (!isRemoveMoneyPatched) return;

            try
            {
                if (harmonyInstance != null)
                {
                    var method = typeof(RoomStatsHolder).GetMethod("RemoveMoney",
                        BindingFlags.Public | BindingFlags.Instance);

                    if (method != null)
                    {
                        harmonyInstance.Unpatch(
                            method,
                            HarmonyPatchType.Prefix,
                            "ins.insert.insightware.moneyhacks"
                        );
                    }
                }

                isRemoveMoneyPatched = false;
                MainController.logger.LogInfo("❌ RemoveMoney patch DISABLED");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Failed to disable RemoveMoney patch: {ex.Message}");
            }
        }

        private static void EnableRemoveMCPatch()
        {
            if (isRemoveMCPatched) return;

            try
            {
                if (harmonyInstance == null)
                    harmonyInstance = new Harmony("ins.insert.insightware.moneyhacks");

                var method = typeof(MetaProgressionHandler).GetMethod("RemoveMetaCoins",
                    BindingFlags.Public | BindingFlags.Static);

                if (method == null)
                {
                    MainController.logger.LogError("❌ RemoveMetaCoins method not found!");
                    return;
                }

                harmonyInstance.Patch(
                    method,
                    prefix: new HarmonyMethod(typeof(RemoveMCPatch).GetMethod("Prefix"))
                );

                isRemoveMCPatched = true;
                MainController.logger.LogInfo("✅ RemoveMetaCoins patch ENABLED");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Failed to enable RemoveMetaCoins patch: {ex.Message}");
            }
        }

        private static void DisableRemoveMCPatch()
        {
            if (!isRemoveMCPatched) return;

            try
            {
                if (harmonyInstance != null)
                {
                    var method = typeof(MetaProgressionHandler).GetMethod("RemoveMetaCoins",
                        BindingFlags.Public | BindingFlags.Static);

                    if (method != null)
                    {
                        harmonyInstance.Unpatch(
                            method,
                            HarmonyPatchType.Prefix,
                            "ins.insert.insightware.moneyhacks"
                        );
                    }
                }

                isRemoveMCPatched = false;
                MainController.logger.LogInfo("❌ RemoveMetaCoins patch DISABLED");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Failed to disable RemoveMetaCoins patch: {ex.Message}");
            }
        }

        private static void EnableFreeShopPatch()
        {
            if (isFreeShopPatched) return;

            try
            {
                if (harmonyInstance == null)
                    harmonyInstance = new Harmony("ins.insert.insightware.moneyhacks");

                var method = typeof(RoomStatsHolder).GetMethod("CanAfford",
                    BindingFlags.Public | BindingFlags.Instance);

                if (method == null)
                {
                    MainController.logger.LogError("❌ CanAfford method not found!");
                    return;
                }

                harmonyInstance.Patch(
                    method,
                    postfix: new HarmonyMethod(typeof(FreeShopPatch).GetMethod("Postfix"))
                );

                isFreeShopPatched = true;
                MainController.logger.LogInfo("✅ FreeShop patch ENABLED");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Failed to enable FreeShop patch: {ex.Message}");
            }
        }

        private static void DisableFreeShopPatch()
        {
            if (!isFreeShopPatched) return;

            try
            {
                if (harmonyInstance != null)
                {
                    var method = typeof(RoomStatsHolder).GetMethod("CanAfford",
                        BindingFlags.Public | BindingFlags.Instance);

                    if (method != null)
                    {
                        harmonyInstance.Unpatch(
                            method,
                            HarmonyPatchType.Postfix,
                            "ins.insert.insightware.moneyhacks"
                        );
                    }
                }

                isFreeShopPatched = false;
                MainController.logger.LogInfo("❌ FreeShop patch DISABLED");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Failed to disable FreeShop patch: {ex.Message}");
            }
        }

        // ==========================================
        // ===== HARMONY PATCH CLASSES =====
        // ==========================================

        [HarmonyPatch]
        public static class RemoveMoneyPatch
        {
            public static bool Prefix(RoomStatsHolder __instance, int money)
            {
                var controller = UnityEngine.Object.FindObjectOfType<MainController>();
                if (controller != null && controller.disableRemoveMoney)
                {
                    MainController.logger.LogInfo($"💸 RemoveMoney BLOCKED: {money}");
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch]
        public static class RemoveMCPatch
        {
            public static bool Prefix(int amount)
            {
                var controller = UnityEngine.Object.FindObjectOfType<MainController>();
                if (controller != null && controller.disableRemoveMC)
                {
                    MainController.logger.LogInfo($"🪙 RemoveMetaCoins BLOCKED: {amount}");
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch]
        public static class FreeShopPatch
        {
            public static void Postfix(RoomStatsHolder __instance, int cost, ref bool __result)
            {
                var controller = UnityEngine.Object.FindObjectOfType<MainController>();
                if (controller != null && controller.freeShopItems)
                {
                    __result = true;
                    MainController.logger.LogInfo($"🛒 Free Shop: Item cost {cost} - FREE!");
                }
            }
        }
    }
}