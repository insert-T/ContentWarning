namespace ContentWarning
{
    /// <summary>
    /// Мгновенное выполнение дневной квоты (просмотров) через официальный публичный API
    /// RoomStatsHolder, найденный в декомпиле игры — reflection и угадывание полей больше
    /// не нужны:
    ///   - RoomStatsHolder.CurrentQuota / QuotaToReach — текущий прогресс и цель.
    ///   - RoomStatsHolder.AddQuota(int) — добавляет прогресс и сама триггерит
    ///     OnStatsUpdated() (синхронизация по сети, если ты MasterClient).
    /// </summary>
    public static class ViewsController
    {
        /// <summary>
        /// Добавляет ровно столько, сколько не хватает до квоты — команда
        /// "квест выполнен" одной кнопкой, без ручного ввода чисел.
        /// </summary>
        public static void CompleteQuest()
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null)
            {
                MainController.logger.LogError("ViewsController: RoomStats недоступен (не в лобби/сессии?).");
                return;
            }

            int missing = stats.QuotaToReach - stats.CurrentQuota;
            if (missing <= 0)
            {
                MainController.logger.LogInfo("ViewsController: квота уже выполнена.");
                return;
            }

            stats.AddQuota(missing);
            MainController.logger.LogInfo($"ViewsController: квота выполнена (+{missing}, всего {stats.CurrentQuota}/{stats.QuotaToReach}).");
        }
    }
}