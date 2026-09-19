using BepInEx.Logging;
using Photon.Pun;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ContentWarning
{
    public static class TrollFunctions
    {
        private static ManualLogSource logger = BepInEx.Logging.Logger.CreateLogSource("TROLL");

        // ==========================================
        // ===== ВСПОМОГАТЕЛЬНЫЕ ФУНКЦИИ =====
        // ==========================================

        /// <summary>
        /// Получить имя игрока
        /// </summary>
        public static string GetPlayerName(Player player)
        {
            if (player == null) return "Unknown";
            try
            {
                if (player.refs != null && player.refs.view != null && player.refs.view.Controller != null)
                {
                    string photonName = player.refs.view.Controller.NickName;
                    if (!string.IsNullOrEmpty(photonName)) return photonName;
                }
            }
            catch { }
            return player.name.Replace("(Clone)", "").Trim();
        }

        /// <summary>
        /// Получить всех игроков (не AI)
        /// </summary>
        public static Player[] GetAllPlayers()
        {
            return UnityEngine.Object.FindObjectsOfType<Player>()
                .Where(p => p != null && !p.ai)
                .ToArray();
        }

        /// <summary>
        /// Применить действие ко всем игрокам
        /// </summary>
        public static void ForAllPlayers(Action<Player> action)
        {
            var players = GetAllPlayers();
            foreach (Player player in players)
            {
                if (player != null)
                {
                    try { action(player); }
                    catch (Exception ex) { logger.LogError($"Ошибка для {GetPlayerName(player)}: {ex.Message}"); }
                }
            }
        }

        // ==========================================
        // ===== 1. ВИЗУАЛЬНЫЕ ПРИКОЛЫ =====
        // ==========================================

        /// <summary>
        /// Сделать игрока невидимым
        /// </summary>
        public static void SetInvisible(Player player, bool invisible)
        {
            if (player == null) return;

            Renderer[] renderers = player.GetComponentsInChildren<Renderer>();
            foreach (Renderer renderer in renderers)
            {
                if (renderer != null) renderer.enabled = !invisible;
            }
            logger.LogInfo($"👻 {GetPlayerName(player)} {(invisible ? "невидим" : "видим")}");
        }

        /// <summary>
        /// Сделать игрока гигантом (изменить масштаб)
        /// </summary>
        public static void SetScale(Player player, float scale)
        {
            if (player == null) return;
            player.transform.localScale = Vector3.one * scale;
            logger.LogInfo($"📏 Масштаб {GetPlayerName(player)} изменён на {scale}x");
        }

        /// <summary>
        /// Перевернуть игрока
        /// </summary>
        public static void FlipPlayer(Player player)
        {
            if (player == null) return;
            Vector3 rot = player.transform.eulerAngles;
            rot.z += 180f;
            player.transform.eulerAngles = rot;
            logger.LogInfo($"🔄 {GetPlayerName(player)} перевёрнут");
        }

        // ==========================================
        // ===== 2. ТЕЛЕПОРТАЦИЯ =====
        // ==========================================

        /// <summary>
        /// Телепорт в воздух
        /// </summary>
        public static void TeleportUp(Player player, float height = 50f)
        {
            if (player == null) return;
            Vector3 pos = player.transform.position;
            pos.y += height;
            player.transform.position = pos;
            logger.LogInfo($"🪂 {GetPlayerName(player)} телепортирован в воздух на {height}m");
        }

        /// <summary>
        /// Телепорт под карту
        /// </summary>
        public static void TeleportUnderMap(Player player)
        {
            if (player == null) return;
            Vector3 pos = player.transform.position;
            pos.y -= 100f;
            player.transform.position = pos;
            logger.LogInfo($"🕳️ {GetPlayerName(player)} отправлен под карту");
        }

        /// <summary>
        /// Телепорт в случайное место
        /// </summary>
        public static void TeleportRandom(Player player)
        {
            if (player == null) return;
            Vector3 pos = new Vector3(
                UnityEngine.Random.Range(-50f, 50f),
                UnityEngine.Random.Range(1f, 20f),
                UnityEngine.Random.Range(-50f, 50f)
            );
            player.transform.position = pos;
            logger.LogInfo($"🎲 {GetPlayerName(player)} телепортирован в случайное место");
        }

        /// <summary>
        /// Телепорт к себе
        /// </summary>
        public static void TeleportToMe(Player player)
        {
            if (player == null || Player.localPlayer == null) return;
            Vector3 pos = Player.localPlayer.transform.position;
            pos.y += 1.5f;
            player.transform.position = pos;
            logger.LogInfo($"📍 {GetPlayerName(player)} телепортирован к вам");
        }

        /// <summary>
        /// Притянуть к себе
        /// </summary>
        public static void PullPlayer(Player player, float speed = 10f)
        {
            if (player == null || Player.localPlayer == null) return;
            Vector3 targetPos = Player.localPlayer.transform.position;
            targetPos.y += 1.5f;
            player.transform.position = Vector3.Lerp(player.transform.position, targetPos, speed * Time.deltaTime);
            logger.LogInfo($"🔄 {GetPlayerName(player)} притягивается к вам");
        }

        /// <summary>
        /// Телепорт в случайную точку на карте
        /// </summary>
        public static void TeleportToRandomPoint(Player player)
        {
            if (player == null) return;

            GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("SpawnPoint");
            if (spawnPoints.Length > 0)
            {
                GameObject randomSpawn = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)];
                player.transform.position = randomSpawn.transform.position;
                logger.LogInfo($"📍 {GetPlayerName(player)} телепортирован на спавн");
            }
        }

        // ==========================================
        // ===== 3. ФИЗИКА =====
        // ==========================================

        /// <summary>
        /// Отбросить игрока с силой
        /// </summary>
        /// <summary>
        /// Отбросить игрока с силой
        /// </summary>
        public static void LaunchPlayer(Player player, float force = 50f)
        {
            if (player == null) return;

            try
            {
                // Ищем Rigidbody на всех дочерних объектах
                Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();

                if (rigidbodies.Length > 0)
                {
                    Vector3 direction = player.transform.forward * -1 + Vector3.up * 10f;
                    direction.Normalize();

                    foreach (Rigidbody rb in rigidbodies)
                    {
                        if (rb != null)
                        {
                            rb.AddForce(direction * force, ForceMode.Impulse);
                        }
                    }
                    logger.LogInfo($"💥 {GetPlayerName(player)} отброшен с силой {force}");
                }
                else
                {
                    // Если Rigidbody не найден - пробуем через transform
                    Vector3 direction = player.transform.forward * -1 + Vector3.up * 10f;
                    direction.Normalize();
                    player.transform.position += direction * force * Time.deltaTime;
                    logger.LogInfo($"💥 {GetPlayerName(player)} отброшен (через transform)");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка LaunchPlayer: {ex.Message}");
            }
        }

        /// <summary>
        /// Отбросить вверх
        /// </summary>
        /// <summary>
        /// Отбросить вверх
        /// </summary>
        public static void LaunchUp(Player player, float force = 30f)
        {
            if (player == null) return;

            try
            {
                Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();

                if (rigidbodies.Length > 0)
                {
                    foreach (Rigidbody rb in rigidbodies)
                    {
                        if (rb != null)
                        {
                            rb.AddForce(Vector3.up * force, ForceMode.Impulse);
                        }
                    }
                    logger.LogInfo($"🚀 {GetPlayerName(player)} взлетел");
                }
                else
                {
                    player.transform.position += Vector3.up * force * Time.deltaTime;
                    logger.LogInfo($"🚀 {GetPlayerName(player)} взлетел (через transform)");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка LaunchUp: {ex.Message}");
            }
        }

        /// <summary>
        /// Заморозить игрока
        /// </summary>
        public static void FreezePlayer(Player player, bool freeze)
        {
            if (player == null) return;

            Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();
            foreach (Rigidbody rb in rigidbodies)
            {
                if (rb != null)
                {
                    if (freeze)
                    {
                        rb.constraints = RigidbodyConstraints.FreezeAll;
                        rb.velocity = Vector3.zero;
                    }
                    else
                    {
                        rb.constraints = RigidbodyConstraints.None;
                    }
                }
            }
            logger.LogInfo($"🧊 {GetPlayerName(player)} {(freeze ? "заморожен" : "разморожен")}");
        }

        /// <summary>


        /// <summary>
        /// Увеличить гравитацию
        /// </summary>
        public static void SetGravityScale(Player player, float scale)
        {
            if (player == null) return;
            Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();
            foreach (Rigidbody rb in rigidbodies)
            {
                if (rb != null) rb.mass *= scale;
            }
            logger.LogInfo($"⚡ Гравитация для {GetPlayerName(player)} изменена в {scale}x");
        }

        // ==========================================
        // ===== 4. ЗДОРОВЬЕ =====
        // ==========================================

        /// <summary>
        /// Нанести урон
        /// </summary>
        public static void DamagePlayer(Player player, float damage)
        {
            if (player == null || player.data == null) return;

            player.data.health -= damage;

            if (player.data.health <= 0)
            {
                player.data.health = 0;

                if (!player.data.dead)
                {
                    try
                    {
                        MethodInfo method = player.GetType().GetMethod("CallDie", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (method != null)
                        {
                            method.Invoke(player, null);
                        }
                        else
                        {
                            logger.LogWarning("Метод CallDie не найден через рефлексию!");
                        }
                    }
                    catch (Exception e)
                    {
                        logger.LogError($"Ошибка при вызове CallDie: {e}");
                    }

                    // подстраховка, если CallDie сам не выставляет флаг
                    player.data.dead = true;
                }
            }

            logger.LogInfo($"💉 {GetPlayerName(player)} получил {damage} урона (HP: {player.data.health:F0})");
        }

        /// <summary>
        /// Постепенное отнимание здоровья (корутина)
        /// </summary>
        public static IEnumerator DamageOverTime(Player player, float damagePerSecond, float duration)
        {
            if (player == null || player.data == null) yield break;

            float elapsed = 0f;
            while (elapsed < duration && player.data != null && !player.data.dead)
            {
                player.data.health -= damagePerSecond * Time.deltaTime;
                if (player.data.health <= 0)
                {
                    player.data.health = 0;
                    if (!player.data.dead)
                    {
                        try
                        {
                            MethodInfo method = player.GetType().GetMethod("CallDie", BindingFlags.Instance | BindingFlags.NonPublic);
                            if (method != null) method.Invoke(player, null);
                        }
                        catch { }
                    }
                    break;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
            logger.LogInfo($"☠️ {GetPlayerName(player)} получал {damagePerSecond} урона в секунду {duration}с");
        }

        /// <summary>
        /// Лечить игрока
        /// </summary>
        public static void HealPlayer(Player player, float amount = 100f)
        {
            if (player == null || player.data == null) return;

            bool wasDead = player.data.dead;

            player.data.health = Mathf.Min(player.data.health + amount, 100f);

            if (wasDead)
            {
                try
                {
                    MethodInfo method = player.GetType().GetMethod("CallRevive", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (method != null)
                    {
                        method.Invoke(player, null);
                    }
                    else
                    {
                        // на всякий случай — публичный вариант, если он есть
                        player.GetType().GetMethod("CallRevive", BindingFlags.Instance | BindingFlags.Public)?.Invoke(player, null);
                    }
                }
                catch (Exception e)
                {
                    logger.LogError($"Ошибка при вызове CallRevive: {e}");
                }
            }

            logger.LogInfo($"💚 {GetPlayerName(player)} вылечен на {amount} (HP: {player.data.health:F0})");
        }

        /// <summary>
        /// Убить игрока
        /// </summary>
        public static void KillPlayer(Player player)
        {
            if (player == null || player.data == null) return;
            if (!player.data.dead)
            {
                player.data.health = 0;
                try
                {
                    MethodInfo method = player.GetType().GetMethod("CallDie", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (method != null) method.Invoke(player, null);
                }
                catch { }
                logger.LogInfo($"💀 {GetPlayerName(player)} убит");
            }
        }


        // ==========================================
        // ===== RAGDOLL FUNCTIONS (БЕЗ СМЕРТИ) =====
        // ==========================================

        /// <summary>
        /// Включить Ragdoll у игрока (без смерти)
        /// </summary>
        public static void EnableRagdoll(Player player)
        {
            if (player == null) return;
            try
            {
                PlayerRagdoll ragdoll = player.refs?.ragdoll;
                if (ragdoll == null)
                {
                    logger.LogWarning($"⚠️ Ragdoll не найден у {GetPlayerName(player)}");
                    return;
                }

                // Отключаем аниматор
                Animator animator = player.refs?.animator;
                if (animator != null) animator.enabled = false;

                // Включаем физику для ВСЕХ rigidbody (включая kinematic)
                Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();
                foreach (Rigidbody rb in rigidbodies)
                {
                    if (rb != null)
                    {
                        // Сначала делаем не kinematic
                        rb.isKinematic = false;
                        rb.useGravity = true;
                        // Сбрасываем скорости чтобы не было "залипания"
                        rb.velocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                }

                logger.LogInfo($"💀 {GetPlayerName(player)} превращён в Ragdoll!");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка включения Ragdoll: {ex.Message}");
            }
        }

        /// <summary>
        /// Выключить Ragdoll (вернуть в нормальное состояние)
        /// </summary>
        public static void DisableRagdoll(Player player)
        {
            if (player == null) return;
            try
            {
                // Включаем аниматор
                Animator animator = player.refs?.animator;
                if (animator != null) animator.enabled = true;

                // Выключаем физику
                Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();
                foreach (Rigidbody rb in rigidbodies)
                {
                    if (rb != null)
                    {
                        rb.isKinematic = true;
                        rb.useGravity = false;
                        rb.velocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                }

                // Возвращаем игрока в нормальное положение
                player.transform.rotation = Quaternion.identity;

                logger.LogInfo($"🔄 {GetPlayerName(player)} восстановлен из Ragdoll!");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка выключения Ragdoll: {ex.Message}");
            }
        }

        /// <summary>
        /// Отбросить игрока с Ragdoll эффектом
        /// </summary>
        public static void RagdollLaunch(Player player, float force = 200f)
        {
            if (player == null) return;
            try
            {
                EnableRagdoll(player);

                Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();
                Vector3 direction = player.transform.forward * -1 + Vector3.up * 0.5f;
                direction.Normalize();

                foreach (Rigidbody rb in rigidbodies)
                {
                    if (rb != null)
                    {
                        rb.AddForce(direction * force, ForceMode.Impulse);
                    }
                }

                logger.LogInfo($"💀💥 {GetPlayerName(player)} превращён в Ragdoll и ОТБРОШЕН!");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка RagdollLaunch: {ex.Message}");
            }
        }

        /// <summary>
        /// Взрыв Ragdoll
        /// </summary>
        public static void RagdollExplosion(Player player, float force = 300f)
        {
            if (player == null) return;
            try
            {
                EnableRagdoll(player);

                Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();
                foreach (Rigidbody rb in rigidbodies)
                {
                    if (rb != null)
                    {
                        Vector3 randomDirection = new Vector3(
                            UnityEngine.Random.Range(-1f, 1f),
                            UnityEngine.Random.Range(0.3f, 1f),
                            UnityEngine.Random.Range(-1f, 1f)
                        ).normalized;

                        rb.AddForce(randomDirection * force * UnityEngine.Random.Range(0.5f, 1.5f), ForceMode.Impulse);
                    }
                }

                logger.LogInfo($"💀💥 {GetPlayerName(player)} ВЗОРВАН в Ragdoll!");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка RagdollExplosion: {ex.Message}");
            }
        }

        /// <summary>
        /// Подбросить вверх с Ragdoll
        /// </summary>
        public static void RagdollUp(Player player, float force = 200f)
        {
            if (player == null) return;
            try
            {
                EnableRagdoll(player);

                Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();
                foreach (Rigidbody rb in rigidbodies)
                {
                    if (rb != null)
                    {
                        rb.AddForce(Vector3.up * force, ForceMode.Impulse);
                    }
                }

                logger.LogInfo($"💀🚀 {GetPlayerName(player)} взлетел в Ragdoll!");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка RagdollUp: {ex.Message}");
            }
        }

        // ==========================================
        // ===== 5. ИНВЕНТАРЬ =====
        // ==========================================



        /// <summary>
        /// Выкинуть ВСЕ предметы из инвентаря (новый способ)
        /// </summary>
        // ==========================================
        // ===== ИНВЕНТАРЬ (ИСПРАВЛЕНО С ИСПОЛЬЗОВАНИЕМ NATIVE DropItem) =====
        // ==========================================

        /// <summary>
        /// Получить инвентарь игрока
        /// </summary>


        // ==========================================
        // ===== 6. ЭМОЦИИ (ИСПРАВЛЕНО) =====
        // ==========================================

        /// <summary>
        /// Получить компонент PlayerEmotes
        /// </summary>
        private static PlayerEmotes GetPlayerEmotes(Player player)
        {
            if (player == null) return null;
            return player.GetComponent<PlayerEmotes>();
        }

        /// <summary>
        /// Принудительная эмоция по имени анимации
        /// </summary>
        /// <summary>
        /// Принудительная эмоция по имени анимации
        /// </summary>
        /// <summary>
        /// Принудительная эмоция по имени анимации (БЕЗ ОШИБОК)
        /// </summary>
        public static void ForceEmoteByName(Player player, string animationName, float emoteLength = 2f)
        {
            if (player == null) return;
            try
            {
                // Получаем PlayerEmotes компонент
                var emotes = player.GetComponent<PlayerEmotes>();
                if (emotes != null)
                {
                    // Ищем предмет эмоции по имени
                    Item[] allItems = Resources.FindObjectsOfTypeAll<Item>();
                    Item foundEmote = null;

                    foreach (Item item in allItems)
                    {
                        if (item != null && item.emoteInfo != null)
                        {
                            if (item.emoteInfo.animationName == animationName ||
                                item.name.Contains(animationName))
                            {
                                foundEmote = item;
                                break;
                            }
                        }
                    }

                    if (foundEmote != null)
                    {
                        // Используем официальный метод воспроизведения эмоции
                        emotes.PlayEmote(foundEmote);
                        logger.LogInfo($"🎭 {GetPlayerName(player)} делает {animationName}");
                        return;
                    }
                }

                // Если не нашли предмет эмоции - пробуем через аниматор напрямую
                var animationHandler = player.refs?.animationHandler;
                if (animationHandler != null)
                {
                    // Получаем Animator
                    var animatorField = typeof(PlayerAnimationHandler).GetField("animator",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (animatorField != null)
                    {
                        Animator animator = animatorField.GetValue(animationHandler) as Animator;
                        if (animator != null)
                        {
                            // Устанавливаем параметр Emote в true
                            animator.SetBool("Emote", true);
                            // Проигрываем анимацию
                            animator.Play(animationName, 0, 0f);

                            logger.LogInfo($"🎭 {GetPlayerName(player)} делает {animationName}");

                            // Запускаем корутину для отключения эмоции
                            MonoBehaviour mono = player as MonoBehaviour;
                            if (mono != null)
                            {
                                mono.StartCoroutine(StopEmoteCoroutine(animator, emoteLength));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка эмоции: {ex.Message}");
            }
        }

        /// <summary>
        /// Корутина для остановки эмоции
        /// </summary>
        private static IEnumerator StopEmoteCoroutine(Animator animator, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (animator != null)
            {
                animator.SetBool("Emote", false);
            }
        }


        /// <summary>
        /// Принудительная эмоция по ID предмета
        /// </summary>
        public static void ForceEmoteById(Player player, byte itemId)
        {
            if (player == null) return;
            try
            {
                Item emote;
                if (ItemDatabase.TryGetItemFromID(itemId, out emote))
                {
                    var emotes = GetPlayerEmotes(player);
                    if (emotes != null)
                    {
                        var photonView = player.GetComponent<PhotonView>();
                        if (photonView != null)
                        {
                            photonView.RPC("RPC_PlayEmote", RpcTarget.All, new object[] { itemId });
                            logger.LogInfo($"🎭 {GetPlayerName(player)} делает эмоцию (ID: {itemId})");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка эмоции: {ex.Message}");
            }
        }

        /// <summary>
        /// Спам эмоциями
        /// </summary>
        public static IEnumerator SpamEmote(Player player, string animationName, float interval = 0.5f, int count = 10)
        {
            if (player == null) yield break;

            for (int i = 0; i < count; i++)
            {
                ForceEmoteByName(player, animationName);
                yield return new WaitForSeconds(interval);
            }
        }

        /// <summary>
        /// Танцующий игрок
        /// </summary>
        public static IEnumerator DanceMode(Player player, float duration = 10f)
        {
            if (player == null) yield break;

            string[] dances = new string[] { "Dance4TokTok", "JumpJack", "Handstand", "HalfBackflip" };
            float elapsed = 0f;

            while (elapsed < duration)
            {
                string randomDance = dances[UnityEngine.Random.Range(0, dances.Length)];
                ForceEmoteByName(player, randomDance, 2f);
                yield return new WaitForSeconds(0.5f);
                elapsed += 0.5f;
            }
            logger.LogInfo($"💃 {GetPlayerName(player)} закончил танцевать");
        }

        // ==========================================
        // ===== 7. НИКНЕЙМЫ =====
        // ==========================================

        /// <summary>
        /// Сменить ник
        /// </summary>
        public static void ChangeName(Player player, string newName)
        {
            if (player == null) return;
            NameSpoofer.SetPlayerName(player, newName);
            logger.LogInfo($"📝 {GetPlayerName(player)} переименован в {newName}");
        }

        /// <summary>
        /// Спам ником (менять каждую секунду)
        /// </summary>
        public static IEnumerator SpamName(Player player, string[] names, float interval = 1f)
        {
            if (player == null) yield break;

            foreach (string name in names)
            {
                NameSpoofer.SetPlayerName(player, name);
                yield return new WaitForSeconds(interval);
            }
        }

        /// <summary>
        /// Сбросить ник
        /// </summary>
        public static void ResetName(Player player)
        {
            if (player == null) return;
            NameSpoofer.ResetPlayerName(player);
            logger.LogInfo($"🔄 Ник {GetPlayerName(player)} сброшен");
        }

        // ==========================================
        // ===== 8. ПРЕДМЕТЫ =====
        // ==========================================

        /// <summary>
        /// Заспавнить предметы вокруг игрока
        /// </summary>
        public static void SpawnItemsAround(Player player, string itemName, int count = 10, float radius = 5f)
        {
            if (player == null) return;

            for (int i = 0; i < count; i++)
            {
                Vector3 randomOffset = new Vector3(
                    UnityEngine.Random.Range(-radius, radius),
                    UnityEngine.Random.Range(0f, 2f),
                    UnityEngine.Random.Range(-radius, radius)
                );
                Vector3 spawnPos = player.transform.position + randomOffset;
                SpawnItemAtPosition(itemName, spawnPos);
            }
            logger.LogInfo($"📦 Заспавнено {count} {itemName} вокруг {GetPlayerName(player)}");
        }

        /// <summary>
        /// Спавн предмета в позиции
        /// </summary>
        private static void SpawnItemAtPosition(string itemName, Vector3 position)
        {
            try
            {
                if (Player.localPlayer == null) return;

                Item foundItem = null;
                Item[] allItems = Resources.FindObjectsOfTypeAll<Item>();
                foreach (Item item in allItems)
                {
                    if (item != null)
                    {
                        string name = item.name.Replace("(Clone)", "").Trim();
                        if (name == itemName)
                        {
                            foundItem = item;
                            break;
                        }
                    }
                }

                if (foundItem != null)
                {
                    Player.localPlayer.RequestCreatePickup(foundItem, new ItemInstanceData(Guid.NewGuid()), position, Quaternion.identity);
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка спавна предмета: {ex.Message}");
            }
        }

        // ==========================================
        // ===== 9. ЗВУКИ =====
        // ==========================================

        /// <summary>
        /// Воспроизвести звук у игрока
        /// </summary>
        public static void PlaySoundAtPlayer(Player player, AudioClip clip, float volume = 1f)
        {
            if (player == null || clip == null) return;

            AudioSource source = player.GetComponent<AudioSource>();
            if (source == null) source = player.gameObject.AddComponent<AudioSource>();

            source.PlayOneShot(clip, volume);
            logger.LogInfo($"🔊 Звук воспроизведён у {GetPlayerName(player)}");
        }

        /// <summary>
        /// Зациклить звук
        /// </summary>
        public static void LoopSound(Player player, AudioClip clip, bool loop)
        {
            if (player == null) return;

            AudioSource source = player.GetComponent<AudioSource>();
            if (source == null) source = player.gameObject.AddComponent<AudioSource>();

            if (loop)
            {
                source.clip = clip;
                source.loop = true;
                source.Play();
            }
            else
            {
                source.Stop();
                source.loop = false;
                source.clip = null;
            }
            logger.LogInfo($"🔊 Звук для {GetPlayerName(player)}: {(loop ? "зациклен" : "остановлен")}");
        }

        // ==========================================
        // ===== 10. КОМБО-ПРИКОЛЫ =====
        // ==========================================

        /// <summary>
        /// Полный хаос (все эффекты сразу)
        /// </summary>
        public static void ChaosMode(Player player)
        {
            if (player == null) return;

            TeleportUp(player, 30f);
            LaunchPlayer(player, 100f);
            SetInvisible(player, true);
            logger.LogInfo($"💥 ХАОС включён для {GetPlayerName(player)}!");
        }

        /// <summary>
        /// Космический режим (нет гравитации + вверх)
        /// </summary>
        public static void SpaceMode(Player player)
        {
            if (player == null) return;
            LaunchUp(player, 50f);
            logger.LogInfo($"🚀 {GetPlayerName(player)} отправлен в космос!");
        }

        /// <summary>
        /// Супер-прыжок
        /// </summary>
        /// <summary>
        /// Супер-прыжок
        /// </summary>
        public static void SuperJump(Player player, float force = 100f)
        {
            if (player == null) return;

            try
            {
                Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();

                if (rigidbodies.Length > 0)
                {
                    foreach (Rigidbody rb in rigidbodies)
                    {
                        if (rb != null)
                        {
                            rb.AddForce(Vector3.up * force, ForceMode.Impulse);
                        }
                    }
                    logger.LogInfo($"🦘 {GetPlayerName(player)} супер-прыжок на {force} силы");
                }
                else
                {
                    player.transform.position += Vector3.up * force * Time.deltaTime;
                    logger.LogInfo($"🦘 {GetPlayerName(player)} супер-прыжок (через transform)");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка SuperJump: {ex.Message}");
            }
        }
    }
}