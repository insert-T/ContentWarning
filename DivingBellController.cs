using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Контроллер для принудительного управления куполом (Diving Bell)
    /// Использует реальные методы из игры
    /// </summary>
    public static class DivingBellController
    {
        private static DivingBell cachedDivingBell;
        private static DivingBellDoor cachedDoor;
        private static UseDivingBellButton cachedButton;
        private static float lastCheckTime = 0f;
        private const float CheckInterval = 0.5f;
        private static bool isDoorLocked = false;

        // ==========================================
        // ===== ПОИСК ОБЪЕКТОВ =====
        // ==========================================

        private static DivingBell GetDivingBell()
        {
            if (Time.time - lastCheckTime > CheckInterval || cachedDivingBell == null)
            {
                cachedDivingBell = UnityEngine.Object.FindObjectOfType<DivingBell>();
                if (cachedDivingBell == null)
                {
                    GameObject bellObj = GameObject.Find("DivingBell");
                    if (bellObj != null)
                        cachedDivingBell = bellObj.GetComponent<DivingBell>();
                }
                lastCheckTime = Time.time;
            }
            return cachedDivingBell;
        }

        private static DivingBellDoor GetDoor()
        {
            if (cachedDoor == null)
            {
                cachedDoor = UnityEngine.Object.FindObjectOfType<DivingBellDoor>();
            }
            return cachedDoor;
        }

        private static UseDivingBellButton GetButton()
        {
            if (cachedButton == null)
            {
                cachedButton = UnityEngine.Object.FindObjectOfType<UseDivingBellButton>();
            }
            return cachedButton;
        }

        // ==========================================
        // ===== ОСНОВНЫЕ МЕТОДЫ УПРАВЛЕНИЯ КУПОЛОМ =====
        // ==========================================

        /// <summary>
        /// Опустить купол под воду (GoUnderground)
        /// </summary>


        /// <summary>
        /// Поднять купол на поверхность (GoToSurface)
        /// </summary>
        /// <summary>
        /// Принудительный запуск купола (через кнопку или состояние)
        /// </summary>
      

        /// <summary>
        /// Остановка купола (блокировка дверей)
        /// </summary>

        // ==========================================
        // ===== УПРАВЛЕНИЕ ДВЕРЬЮ =====
        // ==========================================

        /// <summary>
        /// Открыть дверь купола (через RPC_Open)
        /// </summary>
        public static void OpenDoor()
        {
            if (isDoorLocked)
            {
                MainController.logger.LogWarning("DivingBellController: Дверь ЗАБЛОКИРОВАНА!");
                return;
            }

            DivingBell bell = GetDivingBell();
            if (bell == null)
            {
                MainController.logger.LogError("DivingBellController: Купол не найден!");
                return;
            }

            try
            {
                // Используем AttemptSetOpen из игры
                MethodInfo attemptMethod = typeof(DivingBell).GetMethod("AttemptSetOpen",
                    BindingFlags.Public | BindingFlags.Instance);

                if (attemptMethod != null)
                {
                    attemptMethod.Invoke(bell, new object[] { true });
                    MainController.logger.LogInfo("DivingBellController: Дверь открывается (AttemptSetOpen)");
                    return;
                }

                // Альтернатива - прямой RPC
                MethodInfo rpcOpen = typeof(DivingBell).GetMethod("RPC_Open",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (rpcOpen != null)
                {
                    rpcOpen.Invoke(bell, null);
                    MainController.logger.LogInfo("DivingBellController: Дверь открывается (RPC_Open)");
                    return;
                }

                MainController.logger.LogError("DivingBellController: Метод открытия двери не найден!");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"DivingBellController: Ошибка открытия двери: {ex.Message}");
            }
        }

        /// <summary>
        /// Закрыть дверь купола (через RPC_Close)
        /// </summary>
        public static void CloseDoor()
        {
            if (isDoorLocked)
            {
                MainController.logger.LogWarning("DivingBellController: Дверь ЗАБЛОКИРОВАНА!");
                return;
            }

            DivingBell bell = GetDivingBell();
            if (bell == null)
            {
                MainController.logger.LogError("DivingBellController: Купол не найден!");
                return;
            }

            try
            {
                MethodInfo attemptMethod = typeof(DivingBell).GetMethod("AttemptSetOpen",
                    BindingFlags.Public | BindingFlags.Instance);

                if (attemptMethod != null)
                {
                    attemptMethod.Invoke(bell, new object[] { false });
                    MainController.logger.LogInfo("DivingBellController: Дверь закрывается (AttemptSetOpen)");
                    return;
                }

                MethodInfo rpcClose = typeof(DivingBell).GetMethod("RPC_Close",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (rpcClose != null)
                {
                    rpcClose.Invoke(bell, null);
                    MainController.logger.LogInfo("DivingBellController: Дверь закрывается (RPC_Close)");
                    return;
                }

                MainController.logger.LogError("DivingBellController: Метод закрытия двери не найден!");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"DivingBellController: Ошибка закрытия двери: {ex.Message}");
            }
        }

        /// <summary>
        /// Проверить, открыта ли дверь
        /// </summary>
        public static bool IsDoorOpen()
        {
            DivingBell bell = GetDivingBell();
            if (bell == null) return false;

            try
            {
                FieldInfo openedField = typeof(DivingBell).GetField("opened",
                    BindingFlags.Public | BindingFlags.Instance);

                if (openedField != null && openedField.FieldType == typeof(bool))
                {
                    return (bool)openedField.GetValue(bell);
                }
            }
            catch { }

            return false;
        }

        /// <summary>
        /// Проверить, закрыта ли дверь
        /// </summary>
        public static bool IsDoorClosed()
        {
            return !IsDoorOpen();
        }

        // ==========================================
        // ===== БЛОКИРОВКА ДВЕРИ =====
        // ==========================================

        /// <summary>
        /// Заблокировать дверь купола (отключает коллайдер и взаимодействие)
        /// </summary>
        public static void LockDoor()
        {
            DivingBellDoor door = GetDoor();
            if (door == null)
            {
                MainController.logger.LogError("DivingBellController: Дверь купола не найдена!");
                return;
            }

            try
            {
                // 1. Отключаем коллайдер двери
                Collider doorCollider = door.GetComponent<Collider>();
                if (doorCollider != null)
                {
                    doorCollider.enabled = false;
                    MainController.logger.LogInfo("🔒 DivingBellController: Коллайдер двери отключен");
                }

                // 2. Отключаем все MonoBehaviour компоненты на двери
                MonoBehaviour[] monoBehaviours = door.GetComponents<MonoBehaviour>();
                foreach (MonoBehaviour mono in monoBehaviours)
                {
                    if (mono != null)
                    {
                        mono.enabled = false;
                        MainController.logger.LogInfo($"🔒 DivingBellController: Отключен компонент {mono.GetType().Name}");
                    }
                }

                // 3. Отключаем Interactable компоненты
                Interactable[] interactables = door.GetComponents<Interactable>();
                foreach (Interactable interactable in interactables)
                {
                    if (interactable != null)
                    {
                        FieldInfo enabledField = typeof(Interactable).GetField("enabled",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                        if (enabledField != null && enabledField.FieldType == typeof(bool))
                        {
                            enabledField.SetValue(interactable, false);
                            MainController.logger.LogInfo("🔒 DivingBellController: Interactable отключен");
                        }
                    }
                }

                // 4. Блокируем через поле locked (если есть)
                DivingBell bell = GetDivingBell();
                if (bell != null)
                {
                    FieldInfo lockedField = typeof(DivingBell).GetField("locked",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (lockedField != null && lockedField.FieldType == typeof(bool))
                    {
                        lockedField.SetValue(bell, true);
                        MainController.logger.LogInfo("🔒 DivingBellController: locked = true");
                    }
                }

                // 5. Отключаем кнопку купола
                UseDivingBellButton button = GetButton();
                if (button != null)
                {
                    Collider buttonCollider = button.GetComponent<Collider>();
                    if (buttonCollider != null)
                    {
                        buttonCollider.enabled = false;
                        MainController.logger.LogInfo("🔒 DivingBellController: Коллайдер кнопки отключен");
                    }

                    MonoBehaviour[] buttonMonos = button.GetComponents<MonoBehaviour>();
                    foreach (MonoBehaviour mono in buttonMonos)
                    {
                        if (mono != null)
                        {
                            mono.enabled = false;
                            MainController.logger.LogInfo($"🔒 DivingBellController: Отключен компонент кнопки {mono.GetType().Name}");
                        }
                    }
                }

                isDoorLocked = true;
                MainController.logger.LogInfo("🔒🔒🔒 DivingBellController: Дверь ЗАБЛОКИРОВАНА!");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"DivingBellController: Ошибка блокировки двери: {ex.Message}");
            }
        }

        /// <summary>
        /// Разблокировать дверь купола
        /// </summary>
        public static void UnlockDoor()
        {
            DivingBellDoor door = GetDoor();
            if (door == null)
            {
                MainController.logger.LogError("DivingBellController: Дверь купола не найдена!");
                return;
            }

            try
            {
                // 1. Включаем коллайдер двери
                Collider doorCollider = door.GetComponent<Collider>();
                if (doorCollider != null)
                {
                    doorCollider.enabled = true;
                    MainController.logger.LogInfo("🔓 DivingBellController: Коллайдер двери включен");
                }

                // 2. Включаем все MonoBehaviour компоненты на двери
                MonoBehaviour[] monoBehaviours = door.GetComponents<MonoBehaviour>();
                foreach (MonoBehaviour mono in monoBehaviours)
                {
                    if (mono != null)
                    {
                        mono.enabled = true;
                        MainController.logger.LogInfo($"🔓 DivingBellController: Включен компонент {mono.GetType().Name}");
                    }
                }

                // 3. Включаем Interactable компоненты
                Interactable[] interactables = door.GetComponents<Interactable>();
                foreach (Interactable interactable in interactables)
                {
                    if (interactable != null)
                    {
                        FieldInfo enabledField = typeof(Interactable).GetField("enabled",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                        if (enabledField != null && enabledField.FieldType == typeof(bool))
                        {
                            enabledField.SetValue(interactable, true);
                            MainController.logger.LogInfo("🔓 DivingBellController: Interactable включен");
                        }
                    }
                }

                // 4. Разблокируем через поле locked
                DivingBell bell = GetDivingBell();
                if (bell != null)
                {
                    FieldInfo lockedField = typeof(DivingBell).GetField("locked",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (lockedField != null && lockedField.FieldType == typeof(bool))
                    {
                        lockedField.SetValue(bell, false);
                        MainController.logger.LogInfo("🔓 DivingBellController: locked = false");
                    }
                }

                // 5. Включаем кнопку купола
                UseDivingBellButton button = GetButton();
                if (button != null)
                {
                    Collider buttonCollider = button.GetComponent<Collider>();
                    if (buttonCollider != null)
                    {
                        buttonCollider.enabled = true;
                        MainController.logger.LogInfo("🔓 DivingBellController: Коллайдер кнопки включен");
                    }

                    MonoBehaviour[] buttonMonos = button.GetComponents<MonoBehaviour>();
                    foreach (MonoBehaviour mono in buttonMonos)
                    {
                        if (mono != null)
                        {
                            mono.enabled = true;
                            MainController.logger.LogInfo($"🔓 DivingBellController: Включен компонент кнопки {mono.GetType().Name}");
                        }
                    }
                }

                isDoorLocked = false;
                MainController.logger.LogInfo("🔓🔓🔓 DivingBellController: Дверь РАЗБЛОКИРОВАНА!");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"DivingBellController: Ошибка разблокировки двери: {ex.Message}");
            }
        }
        public static bool IsDoorLocked()
        {
            return isDoorLocked;
        }

        public static string GetDoorStatus()
        {
            return isDoorLocked ? "🔒 ЗАБЛОКИРОВАНА" : "🔓 РАЗБЛОКИРОВАНА";
        }

        // ==========================================
        // ===== УПРАВЛЕНИЕ КНОПКОЙ =====
        // ==========================================

        /// <summary>
        /// Нажать кнопку купола (с принудительным закрытием двери)
        /// </summary>
        public static void PressButton()
        {
            UseDivingBellButton button = GetButton();
            if (button == null)
            {
                MainController.logger.LogError("DivingBellController: Кнопка купола не найдена!");
                return;
            }

            try
            {
                // ===== ШАГ 1: Принудительно закрываем дверь =====
                DivingBell bell = GetDivingBell();
                if (bell != null)
                {
                    // Проверяем, открыта ли дверь
                    FieldInfo openedField = typeof(DivingBell).GetField("opened",
                        BindingFlags.Public | BindingFlags.Instance);

                    if (openedField != null && openedField.FieldType == typeof(bool))
                    {
                        bool isOpen = (bool)openedField.GetValue(bell);

                        if (isOpen)
                        {
                            MainController.logger.LogInfo("DivingBellController: Дверь открыта, принудительно закрываем...");

                            // Закрываем дверь через RPC_Close
                            MethodInfo rpcClose = typeof(DivingBell).GetMethod("RPC_Close",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                            if (rpcClose != null)
                            {
                                rpcClose.Invoke(bell, null);
                                MainController.logger.LogInfo("DivingBellController: Дверь закрывается (RPC_Close)");
                            }
                            else
                            {
                                // Альтернатива - через AttemptSetOpen
                                MethodInfo attemptMethod = typeof(DivingBell).GetMethod("AttemptSetOpen",
                                    BindingFlags.Public | BindingFlags.Instance);

                                if (attemptMethod != null)
                                {
                                    attemptMethod.Invoke(bell, new object[] { false });
                                    MainController.logger.LogInfo("DivingBellController: Дверь закрывается (AttemptSetOpen)");
                                }
                            }

                            // Ждем немного пока дверь закроется
                            System.Threading.Thread.Sleep(500);
                        }
                    }
                }

                // ===== ШАГ 2: Нажимаем кнопку =====
                Player localPlayer = Player.localPlayer;
                if (localPlayer == null)
                {
                    MainController.logger.LogError("DivingBellController: Локальный игрок не найден!");
                    return;
                }

                MethodInfo interactMethod = typeof(UseDivingBellButton).GetMethod("Interact",
                    BindingFlags.Public | BindingFlags.Instance);

                if (interactMethod != null)
                {
                    interactMethod.Invoke(button, new object[] { localPlayer });
                    MainController.logger.LogInfo("DivingBellController: Кнопка нажата!");
                }
                else
                {
                    MainController.logger.LogError("DivingBellController: Метод Interact не найден!");
                }
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"DivingBellController: Ошибка нажатия кнопки: {ex.Message}");
            }
        }

        // ==========================================
        // ===== СТАТУС =====
        // ==========================================

        public static string GetBellStatus()
        {
            DivingBell bell = GetDivingBell();
            if (bell == null) return "❌ Купол не найден";

            try
            {
                // Проверяем состояние через поле onSurface
                FieldInfo onSurfaceField = typeof(DivingBell).GetField("onSurface",
                    BindingFlags.Public | BindingFlags.Instance);

                if (onSurfaceField != null && onSurfaceField.FieldType == typeof(bool))
                {
                    bool onSurface = (bool)onSurfaceField.GetValue(bell);
                    return onSurface ? "⬆ На поверхности" : "⬇ Под водой";
                }

                // Проверяем opened
                FieldInfo openedField = typeof(DivingBell).GetField("opened",
                    BindingFlags.Public | BindingFlags.Instance);

                if (openedField != null && openedField.FieldType == typeof(bool))
                {
                    bool opened = (bool)openedField.GetValue(bell);
                    return opened ? "🟢 Дверь открыта" : "🔴 Дверь закрыта";
                }
            }
            catch { }

            return "❓ Статус неизвестен";
        }

        public static string GetDoorStateText()
        {
            if (isDoorLocked) return "🔒 Заблокирована";

            try
            {
                bool isOpen = IsDoorOpen();
                return isOpen ? "🚪 Открыта" : "🚪 Закрыта";
            }
            catch
            {
                return "❓ Неизвестно";
            }
        }

        // ==========================================
        // ===== ТЕЛЕПОРТ =====
        // ==========================================

        public static void EmergencyTeleportToBell()
        {
            DivingBell bell = GetDivingBell();
            if (bell == null)
            {
                MainController.logger.LogError("DivingBellController: Купол не найден!");
                return;
            }

            Vector3 teleportPos = GetInsideBellPosition(bell);

            Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
            int count = 0;

            foreach (Player player in players)
            {
                if (player == null || player.ai) continue;

                try
                {
                    player.transform.position = teleportPos;
                    count++;
                }
                catch { }
            }

            MainController.logger.LogInfo($"DivingBellController: Телепортировано {count} игроков в купол");
        }

        private static Vector3 GetInsideBellPosition(DivingBell bell)
        {
            Vector3 basePos = bell.transform.position;

            try
            {
                // Ищем дочерние объекты
                Transform spawnPoint = bell.transform.Find("SpawnPoint");
                if (spawnPoint == null) spawnPoint = bell.transform.Find("EntryPoint");
                if (spawnPoint == null) spawnPoint = bell.transform.Find("Center");

                if (spawnPoint != null)
                {
                    return spawnPoint.position;
                }

                // Ищем коллайдеры
                Collider[] colliders = bell.GetComponentsInChildren<Collider>();
                foreach (Collider col in colliders)
                {
                    if (col != null && col.enabled)
                    {
                        return col.bounds.center;
                    }
                }
            }
            catch { }

            return basePos + Vector3.up * 2f;
        }

        public static void TeleportPlayersToBell()
        {
            EmergencyTeleportToBell();
        }

        // ==========================================
        // ===== ЗАВЕРШЕНИЕ МИССИИ =====
        // ==========================================

        // ==========================================
        // ===== ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ =====
        // ==========================================

        private static void StartCoroutine(IEnumerator coroutine)
        {
            MainController mainController = UnityEngine.Object.FindObjectOfType<MainController>();
            if (mainController != null)
            {
                mainController.StartCoroutine(coroutine);
            }
            else
            {
                MonoBehaviour mono = UnityEngine.Object.FindObjectOfType<MonoBehaviour>();
                mono?.StartCoroutine(coroutine);
            }
        }
    }
}