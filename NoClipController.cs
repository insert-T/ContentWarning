using Photon.Pun;
using System.Linq;
using UnityEngine;
using ContentWarning.Util; // Добавляем для ReflectionUtil

namespace ContentWarning
{
    /// <summary>
    /// Контроллер для NoClip режима (прохождение сквозь стены)
    /// Полностью переделан из старого кода SpookSuite
    /// </summary>
    public static class NoClipController
    {
        private static bool isEnabled = false;
        private static float speed = 10f;
        private static KBInput movement = null;
        private static Collider[] ragdollColliders = null;

        // Настройки для интерфейса
        public static bool IsEnabled => isEnabled;
        public static float Speed
        {
            get => speed;
            set => speed = Mathf.Clamp(value, 1f, 50f);
        }

        /// <summary>
        /// Включить/выключить NoClip
        /// </summary>
        public static void Toggle()
        {
            if (isEnabled)
                Disable();
            else
                Enable();
        }

        /// <summary>
        /// Включить NoClip
        /// </summary>
        public static void Enable()
        {
            if (isEnabled) return;
            if (Player.localPlayer == null)
            {
                MainController.logger.LogError("NoClip: LocalPlayer is null!");
                return;
            }

            try
            {
                isEnabled = true;
                MainController.logger.LogInfo($"🔄 NoClip ENABLED (Speed: {speed:F1})");

                // Создаем компонент управления для плавного движения
                if (movement == null)
                {
                    movement = Player.localPlayer.gameObject.AddComponent<KBInput>();

                    // Настраиваем направления как в старом коде
                    movement.Configure(
                        Player.localPlayer.data.lookDirection,
                        Player.localPlayer.data.lookDirectionRight,
                        Player.localPlayer.data.lookDirectionUp
                    );
                    movement.movementSpeed = speed;
                }

                // Отключаем все коллайдеры на ragdoll (чтобы проходить сквозь стены)
                ragdollColliders = Player.localPlayer.refs.ragdoll.GetComponentsInChildren<Collider>();
                foreach (var collider in ragdollColliders)
                {
                    if (collider != null)
                        collider.enabled = false;
                }

                // Отключаем гравитацию (как в старом коде)
                Player.localPlayer.refs.controller.gravity = 0f;
                Player.localPlayer.refs.controller.constantGravity = 0f;

                MainController.logger.LogInfo("✅ NoClip активирован!");
            }
            catch (System.Exception ex)
            {
                MainController.logger.LogError($"❌ NoClip Enable error: {ex.Message}");
                isEnabled = false;
            }
        }

        /// <summary>
        /// Выключить NoClip
        /// </summary>
        public static void Disable()
        {
            if (!isEnabled) return;
            if (Player.localPlayer == null)
            {
                isEnabled = false;
                return;
            }

            try
            {
                // Удаляем компонент управления
                if (movement != null)
                {
                    Object.Destroy(movement);
                    movement = null;
                }

                // Включаем обратно все коллайдеры
                if (ragdollColliders != null)
                {
                    foreach (var collider in ragdollColliders)
                    {
                        if (collider != null)
                            collider.enabled = true;
                    }
                    ragdollColliders = null;
                }

                // Восстанавливаем гравитацию (как в старом коде)
                if (Player.localPlayer != null && Player.localPlayer.refs != null)
                {
                    Player.localPlayer.refs.controller.gravity = 80f;
                    Player.localPlayer.refs.controller.constantGravity = 2f;

                    // Сбрасываем состояние, чтобы избежать падения в пол
                    Player.localPlayer.data.sinceGrounded = 0f;
                }

                isEnabled = false;
                MainController.logger.LogInfo("🛑 NoClip DISABLED");
            }
            catch (System.Exception ex)
            {
                MainController.logger.LogError($"❌ NoClip Disable error: {ex.Message}");
            }
        }

        /// <summary>
        /// Обновление NoClip (вызывается из Update)
        /// </summary>
        public static void Update()
        {
            if (!isEnabled || Player.localPlayer == null) return;

            try
            {
                // Обновляем направления и применяем движение (как в старом коде)
                if (movement != null)
                {
                    movement.Configure(
                        Player.localPlayer.data.lookDirection,
                        Player.localPlayer.data.lookDirectionRight,
                        Player.localPlayer.data.lookDirectionUp
                    );

                    // Применяем силу к ragdoll используя ReflectionUtil
                    Vector3 moveDirection = movement.movement;
                    if (moveDirection != Vector3.zero)
                    {
                        // Используем существующий ReflectionUtil
                        Player.localPlayer.refs.ragdoll.Reflect().InvokeVoid("AddForce", false, moveDirection, ForceMode.Impulse);
                    }
                }

                // Поддерживаем состояние (иногда игра может сбросить гравитацию)
                if (Player.localPlayer.refs.controller.gravity != 0f)
                {
                    Player.localPlayer.refs.controller.gravity = 0f;
                    Player.localPlayer.refs.controller.constantGravity = 0f;
                }
            }
            catch (System.Exception ex)
            {
                MainController.logger.LogError($"❌ NoClip Update error: {ex.Message}");
            }
        }

        /// <summary>
        /// Обновить скорость движения
        /// </summary>
        public static void UpdateSpeed(float newSpeed)
        {
            speed = Mathf.Clamp(newSpeed, 1f, 50f);
            if (movement != null)
            {
                movement.movementSpeed = speed;
            }
            MainController.logger.LogInfo($"NoClip Speed: {speed:F1}");
        }
    }
}