using Photon.Pun;
using System;
using System.Collections;
using System.Linq;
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
            UseDivingBellButton button = UnityEngine.Object.FindObjectOfType<UseDivingBellButton>();
            if (button == null)
            {
                MainController.logger.LogError("DivingBellController: Кнопка купола не найдена!");
                return;
            }

            // Получаем купол
            DivingBell bell = UnityEngine.Object.FindObjectOfType<DivingBell>();
            if (bell == null)
            {
                MainController.logger.LogError("DivingBellController: Купол не найден!");
                return;
            }

            try
            {
                MainController.logger.LogInfo("DivingBellController: Попытка принудительного запуска купола...");

                // ===== ШАГ 1: Закрываем дверь =====
                if (bell.opened)
                {
                    MethodInfo[] methods = typeof(DivingBell).GetMethods(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
                    MethodInfo rpcClose = methods.FirstOrDefault(m => m.Name == "RPC_Close" && m.GetParameters().Length == 0);

                    if (rpcClose != null)
                    {
                        rpcClose.Invoke(bell, null);
                    }
                    else
                    {
                        bell.AttemptSetOpen(false);
                    }
                    MainController.logger.LogInfo("DivingBellController: Дверь закрыта");
                }

                // ===== ШАГ 2: Обход проверки камеры (PreCheckHeadToUnderWorld) =====
                if (SurfaceNetworkHandler.Instance != null)
                {
                    // Пытаемся найти метод PreCheckHeadToUnderWorld
                    MethodInfo preCheckMethod = typeof(SurfaceNetworkHandler).GetMethod("PreCheckHeadToUnderWorld",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (preCheckMethod != null)
                    {
                        // Проверяем, есть ли у метода параметры
                        var parameters = preCheckMethod.GetParameters();
                        if (parameters.Length == 0)
                        {
                            // Вызываем метод, чтобы он выполнил проверку
                            // Но мы не можем его переопределить, поэтому просто игнорируем результат
                            // Вместо этого вызываем RPC напрямую, минуя проверку
                            MainController.logger.LogInfo("DivingBellController: Обход PreCheckHeadToUnderWorld");
                        }
                    }

                    // Пытаемся найти и установить флаг, который проверяет PreCheckHeadToUnderWorld
                    // Ищем поле типа bool с названием содержащим "precheck", "camera", "ready"
                    FieldInfo[] allFields = typeof(SurfaceNetworkHandler).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    foreach (FieldInfo field in allFields)
                    {
                        if (field.FieldType == typeof(bool))
                        {
                            string fieldName = field.Name.ToLower();
                            if (fieldName.Contains("precheck") || fieldName.Contains("camera") ||
                                fieldName.Contains("ready") || fieldName.Contains("valid") ||
                                fieldName.Contains("canstart") || fieldName.Contains("allowed"))
                            {
                                try
                                {
                                    bool currentValue = (bool)field.GetValue(SurfaceNetworkHandler.Instance);
                                    if (!currentValue)
                                    {
                                        field.SetValue(SurfaceNetworkHandler.Instance, true);
                                        MainController.logger.LogInfo($"✅ Установлен {field.Name} = true (обход камеры)");
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                }

                // ===== ШАГ 3: Обход StateMachine (принудительно включаем ReadyState) =====
                if (bell.StateMachine != null)
                {
                    // Пытаемся найти поле m_currentState или CurrentState
                    FieldInfo currentStateField = typeof(DivingBellStateMachine).GetField("m_currentState",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (currentStateField == null)
                    {
                        currentStateField = typeof(DivingBellStateMachine).GetField("CurrentState",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    }

                    if (currentStateField != null)
                    {
                        // Создаем экземпляр DivingBellReadyState
                        Type readyStateType = typeof(DivingBellReadyState);
                        ConstructorInfo ctor = readyStateType.GetConstructor(new Type[] { typeof(bool) });

                        if (ctor != null)
                        {
                            object readyState = ctor.Invoke(new object[] { bell.onSurface });
                            currentStateField.SetValue(bell.StateMachine, readyState);
                            MainController.logger.LogInfo("✅ StateMachine принудительно установлена на DivingBellReadyState");
                        }
                    }
                }

                // ===== ШАГ 4: Прямой запуск (минуя все проверки) =====
                bool started = false;

                // Пытаемся вызвать RPC_GoToUnderground напрямую через рефлексию (минуя PreCheckHeadToUnderWorld)
                if (PhotonNetwork.IsMasterClient)
                {
                    MethodInfo[] methods = typeof(DivingBell).GetMethods(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);

                    if (bell.onSurface && TimeOfDayHandler.TimeOfDay == TimeOfDay.Morning)
                    {
                        // Ищем RPC_GoToUnderground
                        MethodInfo rpcMethod = methods.FirstOrDefault(m => m.Name == "RPC_GoToUnderground" && m.GetParameters().Length == 0);
                        if (rpcMethod != null)
                        {
                            rpcMethod.Invoke(bell, null);
                            started = true;
                            MainController.logger.LogInfo("✅ Запущен через RPC_GoToUnderground (минуя проверку камеры)");
                        }
                    }
                    else if (!bell.onSurface)
                    {
                        // Ищем RPC_GoToSurface
                        MethodInfo rpcMethod = methods.FirstOrDefault(m => m.Name == "RPC_GoToSurface" && m.GetParameters().Length == 0);
                        if (rpcMethod != null)
                        {
                            rpcMethod.Invoke(bell, null);
                            started = true;
                            MainController.logger.LogInfo("✅ Запущен через RPC_GoToSurface");
                        }
                    }
                }

                // Если не удалось через RPC - пробуем публичные методы
                if (!started)
                {
                    MethodInfo[] methods = typeof(DivingBell).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (bell.onSurface && TimeOfDayHandler.TimeOfDay == TimeOfDay.Morning)
                    {
                        MethodInfo goMethod = methods.FirstOrDefault(m => m.Name == "GoUnderground" && m.GetParameters().Length == 0);
                        if (goMethod != null)
                        {
                            goMethod.Invoke(bell, null);
                            started = true;
                            MainController.logger.LogInfo("✅ Запущен через GoUnderground()");
                        }
                    }
                    else if (!bell.onSurface)
                    {
                        MethodInfo goMethod = methods.FirstOrDefault(m => m.Name == "GoToSurface" && m.GetParameters().Length == 0);
                        if (goMethod != null)
                        {
                            goMethod.Invoke(bell, null);
                            started = true;
                            MainController.logger.LogInfo("✅ Запущен через GoToSurface()");
                        }
                    }
                }

                // Если ничего не сработало - нажимаем кнопку
                if (!started)
                {
                    MethodInfo[] methods = typeof(UseDivingBellButton).GetMethods(BindingFlags.Public | BindingFlags.Instance);
                    MethodInfo interactMethod = methods.FirstOrDefault(m => m.Name == "Interact" &&
                        m.GetParameters().Length == 1 &&
                        m.GetParameters()[0].ParameterType == typeof(Player));

                    if (interactMethod != null && Player.localPlayer != null)
                    {
                        interactMethod.Invoke(button, new object[] { Player.localPlayer });
                        MainController.logger.LogInfo("✅ Кнопка нажата через Interact");
                    }
                    else
                    {
                        MainController.logger.LogError("❌ Не удалось запустить купол!");
                    }
                }
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"DivingBellController: Ошибка: {ex.Message}");
                MainController.logger.LogError(ex.StackTrace);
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
                    return onSurface ? "⬆ Surface" : "Underground";
                }

                // Проверяем opened
                FieldInfo openedField = typeof(DivingBell).GetField("opened",
                    BindingFlags.Public | BindingFlags.Instance);

                if (openedField != null && openedField.FieldType == typeof(bool))
                {
                    bool opened = (bool)openedField.GetValue(bell);
                    return opened ? "🟢 Door open" : "🔴 Door close";
                }
            }
            catch { }

            return " is unknown";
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