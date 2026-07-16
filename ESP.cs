using Content.Manager;
using Photon.Pun;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ContentWarning
{
    public static class ESPRenderer
    {
        // ----- Settings -----
        private const float HeadOffset = 2.0f;
        private const float MaxRenderDistance = 999f;

        // Colors
        private static readonly RGBAColor PlayerColor = new RGBAColor(180, 0, 255, 1f);
        private static readonly RGBAColor MonsterColor = new RGBAColor(255, 0, 0, 1f);
        private static readonly RGBAColor TriggerColor = new RGBAColor(0, 255, 255, 1f);
        private static readonly RGBAColor ItemColor = new RGBAColor(255, 255, 0, 1f);
        private static readonly RGBAColor FlashlightColor = new RGBAColor(255, 230, 120, 1f);
        private static readonly RGBAColor DefibColor = new RGBAColor(0, 255, 0, 1f);
        private static readonly RGBAColor ShockStickColor = new RGBAColor(255, 140, 0, 1f);
        private static readonly RGBAColor VideoCameraColor = new RGBAColor(90, 160, 255, 1f);
        private static readonly RGBAColor RescueHookColor = new RGBAColor(90, 160, 255, 1f);

        // Cache for special items
        private static float specialItemsTimer;
        private const float SpecialItemsInterval = 1.5f;
        private static Flashlight[] flashlights = Array.Empty<Flashlight>();
        private static Defib[] defibs = Array.Empty<Defib>();
        private static ShockStick[] shockSticks = Array.Empty<ShockStick>();
        private static VideoCamera[] videoCameras = Array.Empty<VideoCamera>();
        private static RescueHook[] rescueHooks = Array.Empty<RescueHook>();

        private static Camera cachedCamera;
        private static Player localPlayer;

        // Style for small font
        private static GUIStyle smallLabelStyle;

        // ==========================================
        // ===== ПОЛНЫЙ СПИСОК МОНСТРОВ =====
        // ==========================================
        private static readonly string[] monsterList = new string[]
        {
            "AnglerMimic",
            "BarnacleBall",
            "BigSlap",
            "Bombs",
            "Dog",
            "Ear",
            "EyeGuy",
            "Flicker",
            "Ghost",
            "Jelly",
            "Knifo",
            "Larva",
            "MimicInfiltrator",
            "Mouthe",
            "Slurper",
            "Snatcho",
            "Spider",
            "Snail",
            "Toolkit_Fan",
            "Toolkit_Hammer",
            "Toolkit_Iron",
            "Toolkit_Vaccuum",
            "Toolkit_Whisk",
            "Toolkit_Wisk",
            "Weeping",
            "Zombe"
        };

        private static GUIStyle GetSmallLabelStyle()
        {
            if (smallLabelStyle == null)
            {
                smallLabelStyle = new GUIStyle(GUI.skin.label);
                smallLabelStyle.fontSize = 10;
                smallLabelStyle.fontStyle = FontStyle.Bold;
                smallLabelStyle.alignment = TextAnchor.UpperCenter;
            }
            return smallLabelStyle;
        }

        private static void DrawString(Vector2 position, string label, Color color, bool centered = true)
        {
            Color oldColor = GUI.color;
            GUI.color = color;

            GUIContent content = new GUIContent(label);
            Vector2 size = GUI.skin.label.CalcSize(content);
            Vector2 upperLeft = centered ? position - size / 2f : position;
            GUI.Label(new Rect(upperLeft, size), content);

            GUI.color = oldColor;
        }

        // ==========================================
        // ===== MONSTER AGGRESSION INFO =====
        // ==========================================

        private static string GetMonsterAggroInfo(Bot bot)
        {
            if (bot == null) return "";

            try
            {
                Player target = bot.targetPlayer;

                if (target == null)
                {
                    FieldInfo targetField = typeof(Bot).GetField("targetPlayer",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (targetField != null)
                    {
                        target = targetField.GetValue(bot) as Player;
                    }
                }

                bool aggro = bot.aggro;
                bool attacking = bot.attacking;
                float suspicion = bot.suspicionValue;

                if (target == null && !aggro && suspicion <= 0.1f)
                {
                    return "";
                }

                string targetName = "Unknown";

                if (target != null)
                {
                    if (target == Player.localPlayer)
                    {
                        targetName = "YOU";
                    }
                    else
                    {
                        targetName = GetPlayerName(target);
                    }
                }

                string status = "";

                if (attacking)
                {
                    status = $"ATTACKING -> {targetName}";
                }
                else if (aggro)
                {
                    status = $"AGGRO -> {targetName}";
                }
                else if (suspicion > 0.5f)
                {
                    status = $"SUSPICIOUS -> {targetName}";
                }
                else if (suspicion > 0.1f)
                {
                    status = $"WATCHING -> {targetName}";
                }
                else if (target != null)
                {
                    status = $"TARGET -> {targetName}";
                }

                if (target != null)
                {
                    Vector3 botPos = GetBotCenter(bot);
                    Vector3 targetPos = GetPlayerCenter(target);
                    float dist = Vector3.Distance(botPos, targetPos);
                    status += $" [{dist:F0}m]";
                }

                return status;
            }
            catch
            {
                return "";
            }
        }

        private static Vector3 GetPlayerCenter(Player player)
        {
            if (player == null) return Vector3.zero;

            try
            {
                MethodInfo centerMethod = typeof(Player).GetMethod("Center",
                    BindingFlags.Public | BindingFlags.Instance);

                if (centerMethod != null)
                {
                    return (Vector3)centerMethod.Invoke(player, null);
                }

                return player.transform.position + Vector3.up * 1f;
            }
            catch
            {
                return player.transform.position;
            }
        }

        private static Vector3 GetBotCenter(Bot bot)
        {
            if (bot == null) return Vector3.zero;

            try
            {
                MethodInfo centerMethod = typeof(Bot).GetMethod("Center",
                    BindingFlags.Public | BindingFlags.Instance);

                if (centerMethod != null)
                {
                    return (Vector3)centerMethod.Invoke(bot, null);
                }

                FieldInfo centerField = typeof(Bot).GetField("centerTransform",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (centerField != null)
                {
                    Transform centerTransform = centerField.GetValue(bot) as Transform;
                    if (centerTransform != null)
                    {
                        return centerTransform.position;
                    }
                }

                return bot.transform.position + Vector3.up * 1f;
            }
            catch
            {
                return bot.transform.position;
            }
        }

        private static Color GetMonsterColor(Bot bot)
        {
            if (bot == null) return Color.red;

            try
            {
                if (bot.attacking)
                    return Color.red;
                else if (bot.aggro)
                    return new Color(1f, 0.3f, 0f);
                else if (bot.suspicionValue > 0.5f)
                    return Color.yellow;
                else
                    return Color.red;
            }
            catch
            {
                return Color.red;
            }
        }

        // ==========================================
        // ===== MAIN METHODS =====
        // ==========================================

        public static void Update()
        {
            if (cachedCamera == null)
            {
                cachedCamera = Camera.main;
            }

            localPlayer = Player.localPlayer;

            specialItemsTimer += Time.deltaTime;
            if (specialItemsTimer >= SpecialItemsInterval)
            {
                specialItemsTimer = 0f;
                flashlights = UnityEngine.Object.FindObjectsOfType<Flashlight>();
                defibs = UnityEngine.Object.FindObjectsOfType<Defib>();
                shockSticks = UnityEngine.Object.FindObjectsOfType<ShockStick>();
                videoCameras = UnityEngine.Object.FindObjectsOfType<VideoCamera>();
                rescueHooks = UnityEngine.Object.FindObjectsOfType<RescueHook>();
            }
        }

        public static void Render(bool showPlayers, bool showMonsters, bool showItems, bool showTriggers, bool showAggro)
        {
            if (cachedCamera == null)
            {
                cachedCamera = Camera.main;
                if (cachedCamera == null) return;
            }

            var manager = GameObjectManager.Instance;
            if (manager == null) return;

            if (showPlayers) RenderPlayers(manager.players);
            if (showMonsters) RenderMonsters(manager.monsters, showAggro);
            if (showTriggers) RenderTriggers();
            if (showItems) RenderItems();
        }

        // ==========================================
        // ===== RENDER PLAYERS =====
        // ==========================================

        private static void RenderPlayers(List<Player> players)
        {
            foreach (Player player in players)
            {
                if (player == null || player == Player.localPlayer) continue;

                Vector3 headPos = player.HeadPosition();
                if (!TryProjectToScreen(headPos, out Vector2 screenPos, out float distance)) continue;

                string playerName = GetPlayerName(player);
                string label = $"{playerName} [{distance:F1}m]";
                VisualUtil.DrawString(screenPos, label, PlayerColor, true, true);
            }
        }

        private static string GetPlayerName(Player player)
        {
            if (player == null) return "Unknown";

            try
            {
                if (player.refs != null && player.refs.view != null && player.refs.view.Controller != null)
                {
                    string photonName = player.refs.view.Controller.NickName;
                    if (!string.IsNullOrEmpty(photonName))
                    {
                        return photonName;
                    }
                }
            }
            catch { }

            string name = player.name;
            if (name.Contains("(Clone)"))
            {
                name = name.Replace("(Clone)", "").Trim();
            }

            if (string.IsNullOrEmpty(name) || name == "Player")
            {
                return $"Player_{player.GetHashCode()}";
            }

            return name;
        }

        // ==========================================
        // ===== RENDER MONSTERS (СОРТИРОВКА ПО СПИСКУ) =====
        // ==========================================

        private static void RenderMonsters(List<Bot> monsters, bool showAggro)
        {
            // Создаем список для сортировки
            List<Bot> sortedMonsters = new List<Bot>(monsters);

            // Сортируем монстров по порядку в monsterList
            sortedMonsters.Sort((a, b) =>
            {
                if (a == null && b == null) return 0;
                if (a == null) return 1;
                if (b == null) return -1;

                string nameA = GetMonsterTypeName(a);
                string nameB = GetMonsterTypeName(b);

                int indexA = GetMonsterIndex(nameA);
                int indexB = GetMonsterIndex(nameB);

                return indexA.CompareTo(indexB);
            });

            // Рендерим отсортированных монстров
            foreach (Bot monster in sortedMonsters)
            {
                if (monster == null) continue;

                Vector3 headPos = monster.transform.position + Vector3.up * HeadOffset;
                if (!TryProjectToScreen(headPos, out Vector2 screenPos, out float distance)) continue;

                string monsterName = GetMonsterDisplayName(monster);
                Color mainColor = GetMonsterColor(monster);

                string label = $"{monsterName} [{distance:F1}m]";
                DrawString(screenPos, label, mainColor, true);

                if (showAggro)
                {
                    string aggroInfo = GetMonsterAggroInfo(monster);

                    if (!string.IsNullOrEmpty(aggroInfo))
                    {
                        Vector2 aggroPos = screenPos;
                        aggroPos.y += 18f;

                        Color aggroColor = Color.white;
                        if (monster.attacking)
                            aggroColor = Color.red;
                        else if (monster.aggro)
                            aggroColor = new Color(1f, 0.5f, 0f);
                        else if (monster.suspicionValue > 0.5f)
                            aggroColor = Color.yellow;
                        else
                            aggroColor = new Color(0.7f, 0.7f, 0.7f);

                        GUIStyle smallStyle = GetSmallLabelStyle();
                        GUI.color = aggroColor;

                        GUIContent content = new GUIContent(aggroInfo);
                        Vector2 size = smallStyle.CalcSize(content);
                        Vector2 upperLeft = new Vector2(aggroPos.x - size.x / 2f, aggroPos.y);
                        GUI.Label(new Rect(upperLeft, size), content, smallStyle);
                        GUI.color = Color.white;
                    }
                }
            }
        }

        // ==========================================
        // ===== HELPER METHODS ДЛЯ РАБОТЫ СО СПИСКОМ =====
        // ==========================================

        /// <summary>
        /// Получить индекс монстра в списке
        /// </summary>
        private static int GetMonsterIndex(string monsterName)
        {
            for (int i = 0; i < monsterList.Length; i++)
            {
                if (string.Equals(monsterList[i], monsterName, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return int.MaxValue;
        }

        /// <summary>
        /// Получить тип монстра (пытается найти реальное имя через компоненты)
        /// </summary>
        private static string GetMonsterTypeName(Bot monster)
        {
            if (monster == null) return "Unknown";

            try
            {
                // === СПОСОБ 1: Ищем MonsterSyncer и пытаемся получить имя из Player ===
                MonsterSyncer syncer = monster.GetComponent<MonsterSyncer>();
                if (syncer != null)
                {
                    FieldInfo playerField = typeof(MonsterSyncer).GetField("player",
                        BindingFlags.NonPublic | BindingFlags.Instance);

                    if (playerField != null)
                    {
                        Player player = playerField.GetValue(syncer) as Player;
                        if (player != null)
                        {
                            string playerName = GetPlayerNameFromMonster(player);
                            if (!string.IsNullOrEmpty(playerName) && playerName != "Player")
                            {
                                return playerName;
                            }
                        }
                    }
                }

                // === СПОСОБ 2: Пытаемся получить имя из компонента Player ===
                Player monsterPlayer = monster.GetComponent<Player>();
                if (monsterPlayer != null)
                {
                    string playerName = GetPlayerNameFromMonster(monsterPlayer);
                    if (!string.IsNullOrEmpty(playerName) && playerName != "Player")
                    {
                        return playerName;
                    }
                }

                // === СПОСОБ 3: Ищем через имя объекта ===
                string rawName = monster.name;
                if (rawName.Contains("(Clone)"))
                {
                    rawName = rawName.Replace("(Clone)", "").Trim();
                }

                // Проверяем по списку известных монстров
                foreach (string knownName in monsterList)
                {
                    if (string.Equals(rawName, knownName, StringComparison.OrdinalIgnoreCase))
                    {
                        return knownName;
                    }
                }

                // === СПОСОБ 4: Ищем через родительский объект ===
                Transform parent = monster.transform.parent;
                while (parent != null)
                {
                    string parentName = parent.name;
                    if (parentName.Contains("(Clone)"))
                    {
                        parentName = parentName.Replace("(Clone)", "").Trim();
                    }

                    foreach (string knownName in monsterList)
                    {
                        if (string.Equals(parentName, knownName, StringComparison.OrdinalIgnoreCase))
                        {
                            return knownName;
                        }
                    }
                    parent = parent.parent;
                }

                return rawName;
            }
            catch
            {
                return monster.name ?? "Unknown";
            }
        }

        /// <summary>
        /// Получить имя монстра из компонента Player
        /// </summary>
        private static string GetPlayerNameFromMonster(Player player)
        {
            if (player == null) return null;

            try
            {
                // Пытаемся получить имя через refs.view.Controller.NickName
                if (player.refs != null && player.refs.view != null && player.refs.view.Controller != null)
                {
                    string photonName = player.refs.view.Controller.NickName;
                    if (!string.IsNullOrEmpty(photonName))
                    {
                        return photonName;
                    }
                }

                // Пытаемся получить через photonView
                PhotonView view = player.GetComponent<PhotonView>();
                if (view != null && view.Controller != null)
                {
                    string photonName = view.Controller.NickName;
                    if (!string.IsNullOrEmpty(photonName))
                    {
                        return photonName;
                    }
                }

                string name = player.name;
                if (name.Contains("(Clone)"))
                {
                    name = name.Replace("(Clone)", "").Trim();
                }

                return name;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Получить отображаемое имя монстра
        /// </summary>
        private static string GetMonsterDisplayName(Bot monster)
        {
            if (monster == null) return "Unknown";
            return GetMonsterTypeName(monster);
        }

        // ==========================================
        // ===== RENDER TRIGGERS =====
        // ==========================================

        private static void RenderTriggers()
        {
            foreach (var trigger in UnityEngine.Object.FindObjectsOfType<PlayerController>())
            {
                if (trigger == null) continue;

                Vector3 headPos = trigger.transform.position + Vector3.up * HeadOffset;
                if (!TryProjectToScreen(headPos, out Vector2 screenPos, out float distance)) continue;

                string label = $"Trigger [{distance:F1}m]";
                VisualUtil.DrawString(screenPos, label, TriggerColor, true, true);
            }
        }

        // ==========================================
        // ===== RENDER ITEMS =====
        // ==========================================

        private static void RenderItems()
        {
            var manager = GameObjectManager.Instance;

            foreach (ItemInstance item in manager.items)
            {
                if (item == null) continue;
                if (!TryProjectToScreen(item.transform.position, out Vector2 screenPos, out float distance)) continue;

                string itemName = CleanName(item.name);
                string label = $"{itemName} [{distance:F1}m]";
                VisualUtil.DrawString(screenPos, label, ItemColor, true, true);
            }

            DrawTypedGroup(flashlights, "Flashlight", FlashlightColor);
            DrawTypedGroup(defibs, "Defibrillator", DefibColor);
            DrawTypedGroup(shockSticks, "Shock Stick", ShockStickColor);
            DrawTypedGroup(videoCameras, "Video Camera", VideoCameraColor);
            DrawTypedGroup(rescueHooks, "Rescue Hook", RescueHookColor);
        }

        private static void DrawTypedGroup<T>(T[] objects, string label, RGBAColor color) where T : MonoBehaviour
        {
            if (objects == null) return;

            foreach (T obj in objects)
            {
                if (obj == null) continue;
                if (!TryProjectToScreen(obj.transform.position, out Vector2 screenPos, out float distance)) continue;

                VisualUtil.DrawString(screenPos, $"{label} [{distance:F1}m]", color, true, true);
            }
        }

        // ==========================================
        // ===== HELPER METHODS =====
        // ==========================================

        private static string CleanName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName)) return "Item";
            return rawName.Contains("(Clone)") ? rawName.Replace("(Clone)", "").Trim() : rawName;
        }

        private static bool TryProjectToScreen(Vector3 worldPos, out Vector2 screenPos, out float distance)
        {
            screenPos = default;
            distance = Vector3.Distance(cachedCamera.transform.position, worldPos);

            if (distance > MaxRenderDistance)
            {
                return false;
            }

            Vector3 projected = cachedCamera.WorldToScreenPoint(worldPos);
            if (projected.z <= 0f)
            {
                return false;
            }

            screenPos = new Vector2(projected.x, Screen.height - projected.y);
            return true;
        }
    }
}