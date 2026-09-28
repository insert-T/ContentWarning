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
        // ==========================================
        // ===== НАСТРОЙКИ =====
        // ==========================================
        public static bool ShowPlayerBox = false;
        public static bool ShowPlayerCornerBox = false;
        public static bool ShowPlayerNames = true;
        public static bool ShowPlayerDistance = true;
        public static bool ShowPlayerTracers = false;
        public static bool ShowPlayerSkeleton = false;

        public static bool ShowMonsterBox = false;
        public static bool ShowMonsterCornerBox = false;
        public static bool ShowMonsterNames = true;
        public static bool ShowMonsterDistance = true;
        public static bool ShowMonsterTracers = false;

        public static bool ShowAggro = false;

        // ==========================================
        // ===== КОНСТАНТЫ =====
        // ==========================================
        private const float HeadOffset = 2.0f;
        private const float SpecialItemsInterval = 1.5f;

        // ==========================================
        // ===== ЦВЕТА =====
        // ==========================================
        // ==========================================
        // ===== НАСТРОЙКИ ЦВЕТОВ =====
        // ==========================================
        // ==========================================
        // ===== ЦВЕТА (теперь публичные и изменяемые) =====
        // ==========================================
        public static RGBAColor PlayerColor = new RGBAColor(72, 184, 255, 1f);
        public static RGBAColor MonsterColor = new RGBAColor(255, 105, 92, 1f);
        public static RGBAColor TriggerColor = new RGBAColor(70, 220, 210, 1f);
        public static RGBAColor ItemColor = new RGBAColor(255, 198, 76, 1f);
        public static RGBAColor FlashlightColor = new RGBAColor(255, 230, 120, 1f);
        public static RGBAColor DefibColor = new RGBAColor(0, 255, 0, 1f);
        public static RGBAColor ShockStickColor = new RGBAColor(255, 140, 0, 1f);
        public static RGBAColor VideoCameraColor = new RGBAColor(90, 160, 255, 1f);
        public static RGBAColor RescueHookColor = new RGBAColor(90, 160, 255, 1f);
        public static Color CustomAggroColor = new Color(1f, 0.5f, 0f);

        public static Color CustomPlayerColor = new Color(0.28f, 0.72f, 1f);
        public static Color CustomMonsterColor = new Color(1f, 0.32f, 0.28f);
        public static Color CustomItemColor = new Color(1f, 0.78f, 0.20f);
        public static Color CustomTriggerColor = new Color(0.25f, 0.86f, 0.82f);
        public static Color CustomFlashlightColor = new Color(1f, 0.9f, 0.47f);
        public static Color CustomDefibColor = new Color(0.32f, 0.95f, 0.55f);
        public static Color CustomShockStickColor = new Color(1f, 0.58f, 0.20f);
        public static Color CustomVideoCameraColor = new Color(0.35f, 0.63f, 1f);
        public static Color CustomRescueHookColor = new Color(0.35f, 0.63f, 1f);

        public static void SetAggroColor(Color color) { CustomAggroColor = color; }
        public static void SetPlayerColor(Color color) { PlayerColor = new RGBAColor(color); }
        public static void SetMonsterColor(Color color) { MonsterColor = new RGBAColor(color); }
        public static void SetItemColor(Color color) { ItemColor = new RGBAColor(color); }
        public static void SetTriggerColor(Color color) { TriggerColor = new RGBAColor(color); }
        public static void SetFlashlightColor(Color color) { FlashlightColor = new RGBAColor(color); }
        public static void SetDefibColor(Color color) { DefibColor = new RGBAColor(color); }
        public static void SetShockStickColor(Color color) { ShockStickColor = new RGBAColor(color); }
        public static void SetVideoCameraColor(Color color) { VideoCameraColor = new RGBAColor(color); }
        public static void SetRescueHookColor(Color color) { RescueHookColor = new RGBAColor(color); }

        // ==========================================
        // ===== КЭШ =====
        // ==========================================
        private static Camera cachedCamera;
        private static Player localPlayer;
        private static float maxRenderDistance = 150f;
        private static Texture2D whiteTexture;

        private static float specialItemsTimer;
        private static Flashlight[] flashlights = Array.Empty<Flashlight>();
        private static Defib[] defibs = Array.Empty<Defib>();
        private static ShockStick[] shockSticks = Array.Empty<ShockStick>();
        private static VideoCamera[] videoCameras = Array.Empty<VideoCamera>();
        private static RescueHook[] rescueHooks = Array.Empty<RescueHook>();

        // ==========================================
        // ===== СПИСОК ИЗВЕСТНЫХ МОНСТРОВ =====
        // ==========================================
        private static readonly string[] KnownMonsters = new string[]
        {
            "AnglerMimic", "BarnacleBall", "BigSlap", "Bombs", "Dog", "Ear",
            "EyeGuy", "Flicker", "Ghost", "Jelly", "Knifo", "Larva",
            "MimicInfiltrator", "Mouthe", "Slurper", "Snatcho", "Spider",
            "Snail", "Toolkit_Fan", "Toolkit_Hammer", "Toolkit_Iron",
            "Toolkit_Vaccuum", "Toolkit_Whisk", "Toolkit_Wisk",
            "Weeping", "Zombe"
        };

        // ==========================================
        // ===== КЭШ ОБЪЕКТОВ =====
        // ==========================================
        private static class ESPCache
        {
            public static float LastUpdate = 0f;
            public const float UpdateInterval = 0.35f;

            public static List<Player> Players = new List<Player>();
            public static List<Bot> Monsters = new List<Bot>();
            public static List<ItemInstance> Items = new List<ItemInstance>();
            public static List<PlayerController> Triggers = new List<PlayerController>();
            public static List<Bot> SortedMonsters = new List<Bot>();

            public static void Update()
            {
                if (Time.time - LastUpdate < UpdateInterval) return;
                LastUpdate = Time.time;

                var manager = GameObjectManager.Instance;
                if (manager == null) return;

                Players.Clear();
                Players.AddRange(manager.players);

                Monsters.Clear();
                Monsters.AddRange(manager.monsters);

                Items.Clear();
                Items.AddRange(manager.items);

                Triggers.Clear();
                Triggers.AddRange(UnityEngine.Object.FindObjectsOfType<PlayerController>());
            }
        }

        // ==========================================
        // ===== ИНИЦИАЛИЗАЦИЯ =====
        // ==========================================
        private static void InitTexture()
        {
            if (whiteTexture == null)
            {
                whiteTexture = new Texture2D(1, 1);
                whiteTexture.SetPixel(0, 0, Color.white);
                whiteTexture.Apply();
            }
        }

        // ==========================================
        // ===== ПУБЛИЧНЫЕ МЕТОДЫ =====
        // ==========================================
        public static void SetMaxDistance(float distance)
        {
            maxRenderDistance = distance;
        }

        public static void Update()
        {
            if (cachedCamera == null || !cachedCamera.isActiveAndEnabled)
                cachedCamera = Camera.main;

            localPlayer = Player.localPlayer;
            ESPCache.Update();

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

            InitTexture();

            if (showPlayers) RenderPlayers(ESPCache.Players);
            if (showMonsters) RenderMonsters(ESPCache.Monsters, showAggro);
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
                if (player == null || player == localPlayer) continue;
                if (player.data == null || player.data.dead) continue;

                Vector3 headPos = player.HeadPosition();
                if (!TryProjectToScreen(headPos, out Vector2 screenPos, out float distance)) continue;

                Rect bounds = GetPlayerBounds(player, headPos);
                Color color = CustomPlayerColor;
                string name = GetPlayerName(player);

                if (ShowPlayerBox) DrawBox(bounds, color);
                if (ShowPlayerCornerBox) DrawCornerBox(bounds, color);
                if (ShowPlayerTracers) DrawTracer(player.transform.position, color);
                if (ShowPlayerSkeleton) DrawSkeleton(player, color);

                string label = "";
                if (ShowPlayerNames) label += name;
                if (ShowPlayerDistance) label += $" [{distance:F1}m]";

                if (!string.IsNullOrEmpty(label))
                    DrawStyledLabel(screenPos, label, color);
            }
        }

        // ==========================================
        // ===== RENDER MONSTERS =====
        // ==========================================
        private static void RenderMonsters(List<Bot> monsters, bool showAggro)
        {
            ESPCache.SortedMonsters.Clear();
            if (monsters != null)
                ESPCache.SortedMonsters.AddRange(monsters);

            ESPCache.SortedMonsters.Sort((a, b) =>
            {
                if (a == null && b == null) return 0;
                if (a == null) return 1;
                if (b == null) return -1;

                string nameA = GetMonsterName(a);
                string nameB = GetMonsterName(b);

                int indexA = GetMonsterIndex(nameA);
                int indexB = GetMonsterIndex(nameB);

                return indexA.CompareTo(indexB);
            });

            foreach (Bot monster in ESPCache.SortedMonsters)
            {
                if (monster == null) continue;

                Vector3 headPos = monster.transform.position + Vector3.up * HeadOffset;
                if (!TryProjectToScreen(headPos, out Vector2 screenPos, out float distance)) continue;

                Rect bounds = GetBounds(monster.transform.position);
                Color color = GetMonsterColor(monster);
                string name = GetMonsterName(monster);

                if (ShowMonsterBox) DrawBox(bounds, color);
                if (ShowMonsterCornerBox) DrawCornerBox(bounds, color);
                if (ShowMonsterTracers) DrawTracer(monster.transform.position, color);

                string label = "";
                if (ShowMonsterNames) label += name;
                if (ShowMonsterDistance) label += $" [{distance:F1}m]";

                if (!string.IsNullOrEmpty(label))
                    DrawStyledLabel(screenPos, label, color);

                if (showAggro)
                {
                    string aggroInfo = GetMonsterAggroInfo(monster);
                    if (!string.IsNullOrEmpty(aggroInfo))
                    {
                        Vector2 aggroPos = screenPos;
                        aggroPos.y += 18f;

                        Color aggroColor = Color.white;
                        if (monster.attacking) aggroColor = new Color(1f, 0.32f, 0.28f);
                        else if (monster.aggro) aggroColor = new Color(1f, 0.58f, 0.20f);
                        else if (monster.suspicionValue > 0.5f) aggroColor = new Color(1f, 0.78f, 0.20f);
                        else aggroColor = new Color(0.62f, 0.70f, 0.78f);

                        DrawStyledLabel(aggroPos, aggroInfo, aggroColor);
                    }
                }
            }
        }

        // ==========================================
        // ===== ПОЛУЧЕНИЕ ИМЕНИ МОНСТРА =====
        // ==========================================
        private static string GetMonsterName(Bot monster)
        {
            if (monster == null) return "Unknown";

            try
            {
                // 1. Пытаемся получить через MonsterSyncer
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
                                return playerName;
                        }
                    }
                }

                // 2. Пытаемся получить через Player
                Player monsterPlayer = monster.GetComponent<Player>();
                if (monsterPlayer != null)
                {
                    string playerName = GetPlayerNameFromMonster(monsterPlayer);
                    if (!string.IsNullOrEmpty(playerName) && playerName != "Player")
                        return playerName;
                }

                // 3. Получаем имя GameObject
                string name = monster.gameObject.name;
                if (name.Contains("(Clone)"))
                    name = name.Replace("(Clone)", "").Trim();

                // 4. Проверяем по известному списку
                foreach (string known in KnownMonsters)
                {
                    if (string.Equals(name, known, StringComparison.OrdinalIgnoreCase))
                        return known;
                }

                // 5. Проверяем родителя
                Transform parent = monster.transform.parent;
                while (parent != null)
                {
                    string parentName = parent.name;
                    if (parentName.Contains("(Clone)"))
                        parentName = parentName.Replace("(Clone)", "").Trim();

                    foreach (string known in KnownMonsters)
                    {
                        if (string.Equals(parentName, known, StringComparison.OrdinalIgnoreCase))
                            return known;
                    }
                    parent = parent.parent;
                }

                // 6. Проверяем дочерние объекты с MeshRenderer
                Renderer[] renderers = monster.GetComponentsInChildren<Renderer>();
                foreach (Renderer renderer in renderers)
                {
                    if (renderer == null || renderer.gameObject == null) continue;
                    string childName = renderer.gameObject.name;
                    if (childName.Contains("(Clone)"))
                        childName = childName.Replace("(Clone)", "").Trim();

                    foreach (string known in KnownMonsters)
                    {
                        if (string.Equals(childName, known, StringComparison.OrdinalIgnoreCase))
                            return known;
                    }

                    if (!string.IsNullOrEmpty(childName) &&
                        childName != "Bot" &&
                        childName != "Character" &&
                        childName != "Monster" &&
                        childName != "Model" &&
                        childName != "Body" &&
                        childName != "Mesh")
                        return childName;
                }

                // 7. Пытаемся получить через тип
                string typeName = monster.GetType().Name;
                if (!string.IsNullOrEmpty(typeName) &&
                    typeName != "Bot" &&
                    typeName != "Character" &&
                    typeName != "Monster")
                {
                    typeName = typeName.Replace("AI", "").Replace("Controller", "").Replace("Behaviour", "");
                    return typeName;
                }

                // 8. Если имя "Bot" или "Character" - пробуем найти префаб
                if (name == "Bot" || name == "Character" || name == "Monster")
                {
                    // Ищем по префабу
                    GameObject prefab = GetPrefabFromBot(monster);
                    if (prefab != null)
                    {
                        string prefabName = prefab.name;
                        if (prefabName.Contains("(Clone)"))
                            prefabName = prefabName.Replace("(Clone)", "").Trim();

                        foreach (string known in KnownMonsters)
                        {
                            if (string.Equals(prefabName, known, StringComparison.OrdinalIgnoreCase))
                                return known;
                        }

                        if (prefabName != "Bot" && prefabName != "Character" && prefabName != "Monster")
                            return prefabName;
                    }
                }

                // 9. Последняя попытка - ищем в дочерних объектах по ключевым словам
                Transform[] allChildren = monster.GetComponentsInChildren<Transform>();
                foreach (Transform child in allChildren)
                {
                    string childName = child.name;
                    if (childName.Contains("(Clone)"))
                        childName = childName.Replace("(Clone)", "").Trim();

                    foreach (string known in KnownMonsters)
                    {
                        if (string.Equals(childName, known, StringComparison.OrdinalIgnoreCase))
                            return known;
                    }
                }

                return "Monster";
            }
            catch
            {
                return "Monster";
            }
        }

        private static GameObject GetPrefabFromBot(Bot bot)
        {
            try
            {
                // Пробуем через MonsterSyncer
                MonsterSyncer syncer = bot.GetComponent<MonsterSyncer>();
                if (syncer != null)
                {
                    FieldInfo prefabField = typeof(MonsterSyncer).GetField("prefab",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (prefabField != null)
                    {
                        GameObject prefab = prefabField.GetValue(syncer) as GameObject;
                        if (prefab != null)
                            return prefab;
                    }
                }

                // Пробуем через Bot
                FieldInfo botPrefabField = typeof(Bot).GetField("prefab",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (botPrefabField != null)
                {
                    GameObject prefab = botPrefabField.GetValue(bot) as GameObject;
                    if (prefab != null)
                        return prefab;
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private static int GetMonsterIndex(string monsterName)
        {
            for (int i = 0; i < KnownMonsters.Length; i++)
            {
                if (string.Equals(KnownMonsters[i], monsterName, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return int.MaxValue;
        }

        // ==========================================
        // ===== RENDER TRIGGERS =====
        // ==========================================
        private static void RenderTriggers()
        {
            foreach (var trigger in ESPCache.Triggers)
            {
                if (trigger == null) continue;

                Vector3 worldPos = trigger.transform.position + Vector3.up * HeadOffset;
                if (!TryProjectToScreen(worldPos, out Vector2 screenPos, out float distance)) continue;

                string label = $"Trigger [{distance:F1}m]";
                DrawStyledLabel(screenPos, label, CustomTriggerColor);
            }
        }

        // ==========================================
        // ===== RENDER ITEMS =====
        // ==========================================
        private static void RenderItems()
        {
            foreach (ItemInstance item in ESPCache.Items)
            {
                if (item == null) continue;
                if (IsSpecialItem(item)) continue;
                if (!TryProjectToScreen(item.transform.position, out Vector2 screenPos, out float distance)) continue;

                string itemName = CleanName(item.name);
                string label = $"{itemName} [{distance:F1}m]";
                DrawStyledLabel(screenPos, label, CustomItemColor);
            }

            DrawTypedGroup(flashlights, "Flashlight", CustomFlashlightColor);
            DrawTypedGroup(defibs, "Defibrillator", CustomDefibColor);
            DrawTypedGroup(shockSticks, "Shock Stick", CustomShockStickColor);
            DrawTypedGroup(videoCameras, "Video Camera", CustomVideoCameraColor);
            DrawTypedGroup(rescueHooks, "Rescue Hook", CustomRescueHookColor);
        }

        private static bool IsSpecialItem(ItemInstance item)
        {
            if (item == null) return false;

            GameObject obj = item.gameObject;

            if (obj.GetComponent<Flashlight>() != null) return true;
            if (obj.GetComponent<Defib>() != null) return true;
            if (obj.GetComponent<ShockStick>() != null) return true;
            if (obj.GetComponent<VideoCamera>() != null) return true;
            if (obj.GetComponent<RescueHook>() != null) return true;

            string name = item.name.ToLower();
            if (name.Contains("flashlight")) return true;
            if (name.Contains("defib")) return true;
            if (name.Contains("shock")) return true;
            if (name.Contains("video") || name.Contains("camera")) return true;
            if (name.Contains("rescue") || name.Contains("hook")) return true;

            return false;
        }

        private static void DrawTypedGroup<T>(T[] objects, string label, Color color) where T : MonoBehaviour
        {
            if (objects == null) return;

            foreach (T obj in objects)
            {
                if (obj == null) continue;
                if (!TryProjectToScreen(obj.transform.position, out Vector2 screenPos, out float distance)) continue;

                string fullLabel = $"{label} [{distance:F1}m]";
                DrawStyledLabel(screenPos, fullLabel, color);
            }
        }

        // ==========================================
        // ===== РИСОВАНИЕ =====
        // ==========================================
        public static void DrawBox(Rect rect, Color color, float thickness = 1.5f)
        {
            Color oldColor = GUI.color;
            GUI.color = color;

            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), ESPStyle.GetBackgroundTexture());
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), ESPStyle.GetBackgroundTexture());
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), ESPStyle.GetBackgroundTexture());
            GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), ESPStyle.GetBackgroundTexture());

            GUI.color = oldColor;
        }

        public static void DrawCornerBox(Rect rect, Color color, float thickness = 2f, float length = 10f)
        {
            Color oldColor = GUI.color;
            GUI.color = color;

            GUI.DrawTexture(new Rect(rect.x, rect.y, length, thickness), ESPStyle.GetBackgroundTexture());
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, length), ESPStyle.GetBackgroundTexture());
            GUI.DrawTexture(new Rect(rect.x + rect.width - length, rect.y, length, thickness), ESPStyle.GetBackgroundTexture());
            GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, length), ESPStyle.GetBackgroundTexture());
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, length, thickness), ESPStyle.GetBackgroundTexture());
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - length, thickness, length), ESPStyle.GetBackgroundTexture());
            GUI.DrawTexture(new Rect(rect.x + rect.width - length, rect.y + rect.height - thickness, length, thickness), ESPStyle.GetBackgroundTexture());
            GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y + rect.height - length, thickness, length), ESPStyle.GetBackgroundTexture());

            GUI.color = oldColor;
        }

        private static void DrawTracer(Vector3 worldPos, Color color, float thickness = 1f)
        {
            Vector3 screenPos = cachedCamera.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0) return;

            Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height - 6f);
            Vector2 targetPos = new Vector2(screenPos.x, Screen.height - screenPos.y);

            Color oldColor = GUI.color;
            GUI.color = color;

            float length = Vector2.Distance(screenCenter, targetPos);
            float angle = Mathf.Atan2(targetPos.y - screenCenter.y, targetPos.x - screenCenter.x) * Mathf.Rad2Deg;

            Matrix4x4 oldMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, screenCenter);
            GUI.DrawTexture(new Rect(screenCenter.x, screenCenter.y, length, thickness), ESPStyle.GetBackgroundTexture());
            GUI.matrix = oldMatrix;

            GUI.color = oldColor;
        }

        private static void DrawStyledLabel(Vector2 screenPos, string text, Color color)
        {
            // screenPos is already converted to Unity GUI coordinates by TryProjectToScreen.
            // Do not flip Y here: doing so makes labels jump to the opposite side of the target.
            ESPStyle.DrawStyled(screenPos, text, color);
        }

        // ==========================================
        // ===== SKELETON =====
        // ==========================================
        private static Vector2 WorldToScreen(Vector3 worldPos)
        {
            if (cachedCamera == null)
                return new Vector2(-10000f, -10000f);

            Vector3 screen = cachedCamera.WorldToScreenPoint(worldPos);
            if (screen.z <= 0.01f)
                return new Vector2(-10000f, -10000f);

            return new Vector2(screen.x, Screen.height - screen.y);
        }

        private static void DrawSkeleton(Player player, Color color)
        {
            if (player == null) return;

            Animator animator = player.GetComponent<Animator>();
            if (animator == null) return;

            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            Transform chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            Transform upperChest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);

            Transform leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform leftShoulder = animator.GetBoneTransform(HumanBodyBones.LeftShoulder);

            Transform rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightShoulder);

            Transform leftUpperLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            Transform leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);

            Transform rightUpperLeg = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            Transform rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);

            Vector3 rootPos = player.transform.position;

            Vector2 headPos = WorldToScreen(head != null ? head.position : rootPos + Vector3.up * 2.2f);
            Vector2 chestPos = WorldToScreen(chest != null ? chest.position : (upperChest != null ? upperChest.position : rootPos + Vector3.up * 1.5f));
            Vector2 spinePos = WorldToScreen(spine != null ? spine.position : rootPos + Vector3.up * 1.0f);
            Vector2 hipsPos = WorldToScreen(hips != null ? hips.position : rootPos + Vector3.up * 0.5f);

            Transform leftArmStart = leftShoulder != null ? leftShoulder : leftUpperArm;
            Transform rightArmStart = rightShoulder != null ? rightShoulder : rightUpperArm;

            Vector2 leftArmPos = WorldToScreen(leftUpperArm != null ? leftUpperArm.position : rootPos + Vector3.left * 0.5f + Vector3.up * 1.5f);
            Vector2 leftHandPos = WorldToScreen(leftHand != null ? leftHand.position : rootPos + Vector3.left * 0.8f + Vector3.up * 1.2f);

            Vector2 rightArmPos = WorldToScreen(rightUpperArm != null ? rightUpperArm.position : rootPos + Vector3.right * 0.5f + Vector3.up * 1.5f);
            Vector2 rightHandPos = WorldToScreen(rightHand != null ? rightHand.position : rootPos + Vector3.right * 0.8f + Vector3.up * 1.2f);

            Vector2 leftLegPos = WorldToScreen(leftUpperLeg != null ? leftUpperLeg.position : rootPos + Vector3.left * 0.3f + Vector3.up * 0.5f);
            Vector2 leftFootPos = WorldToScreen(leftFoot != null ? leftFoot.position : rootPos + Vector3.left * 0.3f);

            Vector2 rightLegPos = WorldToScreen(rightUpperLeg != null ? rightUpperLeg.position : rootPos + Vector3.right * 0.3f + Vector3.up * 0.5f);
            Vector2 rightFootPos = WorldToScreen(rightFoot != null ? rightFoot.position : rootPos + Vector3.right * 0.3f);

            float thickness = 1.5f;

            DrawLine(hipsPos, spinePos, color, thickness);
            DrawLine(spinePos, chestPos, color, thickness);
            DrawLine(chestPos, headPos, color, thickness);

            if (leftArmStart != null)
                DrawLine(WorldToScreen(leftArmStart.position), leftArmPos, color, thickness);
            DrawLine(leftArmPos, leftHandPos, color, thickness);

            if (rightArmStart != null)
                DrawLine(WorldToScreen(rightArmStart.position), rightArmPos, color, thickness);
            DrawLine(rightArmPos, rightHandPos, color, thickness);

            DrawLine(hipsPos, leftLegPos, color, thickness);
            DrawLine(leftLegPos, leftFootPos, color, thickness);

            DrawLine(hipsPos, rightLegPos, color, thickness);
            DrawLine(rightLegPos, rightFootPos, color, thickness);
        }



        public static void DrawLine(Vector2 from, Vector2 to, Color color, float thickness = 1f)
        {
            Color oldColor = GUI.color;
            GUI.color = color;

            float length = Vector2.Distance(from, to);
            float angle = Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;

            Matrix4x4 oldMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, from);
            GUI.DrawTexture(new Rect(from.x, from.y, length, thickness), ESPStyle.GetBackgroundTexture());
            GUI.matrix = oldMatrix;

            GUI.color = oldColor;
        }

        // ==========================================
        // ===== ПОЛУЧЕНИЕ ГРАНИЦ =====
        // ==========================================
        private static Rect GetPlayerBounds(Player player, Vector3 headWorldPos, float widthRatio = 0.40f)
        {
            if (player == null || cachedCamera == null)
                return new Rect();

            Vector3 feetWorldPos = player.transform.position;

            Vector3 feet = cachedCamera.WorldToScreenPoint(feetWorldPos);
            Vector3 head = cachedCamera.WorldToScreenPoint(headWorldPos);

            if (feet.z <= 0.01f || head.z <= 0.01f)
                return new Rect();

            float screenHeight = Mathf.Abs(head.y - feet.y);
            if (screenHeight < 1f || float.IsNaN(screenHeight) || float.IsInfinity(screenHeight))
                return new Rect();

            // Use the actual projected body center instead of anchoring the box to the head.
            // This keeps the box centered even when the model's pivot/head is offset.
            float centerX = (feet.x + head.x) * 0.5f;
            float screenWidth = Mathf.Max(2f, screenHeight * widthRatio);

            float x = centerX - screenWidth * 0.5f;
            float top = Mathf.Max(head.y, feet.y);
            float bottom = Mathf.Min(head.y, feet.y);
            float y = Screen.height - top;
            float height = top - bottom;

            return new Rect(x, y, screenWidth, height);
        }

        private static Rect GetBounds(Vector3 worldPos, float height = 2.5f, float widthRatio = 0.40f)
        {
            if (cachedCamera == null)
                return new Rect();

            Vector3 feet = cachedCamera.WorldToScreenPoint(worldPos);
            Vector3 head = cachedCamera.WorldToScreenPoint(worldPos + Vector3.up * height);

            if (feet.z <= 0.01f || head.z <= 0.01f)
                return new Rect();

            float screenHeight = Mathf.Abs(head.y - feet.y);
            if (screenHeight < 1f || float.IsNaN(screenHeight) || float.IsInfinity(screenHeight))
                return new Rect();

            float screenWidth = Mathf.Max(2f, screenHeight * widthRatio);
            float centerX = (feet.x + head.x) * 0.5f;

            float top = Mathf.Max(head.y, feet.y);
            float bottom = Mathf.Min(head.y, feet.y);
            float y = Screen.height - top;
            float heightPx = top - bottom;

            return new Rect(centerX - screenWidth * 0.5f, y, screenWidth, heightPx);
        }

        // ==========================================
        // ===== ЦВЕТ МОНСТРА =====
        // ==========================================
        private static Color GetMonsterColor(Bot bot)
        {
            if (bot == null) return CustomMonsterColor;

            try
            {
                if (bot.attacking)
                    return Color.red;
                else if (bot.aggro)
                    return new Color(1f, 0.3f, 0f);
                else if (bot.suspicionValue > 0.5f)
                    return Color.yellow;
                else
                    return CustomMonsterColor; // вместо MonsterColor.GetColor()
            }
            catch
            {
                return CustomMonsterColor;
            }
        }

        // ==========================================
        // ===== РАБОТА С ИМЕНАМИ =====
        // ==========================================
        private static string GetPlayerName(Player player)
        {
            if (player == null) return "Unknown";

            try
            {
                if (player.refs != null && player.refs.view != null && player.refs.view.Controller != null)
                {
                    string photonName = player.refs.view.Controller.NickName;
                    if (!string.IsNullOrEmpty(photonName))
                        return photonName;
                }
            }
            catch { }

            string name = player.name;
            if (name.Contains("(Clone)"))
                name = name.Replace("(Clone)", "").Trim();

            if (string.IsNullOrEmpty(name) || name == "Player")
                return $"Player_{player.GetHashCode()}";

            return name;
        }

        private static string GetPlayerNameFromMonster(Player player)
        {
            if (player == null) return null;

            try
            {
                if (player.refs != null && player.refs.view != null && player.refs.view.Controller != null)
                {
                    string photonName = player.refs.view.Controller.NickName;
                    if (!string.IsNullOrEmpty(photonName))
                        return photonName;
                }

                PhotonView view = player.GetComponent<PhotonView>();
                if (view != null && view.Controller != null)
                {
                    string photonName = view.Controller.NickName;
                    if (!string.IsNullOrEmpty(photonName))
                        return photonName;
                }

                string name = player.name;
                if (name.Contains("(Clone)"))
                    name = name.Replace("(Clone)", "").Trim();

                return name;
            }
            catch
            {
                return null;
            }
        }

        // ==========================================
        // ===== AGGRO INFO =====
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
                        target = targetField.GetValue(bot) as Player;
                }

                bool aggro = bot.aggro;
                bool attacking = bot.attacking;
                float suspicion = bot.suspicionValue;

                if (target == null && !aggro && suspicion <= 0.1f)
                    return "";

                string targetName = "Unknown";
                if (target != null)
                {
                    if (target == localPlayer)
                        targetName = "YOU";
                    else
                        targetName = GetPlayerName(target);
                }

                string status = "";
                if (attacking)
                    status = $"⚔️ {targetName}";
                else if (aggro)
                    status = $"❗ {targetName}";
                else if (suspicion > 0.5f)
                    status = $"❓ {targetName}";
                else if (suspicion > 0.1f)
                    status = $"👀 {targetName}";
                else if (target != null)
                    status = $"🎯 {targetName}";

                if (target != null)
                {
                    Vector3 botPos = GetBotCenter(bot);
                    Vector3 targetPos = GetPlayerCenter(target);
                    float dist = Vector3.Distance(botPos, targetPos);
                    status += $" {dist:F0}m";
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
                    return (Vector3)centerMethod.Invoke(player, null);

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
                    return (Vector3)centerMethod.Invoke(bot, null);

                FieldInfo centerField = typeof(Bot).GetField("centerTransform",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (centerField != null)
                {
                    Transform centerTransform = centerField.GetValue(bot) as Transform;
                    if (centerTransform != null)
                        return centerTransform.position;
                }

                return bot.transform.position + Vector3.up * 1f;
            }
            catch
            {
                return bot.transform.position;
            }
        }
        public static void SetTextSize(int size)
        {
            ESPStyle.SetFontSize(size);
        }

        // ==========================================
        // ===== ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ =====
        // ==========================================
        private static string CleanName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName)) return "Item";
            return rawName.Contains("(Clone)") ? rawName.Replace("(Clone)", "").Trim() : rawName;
        }

        private static bool TryProjectToScreen(Vector3 worldPos, out Vector2 screenPos, out float distance)
        {
            screenPos = default;
            distance = 0f;

            if (cachedCamera == null)
                return false;

            distance = Vector3.Distance(cachedCamera.transform.position, worldPos);
            if (float.IsNaN(distance) || float.IsInfinity(distance) || distance > maxRenderDistance)
                return false;

            Vector3 projected = cachedCamera.WorldToScreenPoint(worldPos);
            if (projected.z <= 0.01f ||
                float.IsNaN(projected.x) || float.IsNaN(projected.y) ||
                float.IsInfinity(projected.x) || float.IsInfinity(projected.y))
                return false;

            screenPos = new Vector2(projected.x, Screen.height - projected.y);
            return true;
        }
    }
}