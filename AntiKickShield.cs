using System;
using System.Reflection;
using HarmonyLib;

namespace Content.CommandPatcher
{
    internal static class GameplayProtection
    {
        // ============================================================
        // SETTINGS
        // ============================================================

        public static bool NoDeathPenalty { get; set; }
        public static bool NoKnockback { get; set; }
        public static bool PreventMoneyLoss { get; set; }
        public static bool PreventMCLoss { get; set; }
        public static bool FreeShop { get; set; }

        // ============================================================
        // HARMONY
        // ============================================================

        private const string HarmonyId = "Insightware.GameplayProtection";

        private static Harmony _harmony;
        private static bool _installed;

        // ============================================================
        // INSTALL
        // ============================================================

        public static void Install()
        {
            if (_installed)
                return;

            _harmony = new Harmony(HarmonyId);

            PatchCalculateIfReachedQuota();
            PatchRemoveMoney();
            PatchRemoveMetaCoins();

            PatchCanAfford();
            PatchShopPurchase();

            PatchNoKnockback();

            _installed = true;
        }

        // ============================================================
        // UNINSTALL
        // ============================================================

        public static void Uninstall()
        {
            if (!_installed)
                return;

            _harmony.UnpatchSelf();

            _installed = false;
            _harmony = null;
        }

        // ============================================================
        // NO DEATH PENALTY
        // ============================================================

        private static void PatchCalculateIfReachedQuota()
        {
            MethodInfo target = AccessTools.Method(
                typeof(RoomStatsHolder),
                "CalculateIfReachedQuota"
            );

            if (target == null)
            {
                throw new MissingMethodException(
                    "RoomStatsHolder.CalculateIfReachedQuota() was not found."
                );
            }

            _harmony.Patch(
                target,
                prefix: new HarmonyMethod(
                    typeof(GameplayProtection),
                    nameof(CalculateIfReachedQuota_Prefix)
                )
            );
        }

        private static bool CalculateIfReachedQuota_Prefix(
            ref bool __result)
        {
            if (!NoDeathPenalty)
                return true;

            __result = true;

            return false;
        }

        // ============================================================
        // PREVENT MONEY LOSS
        // ============================================================

        private static void PatchRemoveMoney()
        {
            MethodInfo target = AccessTools.Method(
                typeof(RoomStatsHolder),
                "RemoveMoney",
                new[]
                {
                    typeof(int)
                }
            );

            if (target == null)
            {
                throw new MissingMethodException(
                    "RoomStatsHolder.RemoveMoney(int) was not found."
                );
            }

            _harmony.Patch(
                target,
                prefix: new HarmonyMethod(
                    typeof(GameplayProtection),
                    nameof(RemoveMoney_Prefix)
                )
            );
        }

        private static bool RemoveMoney_Prefix()
        {
            if (!PreventMoneyLoss)
                return true;

            return false;
        }

        // ============================================================
        // PREVENT META COINS LOSS
        // ============================================================

        private static void PatchRemoveMetaCoins()
        {
            MethodInfo target = AccessTools.Method(
                typeof(MetaProgressionHandler),
                "RemoveMetaCoins",
                new[]
                {
                    typeof(int)
                }
            );

            if (target == null)
            {
                throw new MissingMethodException(
                    "MetaProgressionHandler.RemoveMetaCoins(int) was not found."
                );
            }

            _harmony.Patch(
                target,
                prefix: new HarmonyMethod(
                    typeof(GameplayProtection),
                    nameof(RemoveMetaCoins_Prefix)
                )
            );
        }

        private static bool RemoveMetaCoins_Prefix()
        {
            if (!PreventMCLoss)
                return true;

            return false;
        }

        // ============================================================
        // FREE SHOP
        // ============================================================

        private static void PatchCanAfford()
        {
            MethodInfo target = AccessTools.Method(
                typeof(RoomStatsHolder),
                "CanAfford",
                new[]
                {
                    typeof(int)
                }
            );

            if (target == null)
            {
                throw new MissingMethodException(
                    "RoomStatsHolder.CanAfford(int) was not found."
                );
            }

            _harmony.Patch(
                target,
                prefix: new HarmonyMethod(
                    typeof(GameplayProtection),
                    nameof(CanAfford_Prefix)
                )
            );
        }

        private static bool CanAfford_Prefix(
            int cost,
            ref bool __result)
        {
            if (!FreeShop)
                return true;

            __result = true;

            return false;
        }

        // ============================================================
        // FREE SHOP - ACTUAL PURCHASE
        // ============================================================

        private static void PatchShopPurchase()
        {
            MethodInfo target = AccessTools.Method(
                typeof(ShopHandler),
                "BuyItem",
                new[]
                {
                    typeof(int),
                    typeof(byte[]),
                    typeof(float),
                    typeof(float),
                    typeof(float)
                }
            );

            if (target == null)
            {
                throw new MissingMethodException(
                    "ShopHandler.BuyItem(int, byte[], float, float, float) was not found."
                );
            }

            _harmony.Patch(
                target,
                prefix: new HarmonyMethod(
                    typeof(GameplayProtection),
                    nameof(BuyItem_Prefix)
                )
            );
        }

        private static void BuyItem_Prefix(
            ref int cost)
        {
            if (!FreeShop)
                return;

            cost = 0;
        }

        // ============================================================
        // NO KNOCKBACK
        // ============================================================

        private static void PatchNoKnockback()
        {
            // --------------------------------------------------------
            // Player.RPCA_TakeDamageAndAddForce
            // --------------------------------------------------------

            MethodInfo takeDamageAndForce = AccessTools.Method(
                typeof(Player),
                "RPCA_TakeDamageAndAddForce",
                new[]
                {
                    typeof(float),
                    typeof(UnityEngine.Vector3),
                    typeof(float)
                }
            );

            if (takeDamageAndForce == null)
            {
                throw new MissingMethodException(
                    "Player.RPCA_TakeDamageAndAddForce(float, Vector3, float) was not found."
                );
            }

            _harmony.Patch(
                takeDamageAndForce,
                prefix: new HarmonyMethod(
                    typeof(GameplayProtection),
                    nameof(RPCA_TakeDamageAndAddForce_Prefix)
                )
            );

            // --------------------------------------------------------
            // Player.RPCA_TakeDamageAndAddForceFallWithFallof
            // --------------------------------------------------------

            MethodInfo takeDamageAndForceFalloff = AccessTools.Method(
                typeof(Player),
                "RPCA_TakeDamageAndAddForceFallWithFallof",
                new[]
                {
                    typeof(float),
                    typeof(UnityEngine.Vector3),
                    typeof(float),
                    typeof(UnityEngine.Vector3),
                    typeof(float)
                }
            );

            if (takeDamageAndForceFalloff == null)
            {
                throw new MissingMethodException(
                    "Player.RPCA_TakeDamageAndAddForceFallWithFallof(...) was not found."
                );
            }

            _harmony.Patch(
                takeDamageAndForceFalloff,
                prefix: new HarmonyMethod(
                    typeof(GameplayProtection),
                    nameof(RPCA_TakeDamageAndAddForceFallWithFallof_Prefix)
                )
            );

            // --------------------------------------------------------
            // Player.RPCA_AddForceToBodyParts
            // --------------------------------------------------------

            MethodInfo addForceToBodyParts = AccessTools.Method(
                typeof(Player),
                "RPCA_AddForceToBodyParts",
                new[]
                {
                    typeof(int[]),
                    typeof(UnityEngine.Vector3[])
                }
            );

            if (addForceToBodyParts == null)
            {
                throw new MissingMethodException(
                    "Player.RPCA_AddForceToBodyParts(int[], Vector3[]) was not found."
                );
            }

            _harmony.Patch(
                addForceToBodyParts,
                prefix: new HarmonyMethod(
                    typeof(GameplayProtection),
                    nameof(RPCA_AddForceToBodyParts_Prefix)
                )
            );
        }

        private static void RPCA_TakeDamageAndAddForce_Prefix(
            ref UnityEngine.Vector3 force)
        {
            if (!NoKnockback)
                return;

            force = UnityEngine.Vector3.zero;
        }

        private static void RPCA_TakeDamageAndAddForceFallWithFallof_Prefix(
            ref UnityEngine.Vector3 force)
        {
            if (!NoKnockback)
                return;

            force = UnityEngine.Vector3.zero;
        }

        private static void RPCA_AddForceToBodyParts_Prefix(
            ref UnityEngine.Vector3[] vector3s)
        {
            if (!NoKnockback)
                return;

            if (vector3s == null)
                return;

            for (int i = 0; i < vector3s.Length; i++)
            {
                vector3s[i] = UnityEngine.Vector3.zero;
            }
        }
    }
}
