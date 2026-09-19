using System;
using System.Reflection;
using Photon.Pun;
using UnityEngine;

namespace ContentWarning
{
    public static class DayController
    {
        private static readonly PropertyInfo DaysPerQuotaProp =
            typeof(RoomStatsHolder).GetProperty("DaysPerQutoa",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        #region Основные функции работы с днями

        public static void ForceNextDay()
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null)
            {
                Notification.Info("Day", "❌ Stats not found!", NotificationDuration.med);
                return;
            }

            if (!PhotonNetwork.IsMasterClient)
            {
                Notification.Info("Day", "⚠️ Only host can do this!", NotificationDuration.med);
                return;
            }

            try
            {
                int oldDay = stats.CurrentDay;
                stats.NextDay();

                MainController.logger.LogInfo($"📅 Next Day: {oldDay} → {stats.CurrentDay}");
                Notification.Info("Day", $"📅 Day {stats.CurrentDay} started!", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ NextDay error: {ex.Message}");
                Notification.Info("Day", "❌ Failed!", NotificationDuration.med);
            }
        }

        public static void ForceNextDay(int days)
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null)
            {
                Notification.Info("Day", "❌ Stats not found!", NotificationDuration.med);
                return;
            }

            if (!PhotonNetwork.IsMasterClient)
            {
                Notification.Info("Day", "⚠️ Only host!", NotificationDuration.med);
                return;
            }

            try
            {
                for (int i = 0; i < days; i++)
                {
                    stats.NextDay();
                }

                MainController.logger.LogInfo($"📅 Advanced {days} days. Current day: {stats.CurrentDay}");
                Notification.Info("Day", $"📅 +{days} days → Day {stats.CurrentDay}", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ ForceNextDay(days) error: {ex.Message}");
                Notification.Info("Day", "❌ Failed!", NotificationDuration.med);
            }
        }

        #endregion

        #region Функции управления длиной квоты (DaysPerQuota)

        public static string GetQuotaStatus()
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null) return "❌ Stats not found!";
            return $"{stats.CurrentQuotaDay}/{stats.DaysPerQutoa} (осталось {stats.GetDaysLeft()})";
        }

        public static void ShowQuotaStatus()
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null)
            {
                Notification.Info("Quota", "❌ Stats not found!", NotificationDuration.med);
                return;
            }

            string status = $"{stats.CurrentQuotaDay}/{stats.DaysPerQutoa} (осталось {stats.GetDaysLeft()})";
            Notification.Info("Quota Status", status, NotificationDuration.med);
            MainController.logger.LogInfo($"📊 Quota status: {status}");
        }

        public static void AddQuotaDays(int delta)
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null)
            {
                Notification.Info("Quota", "❌ Stats not found!", NotificationDuration.med);
                MainController.logger.LogError("DayController: RoomStats недоступен");
                return;
            }

            if (!PhotonNetwork.IsMasterClient)
            {
                Notification.Info("Quota", "⚠️ Only host can do this!", NotificationDuration.med);
                return;
            }

            if (DaysPerQuotaProp == null)
            {
                Notification.Info("Quota", "❌ Property not found!", NotificationDuration.med);
                MainController.logger.LogError("DayController: свойство DaysPerQutoa не найдено");
                return;
            }

            try
            {
                int oldValue = stats.DaysPerQutoa;
                int newValue = Mathf.Max(1, oldValue + delta);

                DaysPerQuotaProp.SetValue(stats, newValue, null);

                MainController.logger.LogInfo($"📊 Quota days: {oldValue} → {newValue}");
                Notification.Info("Quota", $"📊 Days per quota: {oldValue} → {newValue}", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ AddQuotaDays error: {ex.Message}");
                Notification.Info("Quota", "❌ Failed!", NotificationDuration.med);
            }
        }

        public static void IncreaseQuotaDays()
        {
            AddQuotaDays(1);
        }

        public static void DecreaseQuotaDays()
        {
            AddQuotaDays(-1);
        }

        public static void SetQuotaDays(int days)
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null)
            {
                Notification.Info("Quota", "❌ Stats not found!", NotificationDuration.med);
                return;
            }

            if (!PhotonNetwork.IsMasterClient)
            {
                Notification.Info("Quota", "⚠️ Only host can do this!", NotificationDuration.med);
                return;
            }

            if (DaysPerQuotaProp == null)
            {
                Notification.Info("Quota", "❌ Property not found!", NotificationDuration.med);
                MainController.logger.LogError("DayController: свойство DaysPerQutoa не найдено");
                return;
            }

            try
            {
                int newValue = Mathf.Max(1, days);
                int oldValue = stats.DaysPerQutoa;

                DaysPerQuotaProp.SetValue(stats, newValue, null);

                MainController.logger.LogInfo($"📊 Quota days set: {oldValue} → {newValue}");
                Notification.Info("Quota", $"📊 Days per quota: {oldValue} → {newValue}", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ SetQuotaDays error: {ex.Message}");
                Notification.Info("Quota", "❌ Failed!", NotificationDuration.med);
            }
        }

        public static void ResetQuotaDays()
        {
            SetQuotaDays(3);
        }

        #endregion

        #region Вспомогательные функции

        public static string GetFullStatus()
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null) return "❌ Stats not found!";

            return $"Day: {stats.CurrentDay}\n" +
                   $"Quota: {stats.CurrentQuota}/{stats.QuotaToReach}\n" +
                   $"Quota Day: {stats.CurrentQuotaDay}/{stats.DaysPerQutoa}\n" +
                   $"Days left: {stats.GetDaysLeft()}\n" +
                   $"IsHost: {PhotonNetwork.IsMasterClient}";
        }

        public static void ShowFullStatus()
        {
            string status = GetFullStatus();
            Notification.Info("Game Status", status, NotificationDuration.lon);
            MainController.logger.LogInfo($"📊 Full status:\n{status}");
        }

        public static bool IsHost()
        {
            return PhotonNetwork.IsMasterClient;
        }

        #endregion
    }
}