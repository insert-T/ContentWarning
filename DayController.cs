// DayController.cs - добавить в ваш проект
using System.Reflection;
using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Редактор длины квоты (сколько дней даётся команде на набор просмотров),
    /// т.е. RoomStatsHolder.DaysPerQutoa. У этого свойства приватный сеттер
    /// (get; private set;), поэтому напрямую из другой сборки его не поменять —
    /// используется reflection, но имя поля известно точно (взято из декомпила),
    /// угадывать ничего не нужно.
    /// </summary>
    public static class DayController
    {
        private static readonly PropertyInfo DaysPerQuotaProp =
            typeof(RoomStatsHolder).GetProperty("DaysPerQutoa", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        public static string GetStatusText()
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null) return "нет данных";
            return $"{stats.CurrentQuotaDay}/{stats.DaysPerQutoa} (осталось {stats.GetDaysLeft()})";
        }

        /// <summary>Прибавляет (или отнимает при отрицательном delta) дни к сроку квоты.</summary>
        public static void AddDaysPerQuota(int delta)
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null)
            {
                MainController.logger.LogError("DayController: RoomStats недоступен (не в лобби/сессии?).");
                return;
            }
            if (DaysPerQuotaProp == null)
            {
                MainController.logger.LogError("DayController: свойство DaysPerQutoa не найдено (игра могла обновиться).");
                return;
            }

            int oldValue = stats.DaysPerQutoa;
            int newValue = Mathf.Max(1, oldValue + delta);
            DaysPerQuotaProp.SetValue(stats, newValue, null);
            MainController.logger.LogInfo($"DayController: дней на квоту {oldValue} -> {newValue}.");
        }
    }
}