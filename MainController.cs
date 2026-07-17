using BepInEx.Logging;
using Content.Manager;
using DefaultNamespace;
using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ContentWarning
{

    public class MainController : MonoBehaviour
    {
        public static ManualLogSource logger = BepInEx.Logging.Logger.CreateLogSource("INSERT.CC");


        // lev-pravo, verh-niz, shiri-ysji, vyshe-nije


        public bool MenuOpen;
        public Rect MenuRect = new Rect(400, 200, 200, 260);

        // Toggle состояния для дополнительных меню
        public bool ShowEspMenu;
        public Rect EspMenuRect = new Rect(605, 200, 250, 250);

        public bool ShowGameMenu;
        public Rect GameMenuRect = new Rect(400, 200, 350, 600);

        public bool ShowSelfMenu;
        public Rect SelfMenuRect = new Rect(810, 200, 250, 350);

        public bool ShowPlayersMenu;
        public Rect PlayersMenuRect = new Rect(1015, 200, 350, 400); // Оставим 400, будет меняться динамически

        public bool ShowSpawnMenu;
        public Rect SpawnMenuRect = new Rect(1220, 200, 200, 150);

        public bool ShowRoomMenu;
        public Rect RoomMenuRect = new Rect(1020, 200, 750, 640);


        private bool showSceneInfo = true;
        private Rect sceneInfoRect = new Rect(10, 10, 260, 200);

        // Сохраненные состояния для восстановления
        private bool savedEspState;
        private bool savedSelfState;
        private bool savedPlayersState;
        private bool savedSpawnState;
        private bool savedRoomState;
        private bool savedGameState;

        // Переменные для Game Menu
        public bool slowMonsters = false;
        public bool freezeMonsters = false;
        // Переменные для батареи
        private bool infBattery = false;
        private float timeSinceLastUpdate = 0f;
        private float updateInterval = 1f;
        private List<Flashlight> flashlights;
        private List<Defib> defibs;
        private List<ShockStick> shockSticks;
        private List<RescueHook> rescueHooks;
        private List<Flare> flares;
        private List<VideoCamera> videoCameras;
        private float timeSinceLastUpdate2 = 0f;
        private float updateInterval3 = 1f;


        // ===== TROLL MENU =====
        public bool ShowTrollMenu;
        public Rect TrollMenuRect = new Rect(400, 200, 400, 550);
        private Vector2 trollScrollPos = Vector2.zero;
        private Player selectedTrollTarget = null;
        private float trollUpdateTimer = 0f;
        private bool savedTrollState;
        private string[] trollEmoteNames = new string[] { "Dance4TokTok", "JumpJack", "Handstand", "HalfBackflip", "PushUp", "ThumbsUp", "Peace", "Shrug" };
        private string[] trollNameSpam = new string[] { "Noob", "LOL", "XD", "Fail", "EZ", "GG", "Hacker", "Cheater" };

        // В MainController.cs добавить (после других полей):
        public DIFFICULTY selectedDifficulty = DIFFICULTY.medium;
        private string[] difficultyNames = new string[] { "Very Easy", "Easy", "Medium", "Hard", "Very Hard" };
        private int[] difficultyValues = new int[] { 10, 50, 100, 150, 200 };
        // Добавить к существующим полям
        public bool rainbowFaceAll = false;
        public float rainbowSpeed = 0.1f;


        // Показывать ли меню визора
        public bool ShowVisorMenu;
        public Rect VisorMenuRect = new Rect(400, 300, 350, 300);
        private float aggroUpdateTimer = 0f;
        private bool aggroForceActive = false; // Флаг принудительной агрессии
        private float aggroUpdateCooldown = 0f; // Таймер обновления
        // Сохраненные состояния для восстановления
        private bool savedVisorState;

        // Ввод текста для визора
        private string visorInputText = "";
        private string selectedVisorPlayerName = "";
        private Player selectedVisorPlayer = null;
        private Vector2 visorScrollPos = Vector2.zero;
        private float visorUpdateTimer = 0f;
        private string[] visorPresets = new string[] { "X", ":)", ":D", "O_o", "|-(", "<3", "K", "O.o" };

        // В MainController.cs добавить:
        public int selectedLevel = 0;
        private string[] levelNames = new string[] { "🏭 Factory", "⛏️ Mines", "⚓ Harbour" };
        private string[] levelSceneNames = new string[] { "FactoryScene", "MinesScene", "HarbourScene" };

        // Переменные для Self меню
        public bool infHealth = false;
        public bool infStamina = false;
        public bool infOxy = false;
        public bool infJump = false;
        public float speedMultiplier = 2.3f;
        private float minSpeed = 0.5f;
        private float maxSpeed = 10f;

        // Переменные для ESP
        public bool espPlayers = false;
        public bool espMonsters = false;
        public bool espItems = false;
        public bool espTriggers = false;
        public bool espAggro = false;
        // Переменные для денег
        private string moneyInput = "1000";

        public bool noClipEnabled = false;
        public float noClipSpeed = 10f;
        // Список игроков для меню Players
        private Player[] allPlayers;
        private float playersUpdateTime = 0f;
        private float playersUpdateInterval = 2f;

        // Выбранный игрок для управления
        private Player selectedPlayer = null;
        private Vector2 playersScrollPos = Vector2.zero;


        public bool ShowAggroMenu;
        public Rect AggroMenuRect = new Rect(400, 200, 250, 300);
        private bool savedAggroState;
        private Player selectedAggroTarget = null;
        private Vector2 aggroScrollPos = Vector2.zero;


        /// <summary>
        /// Установить уровень для следующего погружения
        /// </summary>
        public void SetLevel(int levelIndex)
        {
            if (SurfaceNetworkHandler.RoomStats != null)
            {
                // Ищем поле LevelToPlay в RoomStats
                FieldInfo levelField = typeof(RoomStatsHolder).GetField("LevelToPlay",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (levelField != null && levelField.FieldType == typeof(int))
                {
                    levelField.SetValue(SurfaceNetworkHandler.RoomStats, levelIndex);
                    logger.LogInfo($"✅ Уровень установлен на: {levelSceneNames[levelIndex]}");
                }
                else
                {
                    // Пробуем найти свойство
                    PropertyInfo levelProp = typeof(RoomStatsHolder).GetProperty("LevelToPlay",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (levelProp != null && levelProp.PropertyType == typeof(int))
                    {
                        levelProp.SetValue(SurfaceNetworkHandler.RoomStats, levelIndex);
                        logger.LogInfo($"✅ Уровень установлен на: {levelSceneNames[levelIndex]}");
                    }
                    else
                    {
                        logger.LogError("❌ Не удалось найти LevelToPlay в RoomStats!");
                    }
                }
            }
            else
            {
                logger.LogError("❌ RoomStats не инициализирован!");
            }
        }

        /// <summary>
        /// Получить текущий уровень
        /// </summary>
        private string GetCurrentLevelName()
        {
            if (SurfaceNetworkHandler.RoomStats != null)
            {
                FieldInfo levelField = typeof(RoomStatsHolder).GetField("LevelToPlay",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (levelField != null && levelField.FieldType == typeof(int))
                {
                    int currentLevel = (int)levelField.GetValue(SurfaceNetworkHandler.RoomStats);
                    if (currentLevel >= 0 && currentLevel < levelNames.Length)
                    {
                        return levelNames[currentLevel];
                    }
                }
            }
            return "Unknown";
        }


        private void OnGUI()
        {
            UITheme.EnsureInitialized();

            if (showSceneInfo)
            {
                SceneInfo.Update();

                string sceneType = SceneInfo.GetSceneType();
                string sceneName = SceneInfo.GetSceneName();
                int buildIndex = SceneInfo.GetSceneBuildIndex();
                int currentDifficulty = GetCurrentDifficulty1();
                string difficultyText = GetDifficultyName(currentDifficulty);

                // Цвет в зависимости от сцены
                if (SceneInfo.IsUnderwater())
                    GUI.color = Color.cyan;
                else if (SceneInfo.IsOnSurface())
                    GUI.color = Color.green;
                else if (SceneInfo.IsInMainMenu())
                    GUI.color = Color.yellow;
                else
                    GUI.color = Color.white;

                GUIStyle smallStyle = new GUIStyle(GUI.skin.label);
                smallStyle.fontSize = 12;
                smallStyle.fontStyle = FontStyle.Bold;

                string label = $"{sceneType} [{buildIndex}]";
                Vector2 size = smallStyle.CalcSize(new GUIContent(label));
                GUI.Label(new Rect(10, 10, size.x + 20, size.y + 10), label, smallStyle);

                if (!SceneInfo.IsInMainMenu())
                {
                    string diffLabel = $"Difficulty: {difficultyText}";
                    Vector2 diffSize = smallStyle.CalcSize(new GUIContent(diffLabel));
                    GUI.Label(new Rect(10, 10 + size.y + 5, diffSize.x + 20, diffSize.y + 10), diffLabel, smallStyle);
                }

                GUI.color = Color.white;
            }
            // Главное меню
            if (MenuOpen)
            {
                MenuRect = GUILayout.Window(1, MenuRect, MainWindow, "Insightware | INSERT", UITheme.Window());
            }
            // В методе OnGUI(), после других меню:
            if (ShowTrollMenu)
            {
                TrollMenuRect = GUILayout.Window(10, TrollMenuRect, TrollWindow, "🎭 Troll Menu | Insightware", UITheme.Window());
            }
            // Дополнительные меню
            if (ShowEspMenu)
            {
                EspMenuRect = GUILayout.Window(2, EspMenuRect, EspWindow, "ESP | Insightware", UITheme.Window());
            }
            if (ShowSelfMenu)
            {
                SelfMenuRect = GUILayout.Window(3, SelfMenuRect, SelfWindow, "Self | Insightware", UITheme.Window());
            }
            if (ShowPlayersMenu)
            {
                PlayersMenuRect = GUILayout.Window(4, PlayersMenuRect, PlayersWindow, "Players | Insightware", UITheme.Window());
            }
            if (ShowVisorMenu)
            {
                VisorMenuRect = GUILayout.Window(7, VisorMenuRect, VisorWindow, "Visor Control | Insightware", UITheme.Window());
            }
            if (ShowSpawnMenu)
            {
                SpawnMenuRect = GUILayout.Window(5, SpawnMenuRect, SpawnWindow, "Spawn | Insightware", UITheme.Window());
            }
            if (ShowRoomMenu)
            {
                RoomMenuRect = GUILayout.Window(6, RoomMenuRect, RoomWindow, "Room | Insightware", UITheme.Window());
            }
            if (ShowGameMenu)
            {
                GameMenuRect = GUILayout.Window(8, GameMenuRect, GameWindow, "Game Menu | Insightware", UITheme.Window());
            }
            // В OnGUI() после других меню
            if (ShowAggroMenu)
            {
                AggroMenuRect = GUILayout.Window(9, AggroMenuRect, AggroWindow, "Aggression Target", UITheme.Window());
            }
            // Рендерим ESP
            if (espPlayers || espMonsters || espItems || espTriggers || espAggro)
            {
                ESPRenderer.Render(espPlayers, espMonsters, espItems, espTriggers, espAggro);
            }
        }


        private string GetDifficultyName(int difficulty)
        {
            switch (difficulty)
            {
                case 10: return "Very Easy";
                case 50: return "Easy";
                case 100: return "Medium";
                case 150: return "Hard";
                case 200: return "Very Hard";
                default: return $"Unknown ({difficulty})";
            }
        }

        public static int GetCurrentDifficulty1()
        {
            if (SurfaceNetworkHandler.RoomStats != null)
            {
                // Пробуем получить через свойство
                PropertyInfo diffProp = typeof(RoomStatsHolder).GetProperty("Difficulty",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (diffProp != null)
                {
                    return (int)diffProp.GetValue(SurfaceNetworkHandler.RoomStats);
                }

                // Если свойства нет - ищем поле
                FieldInfo diffField = typeof(RoomStatsHolder).GetField("_difficulty",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (diffField != null)
                {
                    return (int)diffField.GetValue(SurfaceNetworkHandler.RoomStats);
                }
            }
            return (int)DIFFICULTY.medium; // По умолчанию Medium
        }

        // Метод получения сложности


        private void AggroWindow(int windowID)
        {
            UITheme.SectionLabel("Select Target");
            GUILayout.Label("Monsters will aggro on:", UITheme.Label);

            // Обновляем список игроков
            if (Time.time - aggroUpdateTimer > 1f)
            {
                allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();
                aggroUpdateTimer = Time.time;
            }

            // Текущий выбранный игрок
            if (selectedAggroTarget != null)
            {
                string targetName = GetPlayerName(selectedAggroTarget);
                bool isLocal = selectedAggroTarget == Player.localPlayer;

                GUILayout.Label($"Target: {targetName}{(isLocal ? " (YOU)" : "")}", UITheme.Header);

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Clear Target", GUILayout.Height(25)))
                {
                    selectedAggroTarget = null;
                    aggroForceActive = false; // Отключаем постоянную агрессию
                    logger.LogInfo("Агрессия отключена");
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label("No target selected", UITheme.Label);
            }

            GUILayout.Space(5);
            UITheme.SectionLabel("Players");

            // Список игроков
            aggroScrollPos = GUILayout.BeginScrollView(aggroScrollPos, GUILayout.Width(230), GUILayout.Height(150));

            if (allPlayers != null && allPlayers.Length > 0)
            {
                foreach (Player player in allPlayers)
                {
                    if (player == null) continue;
                    if (player.ai) continue;

                    bool isLocal = player == Player.localPlayer;
                    bool isSelected = selectedAggroTarget == player;
                    string playerName = GetPlayerName(player);
                    string status = isLocal ? " (YOU)" : "";

                    GUI.backgroundColor = isSelected ? UITheme.Accent : Color.gray;

                    if (GUILayout.Button($"{playerName}{status}", GUILayout.Height(28)))
                    {
                        selectedAggroTarget = player;
                        aggroForceActive = true; // Включаем постоянную агрессию
                        aggroUpdateCooldown = 0f;
                        logger.LogInfo($"Агрессия включена на {playerName}");
                        SetAllMonstersAggro(player);
                    }

                    GUI.backgroundColor = Color.gray;
                }
            }
            else
            {
                GUILayout.Label("No players found", UITheme.Label);
            }

            GUILayout.EndScrollView();

            GUILayout.Space(5);

            // Кнопка Apply (если выбран игрок)
            if (selectedAggroTarget != null)
            {
                GUI.color = UITheme.Accent;
                if (GUILayout.Button($"Aggro on {GetPlayerName(selectedAggroTarget)}", GUILayout.Height(35)))
                {
                    SetAllMonstersAggro(selectedAggroTarget);
                }
                GUI.color = Color.white;
            }

            GUI.DragWindow();
        }

        public void ToggleNoClip()
        {
            noClipEnabled = !noClipEnabled;
            if (noClipEnabled)
            {
                NoClipController.Speed = noClipSpeed;
                NoClipController.Enable();
                logger.LogInfo($"🔓 NoClip включен (Скорость: {noClipSpeed:F1})");
            }
            else
            {
                NoClipController.Disable();
                logger.LogInfo("🔒 NoClip выключен");
            }
        }

        /// <summary>
        /// Обновить скорость NoClip
        /// </summary>
        public void UpdateNoClipSpeed(float newSpeed)
        {
            noClipSpeed = Mathf.Clamp(newSpeed, 1f, 50f);
            NoClipController.Speed = noClipSpeed;
            logger.LogInfo($"NoClip скорость: {noClipSpeed:F1}");
        }

        private void VisorWindow(int windowID)
        {
            // ===== ВЕРХНЯЯ ЧАСТЬ: ВЫБОР ИГРОКА =====
            GUILayout.Label("=== Select Player ===", GUILayout.Height(25));

            // Обновляем список игроков
            if (Time.time - visorUpdateTimer > 1f)
            {
                allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();
                visorUpdateTimer = Time.time;
            }

            // Список игроков
            visorScrollPos = GUILayout.BeginScrollView(visorScrollPos, GUILayout.Width(330), GUILayout.Height(120));

            if (allPlayers != null && allPlayers.Length > 0)
            {
                foreach (Player player in allPlayers)
                {
                    if (player == null) continue;

                    bool isSelected = selectedVisorPlayer == player;
                    string playerName = VisorController.GetPlayerName(player);
                    bool isLocal = player == Player.localPlayer;
                    bool isRainbowEnabled = RainbowFace.IsPlayerRainbowEnabled(player);

                    GUILayout.BeginHorizontal();

                    GUI.backgroundColor = isSelected ? UITheme.Accent : Color.gray;

                    string buttonText = isLocal ? $"{playerName} (YOU)" : playerName;
                    if (GUILayout.Button(buttonText, GUILayout.Height(25), GUILayout.Width(180)))
                    {
                        selectedVisorPlayer = player;
                        selectedVisorPlayerName = playerName;
                        logger.LogInfo($"Selected visor player: {playerName}");
                    }

                    GUI.backgroundColor = Color.gray;

                    // Показываем текущий текст визора
                    string currentText = VisorController.GetVisorText(player);
                    GUILayout.Label(isRainbowEnabled ? "*" : currentText, UITheme.Label, GUILayout.Width(40));

                    // Индикатор радуги
                    GUI.color = isRainbowEnabled ? UITheme.ToggleOn : UITheme.TextMuted;
                    GUILayout.Label(isRainbowEnabled ? "ON" : "OFF", GUILayout.Width(30));

                    GUI.color = Color.white;
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.Label("No players found", UITheme.Label);
            }

            GUILayout.EndScrollView();

            GUILayout.Space(5);

            // ===== СРЕДНЯЯ ЧАСТЬ: УПРАВЛЕНИЕ ВИЗОРОМ =====
            if (selectedVisorPlayer != null)
            {
                // Имя выбранного игрока
                GUILayout.Label($"Selected: {selectedVisorPlayerName}", UITheme.Header);

                GUILayout.Space(5);

                // ===== РАЗДЕЛ: ТЕКСТ =====
                UITheme.SectionLabel("Text Control");

                GUILayout.Label("Enter text (max 3 chars):", UITheme.Label);

                GUILayout.BeginHorizontal();

                visorInputText = GUILayout.TextField(visorInputText, GUILayout.Height(30), GUILayout.Width(120));

                if (GUILayout.Button("Apply", GUILayout.Height(30), GUILayout.Width(60)))
                {
                    if (!string.IsNullOrEmpty(visorInputText))
                    {
                        VisorController.SetVisorText(selectedVisorPlayer, visorInputText);
                        logger.LogInfo($"Set visor text to '{visorInputText}' for {selectedVisorPlayerName}");
                    }
                }

                if (GUILayout.Button("Clear", GUILayout.Height(30), GUILayout.Width(60)))
                {
                    visorInputText = "";
                }

                GUILayout.EndHorizontal();

                GUILayout.Space(5);

                // Быстрые пресеты текста
                GUILayout.Label("Presets:", UITheme.Label);

                GUILayout.BeginHorizontal();

                foreach (string preset in visorPresets)
                {
                    if (GUILayout.Button(preset, GUILayout.Height(25), GUILayout.Width(40)))
                    {
                        VisorController.SetVisorText(selectedVisorPlayer, preset);
                        visorInputText = preset;
                        logger.LogInfo($"Set visor text to '{preset}' for {selectedVisorPlayerName}");
                    }
                }

                GUILayout.EndHorizontal();

                GUILayout.Space(10);

                // ===== РАЗДЕЛ: РАДУЖНЫЙ ВИЗОР =====
                UITheme.SectionLabel("Rainbow Face");

                bool isRainbowOn = RainbowFace.IsPlayerRainbowEnabled(selectedVisorPlayer);

                GUILayout.BeginHorizontal();

                if (UITheme.DrawToggleButton("Rainbow", isRainbowOn, 30f) != isRainbowOn)
                {
                    ToggleRainbowForPlayer(selectedVisorPlayer);
                }

                // Кнопка применения радуги ко всем
                if (GUILayout.Button("Apply to All", GUILayout.Height(30)))
                {
                    bool state = !rainbowFaceAll;
                    if (state)
                    {
                        VisorController.SetRainbowForAll(true, rainbowSpeed);
                        rainbowFaceAll = true;
                        logger.LogInfo("Радуга включена для всех игроков");
                    }
                    else
                    {
                        VisorController.SetRainbowForAll(false);
                        rainbowFaceAll = false;
                        logger.LogInfo("Радуга выключена для всех игроков");
                    }
                }

                GUILayout.EndHorizontal();

                // Настройка скорости радуги
                GUILayout.Space(5);
                GUILayout.Label($"Speed: {rainbowSpeed:F2}", GUILayout.Height(20));
                float newSpeed = GUILayout.HorizontalSlider(rainbowSpeed, 0.01f, 1f, GUILayout.Height(20));
                if (newSpeed != rainbowSpeed)
                {
                    UpdateRainbowSpeed(newSpeed);
                }

                GUILayout.Space(10);

                // ===== ДОПОЛНИТЕЛЬНЫЕ НАСТРОЙКИ =====
                GUILayout.Label("=== Additional ===", GUILayout.Height(20));

                GUILayout.BeginHorizontal();

                // Случайный текст
                if (GUILayout.Button("🎲 Random Text", GUILayout.Height(25)))
                {
                    string[] randomTexts = new string[] { "X", "?!", "O_O", ">-<", "*_*", "T_T", "^_^", ":O", ">_>", "<_<" };
                    string random = randomTexts[UnityEngine.Random.Range(0, randomTexts.Length)];
                    VisorController.SetVisorText(selectedVisorPlayer, random);
                    visorInputText = random;
                    logger.LogInfo($"Set random visor text '{random}' for {selectedVisorPlayerName}");
                }

                // Сброс к ":)"
                if (GUILayout.Button("Reset :)", GUILayout.Height(25)))
                {
                    VisorController.SetVisorText(selectedVisorPlayer, ":)");
                    visorInputText = ":)";
                    logger.LogInfo($"Reset visor to ':)' for {selectedVisorPlayerName}");
                }

                // Очистить
                if (GUILayout.Button("Empty", GUILayout.Height(25)))
                {
                    VisorController.SetVisorText(selectedVisorPlayer, "");
                    visorInputText = "";
                    logger.LogInfo($"Cleared visor for {selectedVisorPlayerName}");
                }

                GUILayout.EndHorizontal();

                GUILayout.Space(10);

                // ===== ПРИМЕНЕНИЕ КО ВСЕМ ИГРОКАМ =====
                GUILayout.Label("=== Apply to All ===", GUILayout.Height(20));

                GUILayout.BeginHorizontal();

                if (GUILayout.Button("📢 Apply Text", GUILayout.Height(25)))
                {
                    if (!string.IsNullOrEmpty(visorInputText))
                    {
                        foreach (Player player in allPlayers)
                        {
                            if (player != null && !player.ai)
                            {
                                VisorController.SetVisorText(player, visorInputText);
                            }
                        }
                        logger.LogInfo($"Applied visor text '{visorInputText}' to ALL players");
                    }
                }

                if (GUILayout.Button("🔄 Random All", GUILayout.Height(25)))
                {
                    string[] randomTexts = new string[] { "X", "?!", "O_O", ">-<", "*_*", "T_T", "^_^", ":O", ">_>", "<_<" };
                    foreach (Player player in allPlayers)
                    {
                        if (player != null && !player.ai)
                        {
                            string random = randomTexts[UnityEngine.Random.Range(0, randomTexts.Length)];
                            VisorController.SetVisorText(player, random);
                        }
                    }
                    logger.LogInfo("Applied random visor text to ALL players");
                }

                if (GUILayout.Button("🌈 Rainbow All", GUILayout.Height(25)))
                {
                    bool state = !rainbowFaceAll;
                    if (state)
                    {
                        VisorController.SetRainbowForAll(true, rainbowSpeed);
                        rainbowFaceAll = true;
                        logger.LogInfo($"🌈 Радуга включена для всех игроков");
                    }
                    else
                    {
                        VisorController.SetRainbowForAll(false);
                        rainbowFaceAll = false;
                        logger.LogInfo("🌈 Радуга выключена для всех игроков");
                    }
                }

                GUILayout.EndHorizontal();
            }
            else
            {
                GUI.color = Color.yellow;
                GUILayout.Label("Select a player from the list above", GUILayout.Height(30));
                GUI.color = Color.white;
            }

            GUI.DragWindow();
        }

        private void MainWindow(int windowID)
        {
            ShowSelfMenu = GUILayout.Toggle(ShowSelfMenu, " Self", GUILayout.Height(30));
            ShowPlayersMenu = GUILayout.Toggle(ShowPlayersMenu, " Players", GUILayout.Height(30));
            ShowEspMenu = GUILayout.Toggle(ShowEspMenu, " ESP", GUILayout.Height(30));
            ShowTrollMenu = GUILayout.Toggle(ShowTrollMenu, " Troll", GUILayout.Height(30));
            ShowVisorMenu = GUILayout.Toggle(ShowVisorMenu, " Visor changer", GUILayout.Height(30));
            ShowSpawnMenu = GUILayout.Toggle(ShowSpawnMenu, " Spawn", GUILayout.Height(30));
            ShowRoomMenu = GUILayout.Toggle(ShowRoomMenu, " Room", GUILayout.Height(30));
            ShowGameMenu = GUILayout.Toggle(ShowGameMenu, " Game", GUILayout.Height(30));

            GUI.DragWindow();
        }





        /// <summary>
        /// Окно Troll Menu
        /// </summary>
        private void TrollWindow(int windowID)
        {
            // Обновляем список игроков
            if (Time.time - trollUpdateTimer > 1f)
            {
                allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();
                trollUpdateTimer = Time.time;
            }

            // ==========================================
            // ===== ВЫБОР ЦЕЛИ =====
            // ==========================================
            GUILayout.Label("=== Select Target ===", UITheme.Header);
            GUILayout.Space(3);

            trollScrollPos = GUILayout.BeginScrollView(trollScrollPos, GUILayout.Width(380), GUILayout.Height(100));

            if (allPlayers != null && allPlayers.Length > 0)
            {
                foreach (Player player in allPlayers)
                {
                    if (player == null || player.ai) continue;

                    bool isLocal = player == Player.localPlayer;
                    bool isSelected = selectedTrollTarget == player;
                    string playerName = GetPlayerName(player);
                    string status = isLocal ? " (YOU)" : "";

                    GUI.backgroundColor = isSelected ? UITheme.Accent : Color.gray;

                    if (GUILayout.Button($"{playerName}{status}", GUILayout.Height(25)))
                    {
                        selectedTrollTarget = player;
                        logger.LogInfo($"🎯 Выбран {playerName} для троллинга");
                    }

                    GUI.backgroundColor = Color.gray;
                }
            }
            else
            {
                GUILayout.Label("No players found", UITheme.Label);
            }

            GUILayout.EndScrollView();

            GUILayout.Space(5);

            if (selectedTrollTarget == null)
            {
                GUI.color = Color.yellow;
                GUILayout.Label("⚠️ Select a player first!", UITheme.Label);
                GUI.color = Color.white;
                GUI.DragWindow();
                return;
            }

            string targetName = GetPlayerName(selectedTrollTarget);
            bool isLocalTarget = selectedTrollTarget == Player.localPlayer;

            GUILayout.Label($"🎯 Target: {targetName}{(isLocalTarget ? " (YOU)" : "")}", UITheme.Header);
            GUILayout.Space(5);

            // ==========================================
            // ===== РАЗДЕЛ 1: ТЕЛЕПОРТЫ =====
            // ==========================================
            GUILayout.Label("=== Teleport ===", UITheme.Header);
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("⬆️ Up 50m", GUILayout.Height(28)))
            {
                TrollFunctions.TeleportUp(selectedTrollTarget, 50f);
            }

            if (GUILayout.Button("⬇️ Under Map", GUILayout.Height(28)))
            {
                TrollFunctions.TeleportUnderMap(selectedTrollTarget);
            }

            if (GUILayout.Button("🎲 Random", GUILayout.Height(28)))
            {
                TrollFunctions.TeleportRandom(selectedTrollTarget);
            }

            if (GUILayout.Button("📍 To Me", GUILayout.Height(28)))
            {
                TrollFunctions.TeleportToMe(selectedTrollTarget);
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // ==========================================
            // ===== РАЗДЕЛ 2: ФИЗИКА =====
            // ==========================================
            GUILayout.Label("=== Physics ===", UITheme.Header);
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("💥 Launch", GUILayout.Height(28)))
            {
                TrollFunctions.LaunchPlayer(selectedTrollTarget, 1250f);
            }

            if (GUILayout.Button("🚀 Launch Up", GUILayout.Height(28)))
            {
                TrollFunctions.LaunchUp(selectedTrollTarget, 1250f);
            }

            if (GUILayout.Button("🧊 Freeze", GUILayout.Height(28)))
            {
                TrollFunctions.FreezePlayer(selectedTrollTarget, true);
            }

            if (GUILayout.Button("🧊 Unfreeze", GUILayout.Height(28)))
            {
                TrollFunctions.FreezePlayer(selectedTrollTarget, false);
            }

            GUILayout.EndHorizontal();

            // ==========================================
            // ===== РАЗДЕЛ: RAGDOLL =====
            // ==========================================
            GUILayout.Label("=== Ragdoll ===", UITheme.Header);
            GUILayout.BeginHorizontal();

            GUI.color = new Color(1f, 0.3f, 0.3f);
            if (GUILayout.Button("💀 Ragdoll", GUILayout.Height(28)))
            {
                TrollFunctions.EnableRagdoll(selectedTrollTarget);
            }
            GUI.color = Color.white;

            GUI.color = new Color(0.3f, 0.8f, 0.3f);
            if (GUILayout.Button("🔄 Restore", GUILayout.Height(28)))
            {
                TrollFunctions.DisableRagdoll(selectedTrollTarget);
            }
            GUI.color = Color.white;

            if (GUILayout.Button("💀💥 Launch", GUILayout.Height(28)))
            {
                TrollFunctions.RagdollLaunch(selectedTrollTarget, 300f);
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            GUI.color = new Color(1f, 0.2f, 0.2f);
            if (GUILayout.Button("💀💥 EXPLODE", GUILayout.Height(28)))
            {
                TrollFunctions.RagdollExplosion(selectedTrollTarget, 400f);
            }
            GUI.color = Color.white;

            GUI.color = new Color(0.3f, 0.5f, 1f);
            if (GUILayout.Button("💀🚀 Fly Up", GUILayout.Height(28)))
            {
                TrollFunctions.RagdollUp(selectedTrollTarget, 300f);
            }
            GUI.color = Color.white;

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            if (GUILayout.Button("🌌 No Gravity", GUILayout.Height(28)))
            {
                TrollFunctions.DisableGravity(selectedTrollTarget, true);
            }

            if (GUILayout.Button("🌌 Gravity On", GUILayout.Height(28)))
            {
                TrollFunctions.DisableGravity(selectedTrollTarget, false);
            }

            if (GUILayout.Button("⚡ Gravity x10", GUILayout.Height(28)))
            {
                TrollFunctions.SetGravityScale(selectedTrollTarget, 10f);
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // ==========================================
            // ===== РАЗДЕЛ 3: ЗДОРОВЬЕ =====
            // ==========================================
            GUILayout.Label("=== Health ===", UITheme.Header);
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("💉 Damage 10", GUILayout.Height(28)))
            {
                TrollFunctions.DamagePlayer(selectedTrollTarget, 10f);
            }

            if (GUILayout.Button("💉 Damage 50", GUILayout.Height(28)))
            {
                TrollFunctions.DamagePlayer(selectedTrollTarget, 50f);
            }

            if (GUILayout.Button("💀 Kill", GUILayout.Height(28)))
            {
                TrollFunctions.KillPlayer(selectedTrollTarget);
            }

            if (GUILayout.Button("💚 Heal", GUILayout.Height(28)))
            {
                TrollFunctions.HealPlayer(selectedTrollTarget, 100f);
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // ==========================================
            // ===== РАЗДЕЛ 4: ВИЗУАЛ =====
            // ==========================================
            GUILayout.Label("=== Visual ===", UITheme.Header);
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("👻 Invisible", GUILayout.Height(28)))
            {
                TrollFunctions.SetInvisible(selectedTrollTarget, true);
            }

            if (GUILayout.Button("👻 Visible", GUILayout.Height(28)))
            {
                TrollFunctions.SetInvisible(selectedTrollTarget, false);
            }

            if (GUILayout.Button("📏 Scale 2x", GUILayout.Height(28)))
            {
                TrollFunctions.SetScale(selectedTrollTarget, 2f);
            }

            if (GUILayout.Button("📏 Scale 0.5x", GUILayout.Height(28)))
            {
                TrollFunctions.SetScale(selectedTrollTarget, 0.5f);
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            if (GUILayout.Button("🔄 Flip", GUILayout.Height(28)))
            {
                TrollFunctions.FlipPlayer(selectedTrollTarget);
            }

            if (GUILayout.Button("📏 Reset Scale", GUILayout.Height(28)))
            {
                TrollFunctions.SetScale(selectedTrollTarget, 1f);
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // ==========================================
            // ===== РАЗДЕЛ 5: ЭМОЦИИ =====
            // ==========================================
            GUILayout.Label("=== Emotes ===", UITheme.Header);
            GUILayout.BeginHorizontal();

            // Кнопки с эмоциями
            for (int i = 0; i < Mathf.Min(trollEmoteNames.Length, 4); i++)
            {
                string emote = trollEmoteNames[i];
                if (GUILayout.Button(emote, GUILayout.Height(25)))
                {
                    TrollFunctions.ForceEmoteByName(selectedTrollTarget, emote, 2f);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            for (int i = 4; i < trollEmoteNames.Length; i++)
            {
                string emote = trollEmoteNames[i];
                if (GUILayout.Button(emote, GUILayout.Height(25)))
                {
                    TrollFunctions.ForceEmoteByName(selectedTrollTarget, emote, 2f);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // ==========================================
            // ===== РАЗДЕЛ 6: НИКНЕЙМ =====
            // ==========================================
            GUILayout.Label("=== Nickname ===", UITheme.Header);
            GUILayout.BeginHorizontal();

            // Быстрые ники
            for (int i = 0; i < Mathf.Min(trollNameSpam.Length, 4); i++)
            {
                string name = trollNameSpam[i];
                if (GUILayout.Button(name, GUILayout.Height(25)))
                {
                    TrollFunctions.ChangeName(selectedTrollTarget, name);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            for (int i = 4; i < trollNameSpam.Length; i++)
            {
                string name = trollNameSpam[i];
                if (GUILayout.Button(name, GUILayout.Height(25)))
                {
                    TrollFunctions.ChangeName(selectedTrollTarget, name);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("🔄 Reset Name", GUILayout.Height(25)))
            {
                TrollFunctions.ResetName(selectedTrollTarget);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // ==========================================
            // ===== РАЗДЕЛ 7: ИНВЕНТАРЬ =====
            // ==========================================
            // ==========================================
            // ===== РАЗДЕЛ 8: КОМБО =====
            // ==========================================
            GUILayout.Label("=== Combos ===", UITheme.Header);
            GUILayout.BeginHorizontal();

            GUI.color = new Color(1f, 0.3f, 0.3f);
            if (GUILayout.Button("💥 CHAOS", GUILayout.Height(35)))
            {
                TrollFunctions.ChaosMode(selectedTrollTarget);
            }
            GUI.color = Color.white;

            GUI.color = new Color(0.3f, 0.7f, 1f);
            if (GUILayout.Button("🚀 SPACE", GUILayout.Height(35)))
            {
                TrollFunctions.SpaceMode(selectedTrollTarget);
            }
            GUI.color = Color.white;

            GUI.color = new Color(1f, 0.8f, 0f);
            if (GUILayout.Button("🦘 Super Jump", GUILayout.Height(35)))
            {
                TrollFunctions.SuperJump(selectedTrollTarget, 100f);
            }
            GUI.color = Color.white;

            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // ==========================================
            // ===== РАЗДЕЛ 9: ДЛЯ ВСЕХ =====
            // ==========================================
            GUILayout.Label("=== Apply to ALL ===", UITheme.Header);
            GUILayout.BeginHorizontal();

            GUI.color = new Color(0.3f, 0.8f, 1f);
            if (GUILayout.Button("🚀 All Launch", GUILayout.Height(28)))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.LaunchPlayer(p, 500f));
            }
            GUI.color = Color.white;

            GUI.color = new Color(1f, 0.3f, 0.3f);
            if (GUILayout.Button("💀 All Kill", GUILayout.Height(28)))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.KillPlayer(p));
            }
            GUI.color = Color.white;

            GUI.color = new Color(0.8f, 0.8f, 0f);
            if (GUILayout.Button("🎲 All Random", GUILayout.Height(28)))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.TeleportRandom(p));
            }
            GUI.color = Color.white;

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            if (GUILayout.Button("🧊 All Freeze", GUILayout.Height(28)))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.FreezePlayer(p, true));
            }

            if (GUILayout.Button("🧊 All Unfreeze", GUILayout.Height(28)))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.FreezePlayer(p, false));
            }

            if (GUILayout.Button("💚 All Heal", GUILayout.Height(28)))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.HealPlayer(p, 100f));
            }

            GUILayout.EndHorizontal();

            GUI.DragWindow();
        }







        /// <summary>
        /// Синхронизировать настройки ESP с ESPRenderer
        /// </summary>
        private void SyncESPSettings()
        {
            ESPRenderer.ShowPlayerNames = espPlayerNames;
            ESPRenderer.ShowPlayerDistance = espPlayerDistance;

            // Monster settings
            ESPRenderer.ShowMonsterBox = espMonsterBox;
            ESPRenderer.ShowMonsterCornerBox = espMonsterCornerBox;
            ESPRenderer.ShowMonsterNames = espMonsterNames;
            ESPRenderer.ShowMonsterDistance = espMonsterDistance;
            ESPRenderer.ShowMonsterTracers = espMonsterTracers;

            // Common settings
            ESPRenderer.ShowAggro = espAggro;
        }
        // ===== ВСЕ ПЕРЕМЕННЫЕ ESP =====

        // ==========================================
        // ===== PLAYER ESP SETTINGS =====
        // ==========================================
        public bool espPlayerNames = true;
        public bool espPlayerDistance = true;

        // ==========================================
        // ===== MONSTER ESP SETTINGS =====
        // ==========================================
        public bool espMonsterBox = false;
        public bool espMonsterCornerBox = false;
        public bool espMonsterNames = true;
        public bool espMonsterDistance = true;
        public bool espMonsterTracers = false;

        // ==========================================
        // ===== OLD SETTINGS (УДАЛИТЬ) =====
        // ==========================================
        // public bool espShowBox = false;        // ← УДАЛИТЬ
        // public bool espShowCornerBox = false;  // ← УДАЛИТЬ
        // public bool espShowNames = true;       // ← УДАЛИТЬ
        // public bool espShowDistance = true;    // ← УДАЛИТЬ
        // public bool espShowTracers = false;    // ← УДАЛИТЬ
        // public bool espShowSkeleton = false;   // ← УДАЛИТЬ
        public float espMaxDistance = 999f;      // Максимальная дистанция
        public int espTextSize = 12;             // Размер текста

        private void EspWindow(int windowID)
        {
            // ==========================================
            // ===== MAIN TOGGLES =====
            // ==========================================
            GUILayout.Label("=== Main Toggles ===", UITheme.Header);

            GUILayout.BeginHorizontal();
            bool newPlayers = UITheme.DrawToggleButton("Players", espPlayers, 28f);
            if (newPlayers != espPlayers) { espPlayers = newPlayers; SyncESPSettings(); }

            bool newMonsters = UITheme.DrawToggleButton("Monsters", espMonsters, 28f);
            if (newMonsters != espMonsters) { espMonsters = newMonsters; SyncESPSettings(); }

            bool newItems = UITheme.DrawToggleButton("Items", espItems, 28f);
            if (newItems != espItems) { espItems = newItems; SyncESPSettings(); }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // ==========================================
            // ===== PLAYER ESP SETTINGS =====
            // ==========================================
            GUILayout.Label("=== Player ESP Settings ===", UITheme.Header);
            GUILayout.Space(3);

            GUILayout.BeginHorizontal();
            bool newPlayerNames = UITheme.DrawToggleButton("Names", espPlayerNames, 25f);
            if (newPlayerNames != espPlayerNames) { espPlayerNames = newPlayerNames; SyncESPSettings(); }

            bool newPlayerDistance = UITheme.DrawToggleButton("Distance", espPlayerDistance, 25f);
            if (newPlayerDistance != espPlayerDistance) { espPlayerDistance = newPlayerDistance; SyncESPSettings(); }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // ==========================================
            // ===== MONSTER ESP SETTINGS =====
            // ==========================================
            GUILayout.Label("=== Monster ESP Settings ===", UITheme.Header);
            GUILayout.Space(3);

            GUILayout.BeginHorizontal();
            bool newMonsterBox = UITheme.DrawToggleButton("Box", espMonsterBox, 25f);
            if (newMonsterBox != espMonsterBox) { espMonsterBox = newMonsterBox; SyncESPSettings(); }

            bool newMonsterCorner = UITheme.DrawToggleButton("Corner", espMonsterCornerBox, 25f);
            if (newMonsterCorner != espMonsterCornerBox) { espMonsterCornerBox = newMonsterCorner; SyncESPSettings(); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            bool newMonsterNames = UITheme.DrawToggleButton("Names", espMonsterNames, 25f);
            if (newMonsterNames != espMonsterNames) { espMonsterNames = newMonsterNames; SyncESPSettings(); }

            bool newMonsterDistance = UITheme.DrawToggleButton("Distance", espMonsterDistance, 25f);
            if (newMonsterDistance != espMonsterDistance) { espMonsterDistance = newMonsterDistance; SyncESPSettings(); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            bool newMonsterTracers = UITheme.DrawToggleButton("Tracers", espMonsterTracers, 25f);
            if (newMonsterTracers != espMonsterTracers) { espMonsterTracers = newMonsterTracers; SyncESPSettings(); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            bool newAggro = UITheme.DrawToggleButton("Aggro Info", espAggro, 25f);
            if (newAggro != espAggro) { espAggro = newAggro; SyncESPSettings(); }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // ==========================================
            // ===== DISPLAY SETTINGS (ОБЩИЕ) =====
            // ==========================================
            GUILayout.Label("=== Display Settings ===", UITheme.Header);
            GUILayout.Space(3);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Distance: {espMaxDistance:F0}m", UITheme.Label, GUILayout.Width(100));
            float newDist = GUILayout.HorizontalSlider(espMaxDistance, 150f, 999f, GUILayout.Width(120));
            if (Mathf.Abs(newDist - espMaxDistance) > 0.1f)
            {
                espMaxDistance = newDist;
                UpdateESPDistance(espMaxDistance);
                SyncESPSettings();
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Text Size: {espTextSize}", UITheme.Label, GUILayout.Width(100));
            int newSize = (int)GUILayout.HorizontalSlider(espTextSize, 8, 20, GUILayout.Width(120));
            if (newSize != espTextSize)
            {
                espTextSize = newSize;
                UpdateESPTextSize(espTextSize);
                SyncESPSettings();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // ==========================================
            // ===== QUICK PRESETS =====
            // ==========================================
            GUILayout.Label("=== Quick Presets ===", UITheme.Header);
            GUILayout.Space(3);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("All ON", GUILayout.Height(28)))
            {
                espPlayers = true;
                espMonsters = true;
                espItems = true;

                espPlayerNames = true;
                espPlayerDistance = true;


                // Monster settings
                espMonsterBox = true;
                espMonsterCornerBox = false;
                espMonsterNames = true;
                espMonsterDistance = true;
                espMonsterTracers = false;

                espAggro = true;
                SyncESPSettings();
            }
            if (GUILayout.Button("All OFF", GUILayout.Height(28)))
            {
                espPlayers = false;
                espMonsters = false;
                espItems = false;

                espPlayerNames = false;
                espPlayerDistance = false;

                espMonsterBox = false;
                espMonsterCornerBox = false;
                espMonsterNames = false;
                espMonsterDistance = false;
                espMonsterTracers = false;

                espAggro = false;
                SyncESPSettings();
            }
            if (GUILayout.Button("Loot", GUILayout.Height(28)))
            {
                espPlayers = false;
                espMonsters = false;
                espItems = true;

                espPlayerNames = false;
                espPlayerDistance = false;

                espMonsterBox = false;
                espMonsterCornerBox = false;
                espMonsterNames = false;
                espMonsterDistance = false;
                espMonsterTracers = false;

                espAggro = false;
                SyncESPSettings();
            }
            GUILayout.EndHorizontal();

            GUI.DragWindow();
        }

        private void SelfWindow(int windowID)
        {
            UITheme.SectionLabel("Perks");
            infHealth = UITheme.DrawToggleButton("Infinite Health", infHealth);
            infStamina = UITheme.DrawToggleButton("Infinite Stamina", infStamina);
            infOxy = UITheme.DrawToggleButton("Infinite Oxygen", infOxy);
            infJump = UITheme.DrawToggleButton("Infinite Jump", infJump);
            infBattery = UITheme.DrawToggleButton("Infinite Battery", infBattery);

            GUILayout.Space(10);
            UITheme.SectionLabel("NoClip");

            if (UITheme.DrawToggleButton("NoClip", noClipEnabled, 35f) != noClipEnabled)
            {
                ToggleNoClip();
            }

            GUILayout.Space(8);
            GUILayout.Label("WASD — move, Space — up, Shift — down", UITheme.Label);
            GUILayout.Label("Bind: F2", UITheme.Label);

            GUI.DragWindow();
        }



        public static string GetPlayerName(Player player)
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

            if (name == "Player" || string.IsNullOrEmpty(name))
            {
                return $"Player_{player.GetHashCode()}";
            }

            return name;
        }


        /// <summary>
        /// Получить имя хоста лобби
        /// </summary>
        private string GetHostName()
        {
            try
            {
                if (PhotonNetwork.CurrentRoom == null)
                    return "Не в лобби";

                // Получаем мастер-клиента
                Photon.Realtime.Player masterClient = PhotonNetwork.CurrentRoom.GetPlayer(PhotonNetwork.CurrentRoom.MasterClientId);

                if (masterClient == null)
                    return "Не найден";

                // Ищем игрока с таким же ActorNumber в нашей сцене
                Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
                foreach (Player player in players)
                {
                    if (player == null || player.ai) continue;

                    try
                    {
                        if (player.refs != null && player.refs.view != null)
                        {
                            int actorNumber = player.refs.view.ControllerActorNr;
                            if (actorNumber == masterClient.ActorNumber)
                            {
                                return GetPlayerName(player);
                            }
                        }
                    }
                    catch { }
                }

                // Если не нашли в сцене - используем ник из Photon
                if (!string.IsNullOrEmpty(masterClient.NickName))
                    return masterClient.NickName;

                return "Хост";
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка получения хоста: {ex.Message}");
                return "Ошибка";
            }
        }


        /// <summary>
        /// Установить сложность
        /// </summary>
        public void SetDifficulty(DIFFICULTY difficulty)
        {
            if (SurfaceNetworkHandler.RoomStats != null)
            {
                // Пробуем установить через свойство Difficulty
                PropertyInfo diffProp = typeof(RoomStatsHolder).GetProperty("Difficulty",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (diffProp != null && diffProp.PropertyType == typeof(int))
                {
                    diffProp.SetValue(SurfaceNetworkHandler.RoomStats, (int)difficulty);
                    logger.LogInfo($"✅ Сложность установлена на: {difficulty}");
                    return;
                }

                // Если свойства нет - ищем поле
                FieldInfo diffField = typeof(RoomStatsHolder).GetField("_difficulty",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (diffField != null && diffField.FieldType == typeof(int))
                {
                    diffField.SetValue(SurfaceNetworkHandler.RoomStats, (int)difficulty);
                    logger.LogInfo($"✅ Сложность установлена на: {difficulty}");
                    return;
                }

                logger.LogError("❌ Не удалось найти Difficulty в RoomStats!");
            }
            else
            {
                logger.LogError("❌ RoomStats не инициализирован!");
            }
        }

        /// <summary>
        /// Получить текущую сложность
        /// </summary>
        public int GetCurrentDifficultyValue()
        {
            if (SurfaceNetworkHandler.RoomStats != null)
            {
                PropertyInfo diffProp = typeof(RoomStatsHolder).GetProperty("Difficulty",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (diffProp != null)
                {
                    return (int)diffProp.GetValue(SurfaceNetworkHandler.RoomStats);
                }

                FieldInfo diffField = typeof(RoomStatsHolder).GetField("_difficulty",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (diffField != null)
                {
                    return (int)diffField.GetValue(SurfaceNetworkHandler.RoomStats);
                }
            }
            return (int)DIFFICULTY.medium;
        }

        /// <summary>
        /// Получить название сложности по значению
        /// </summary>
        private string GetDifficultyNameByValue(int value)
        {
            for (int i = 0; i < difficultyValues.Length; i++)
            {
                if (difficultyValues[i] == value)
                {
                    return difficultyNames[i];
                }
            }
            return $"Unknown ({value})";
        }


        // Добавить к существующим полям
        private string selectedPlayerName = ""; // Имя выбранного игрока
        private string nameInputText = ""; // Поле для ввода ника для одного игрока
        private string nameInputAllText = ""; // Поле для ввода ника для всех
        private bool showNameInput = false; // Показывать ли окно ввода ника для одного игрока
        private bool showNameInputAll = false; // Показывать ли окно ввода ника для всех



        // ==========================================
        // ===== ФУНКЦИИ ДЛЯ GAME MENU =====
        // ==========================================

        /// <summary>
        /// Замедлить всех монстров (Функция #2)
        /// </summary>
        /// <summary>
        /// Замедлить всех монстров
        /// </summary>
        private void SlowAllMonsters(bool slow)
        {
            try
            {
                Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
                int count = 0;

                foreach (Player player in players)
                {
                    if (player != null && player.ai) // Только монстры (AI)
                    {
                        try
                        {
                            if (slow)
                            {
                                // speedFactor = 0.3f (30% скорости), time = 999f (почти бесконечно)
                                player.refs.view.RPC("RPCA_SlowFor", RpcTarget.All, new object[] { 0.3f, 999f });
                            }
                            else
                            {
                                // speedFactor = 1f (нормальная скорость), time = 0f (сразу снять)
                                player.refs.view.RPC("RPCA_SlowFor", RpcTarget.All, new object[] { 1f, 0f });
                            }
                            count++;
                        }
                        catch (Exception ex)
                        {
                            logger.LogError($"Ошибка замедления монстра {player.name}: {ex.Message}");
                        }
                    }
                }

                if (slow)
                    logger.LogInfo($"🐌 Замедлено {count} монстров (30% скорости)");
                else
                    logger.LogInfo($"🐌 {count} монстров восстановлены");
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to slow monsters: {ex.Message}");
            }
        }

        /// <summary>
        /// Заморозить всех монстров (полная остановка)
        /// </summary>
        /// <summary>
        /// Заморозить всех монстров
        /// </summary>
        private void FreezeAllMonsters(bool freeze)
        {
            try
            {
                Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
                int count = 0;

                foreach (Player player in players)
                {
                    if (player != null && player.ai) // Только монстры (AI)
                    {
                        try
                        {
                            if (freeze)
                            {
                                // === СПОСОБ 1: Через RPCA_SlowFor с очень маленькой скоростью ===
                                player.refs.view.RPC("RPCA_SlowFor", RpcTarget.All, new object[] { 0.001f, 999f });

                                // === СПОСОБ 2: Через телепорт/фиксацию позиции ===
                                // Сохраняем позицию и замораживаем rigidbody
                                Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();
                                foreach (Rigidbody rb in rigidbodies)
                                {
                                    if (rb != null)
                                    {
                                        rb.constraints = RigidbodyConstraints.FreezeAll;
                                    }
                                }
                            }
                            else
                            {
                                // Восстанавливаем скорость
                                player.refs.view.RPC("RPCA_SlowFor", RpcTarget.All, new object[] { 1f, 0f });

                                // Размораживаем rigidbody
                                Rigidbody[] rigidbodies = player.GetComponentsInChildren<Rigidbody>();
                                foreach (Rigidbody rb in rigidbodies)
                                {
                                    if (rb != null)
                                    {
                                        rb.constraints = RigidbodyConstraints.None;
                                    }
                                }
                            }
                            count++;
                        }
                        catch (Exception ex)
                        {
                            logger.LogError($"Ошибка заморозки монстра {player.name}: {ex.Message}");
                        }
                    }
                }

                if (freeze)
                    logger.LogInfo($"Заморожено {count} монстров");
                else
                    logger.LogInfo($"{count} монстров разморожены");
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to freeze monsters: {ex.Message}");
            }
        }



        private void SetAllMonstersAggro(Player targetPlayer)
        {
            try
            {
                if (targetPlayer == null)
                {
                    logger.LogError("Target player is null!");
                    return;
                }

                string targetName = GetPlayerName(targetPlayer);
                logger.LogInfo($"Установка агрессии всех монстров на {targetName}...");

                Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
                int count = 0;

                foreach (Player monster in players)
                {
                    if (monster != null && monster.ai)
                    {
                        try
                        {
                            // Получаем MonsterSyncer
                            MonsterSyncer syncer = monster.GetComponent<MonsterSyncer>();
                            if (syncer != null)
                            {
                                // Получаем Bot через поле syncer.bot
                                FieldInfo botField = typeof(MonsterSyncer).GetField("bot",
                                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                if (botField != null)
                                {
                                    Bot bot = botField.GetValue(syncer) as Bot;
                                    if (bot != null)
                                    {
                                        // === 1. Устанавливаем цель через SetTargetPlayer ===
                                        bot.SetTargetPlayer(targetPlayer);
                                        logger.LogInfo($"SetTargetPlayer вызван для {monster.name}");

                                        // === 2. Включаем агрессию ===
                                        FieldInfo aggroField = typeof(Bot).GetField("aggro",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                                        if (aggroField != null)
                                        {
                                            aggroField.SetValue(bot, true);
                                            logger.LogInfo($"aggro = true для {monster.name}");
                                        }

                                        // === 3. Обновляем syncData.targetPlayerId ===
                                        FieldInfo syncDataField = typeof(Bot).GetField("syncData",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                        if (syncDataField != null)
                                        {
                                            object syncData = syncDataField.GetValue(bot);
                                            if (syncData != null)
                                            {
                                                FieldInfo targetPlayerIdField = syncData.GetType().GetField("targetPlayerId",
                                                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                                if (targetPlayerIdField != null)
                                                {
                                                    targetPlayerIdField.SetValue(syncData, targetPlayer.refs.view.ViewID);
                                                    logger.LogInfo($"syncData.targetPlayerId = {targetPlayer.refs.view.ViewID} для {monster.name}");
                                                }
                                            }
                                        }

                                        // === 4. Обновляем targetPos в MonsterSyncer ===
                                        FieldInfo targetPosField = typeof(MonsterSyncer).GetField("targetPos",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                        if (targetPosField != null)
                                        {
                                            targetPosField.SetValue(syncer, targetPlayer.transform.position);
                                        }

                                        // === 5. Принудительно запускаем поиск цели ===
                                        MethodInfo lookForTarget = typeof(Bot).GetMethod("LookForTarget",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                                            null, new Type[] { typeof(Vector3), typeof(float), typeof(float), typeof(float) }, null);

                                        if (lookForTarget != null)
                                        {
                                            Vector3 headPos = monster.HeadPosition();
                                            lookForTarget.Invoke(bot, new object[] { headPos, 999f, 360f, 0f });
                                            logger.LogInfo($"LookForTarget вызван для {monster.name}");
                                        }

                                        count++;
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            logger.LogError($"Ошибка для {monster.name}: {ex.Message}");
                        }
                    }
                }

                logger.LogInfo($"Агрессия установлена на {targetName} для {count} монстров!");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка: {ex.Message}");
            }
        }

        private void DebugMonsterSyncer()
        {
            logger.LogInfo("=== ОТЛАДКА MONSTERSYNCER ===");

            Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();

            foreach (Player monster in players)
            {
                if (monster != null && monster.ai)
                {
                    logger.LogInfo($"--- {monster.name} ---");

                    // Находим MonsterSyncer
                    Component syncer = monster.GetComponent("MonsterSyncer");
                    if (syncer != null)
                    {
                        logger.LogInfo($"  MonsterSyncer найден!");

                        // Все поля MonsterSyncer
                        FieldInfo[] fields = syncer.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        foreach (FieldInfo field in fields)
                        {
                            try
                            {
                                object value = field.GetValue(syncer);
                                string valueStr = value?.ToString() ?? "null";
                                if (valueStr.Length > 30) valueStr = valueStr.Substring(0, 30) + "...";
                                logger.LogInfo($"    {field.Name} ({field.FieldType.Name}) = {valueStr}");
                            }
                            catch { }
                        }

                        // Все методы MonsterSyncer
                        MethodInfo[] methods = syncer.GetType().GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        foreach (MethodInfo method in methods)
                        {
                            if (method.Name.Contains("Target") || method.Name.Contains("Aggro") ||
                                method.Name.Contains("Chase") || method.Name.Contains("Set") ||
                                method.Name.Contains("Find") || method.Name.Contains("Attack"))
                            {
                                string paramsStr = string.Join(", ", method.GetParameters().Select(p => p.ParameterType.Name));
                                logger.LogInfo($"    {method.Name}({paramsStr})");
                            }
                        }
                    }
                    else
                    {
                        logger.LogInfo("  MonsterSyncer НЕ НАЙДЕН!");
                    }
                }
            }
        }


        /// <summary>
        /// Убить всех монстров
        /// </summary>
        private void KillAllMonsters()
        {
            try
            {
                Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
                int killed = 0;

                foreach (Player player in players)
                {
                    if (player != null && player.ai && !player.data.dead)
                    {
                        try
                        {
                            // Используем RPC для убийства
                            player.refs.view.RPC("RPCA_PlayerDie", RpcTarget.All, new object[0]);
                            killed++;
                            logger.LogInfo($"💀 Монстр {player.name} убит");
                        }
                        catch (Exception ex)
                        {
                            logger.LogError($"Ошибка убийства монстра {player.name}: {ex.Message}");
                        }
                    }
                }

                // Уничтожаем ботов
                try
                {
                    BotHandler botHandler = BotHandler.instance;
                    if (botHandler != null)
                    {
                        botHandler.DestroyAll();
                        logger.LogInfo("Боты уничтожены");
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError($"Ошибка уничтожения ботов: {ex.Message}");
                }

                logger.LogInfo($"Убито {killed} монстров");
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to kill monsters: {ex.Message}");
            }
        }
        /// <summary>
        /// Запустить игру (Функция #10)
        /// </summary>
        private void StartGame()
        {
            try
            {
                logger.LogInfo("▶️ Попытка принудительного старта игры...");

                SurfaceNetworkHandler handler = SurfaceNetworkHandler.Instance;

                if (handler == null)
                {
                    logger.LogError("❌ SurfaceNetworkHandler не найден");
                    return;
                }

                if (SurfaceNetworkHandler.HasStarted)
                {
                    logger.LogInfo("ℹ️ Игра уже запущена");
                    return;
                }

                // Пробуем запустить через RequestStartGame
                try
                {
                    handler.RequestStartGame();
                    logger.LogInfo("✅ Игра запущена через RequestStartGame");
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogWarning($"⚠️ RequestStartGame не сработал: {ex.Message}");
                }

                // Если не сработало - принудительный старт
                try
                {
                    FieldInfo startedField = typeof(SurfaceNetworkHandler).GetField("m_Started",
                        BindingFlags.NonPublic | BindingFlags.Static);

                    if (startedField != null)
                    {
                        startedField.SetValue(null, true);
                        logger.LogInfo("✅ m_Started установлен в true");
                    }

                    // Открываем дверь
                    StartGameDoorInteractable door = FindObjectOfType<StartGameDoorInteractable>();
                    if (door != null)
                    {
                        door.gameObject.SetActive(false);
                        logger.LogInfo("✅ Дверь открыта");
                    }
                    else
                    {
                        GameObject doorObj = GameObject.Find("StartDoor");
                        if (doorObj != null) doorObj.SetActive(false);
                    }

                    if (PhotonNetwork.IsMasterClient)
                    {
                        PhotonView view = handler.GetComponent<PhotonView>();
                        if (view != null)
                        {
                            view.RPC("RPCA_OpenDoor", RpcTarget.All);
                            logger.LogInfo("✅ RPC на открытие двери отправлен");
                        }
                    }

                    logger.LogInfo("✅ Игра принудительно запущена");
                }
                catch (Exception ex2)
                {
                    logger.LogError($"❌ Ошибка принудительного старта: {ex2.Message}");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка старта игры: {ex.Message}");
                logger.LogError(ex.StackTrace);
            }
        }


        private void StopGame()
        {
            try
            {
                logger.LogInfo("⏹️ Попытка принудительной остановки игры...");

                SurfaceNetworkHandler handler = SurfaceNetworkHandler.Instance;

                // Сбрасываем флаг m_Started
                FieldInfo startedField = typeof(SurfaceNetworkHandler).GetField("m_Started",
                    BindingFlags.NonPublic | BindingFlags.Static);

                if (startedField != null)
                {
                    startedField.SetValue(null, false);
                    logger.LogInfo("✅ m_Started установлен в false");
                }

                // Закрываем дверь (пробуем разными способами)
                bool doorClosed = false;

                StartGameDoorInteractable door = FindObjectOfType<StartGameDoorInteractable>();
                if (door != null)
                {
                    door.gameObject.SetActive(true);
                    doorClosed = true;
                    logger.LogInfo("✅ Дверь закрыта (через компонент)");
                }
                else
                {
                    GameObject doorObj = GameObject.Find("StartDoor");
                    if (doorObj == null) doorObj = GameObject.Find("Door");
                    if (doorObj != null)
                    {
                        doorObj.SetActive(true);
                        doorClosed = true;
                        logger.LogInfo("✅ Дверь закрыта (по имени)");
                    }
                }

                if (!doorClosed)
                {
                    // Ищем все объекты с Door в имени
                    GameObject[] allObjects = FindObjectsOfType<GameObject>();
                    foreach (GameObject obj in allObjects)
                    {
                        if (obj.name.ToLower().Contains("door") && !obj.activeSelf)
                        {
                            obj.SetActive(true);
                            doorClosed = true;
                            logger.LogInfo($"✅ Дверь закрыта (найдена: {obj.name})");
                            break;
                        }
                    }
                }

                if (!doorClosed)
                {
                    logger.LogWarning("⚠️ Дверь не найдена");
                }

                // Сбрасываем игроков на спавн
                try
                {
                    global::Player[] players = FindObjectsOfType<global::Player>();
                    Transform spawnPoint = GameObject.Find("SpawnPoint")?.transform;

                    if (spawnPoint != null)
                    {
                        foreach (global::Player player in players)
                        {
                            if (player != null)
                            {
                                player.transform.position = spawnPoint.position;
                                player.transform.rotation = spawnPoint.rotation;
                            }
                        }
                        logger.LogInfo($"✅ {players.Length} игроков возвращены на спавн");
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning($"⚠️ Не удалось сбросить игроков: {ex.Message}");
                }

                logger.LogInfo("✅ Игра остановлена");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка остановки игры: {ex.Message}");
                logger.LogError(ex.StackTrace);
            }
        }

        // ============================================================
        // 🆕 НОВЫЕ ПЕРЕМЕННЫЕ (добавить в #region Настройки игры)
        // ============================================================
        public bool noAggroSelf = false;  // Монстры не агрятся на меня
        public bool noAggroAll = false;   // Монстры вообще не агрятся

        // ============================================================
        // 🆕 НОВЫЕ МЕТОДЫ (добавить в конец класса, перед последней }
        // ============================================================

        /// <summary>
        /// Отключить агрессию на локального игрока
        /// </summary>
        private void SetNoAggroSelf(bool enabled)
        {
            try
            {
                Player[] monsters = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && p.ai)
                    .ToArray();

                int count = 0;

                foreach (Player monster in monsters)
                {
                    try
                    {
                        MonsterSyncer syncer = monster.GetComponent<MonsterSyncer>();
                        if (syncer != null)
                        {
                            FieldInfo botField = typeof(MonsterSyncer).GetField("bot",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                            if (botField != null)
                            {
                                Bot bot = botField.GetValue(syncer) as Bot;
                                if (bot != null)
                                {
                                    // === СПОСОБ 1: Отключаем агрессию через поле aggro ===
                                    FieldInfo aggroField = typeof(Bot).GetField("aggro",
                                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                    if (aggroField != null)
                                    {
                                        aggroField.SetValue(bot, !enabled);
                                    }

                                    // === СПОСОБ 2: Убираем цель ===
                                    if (enabled)
                                    {
                                        // Если включен "No Aggro Self" — убираем цель, если это локальный игрок
                                        FieldInfo syncDataField = typeof(Bot).GetField("syncData",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                        if (syncDataField != null)
                                        {
                                            object syncData = syncDataField.GetValue(bot);
                                            if (syncData != null)
                                            {
                                                FieldInfo targetPlayerIdField = syncData.GetType().GetField("targetPlayerId",
                                                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                                if (targetPlayerIdField != null)
                                                {
                                                    int currentTargetId = (int)targetPlayerIdField.GetValue(syncData);
                                                    int localPlayerId = Player.localPlayer?.refs?.view?.ViewID ?? -1;

                                                    // Если цель — локальный игрок, убираем её
                                                    if (currentTargetId == localPlayerId)
                                                    {
                                                        targetPlayerIdField.SetValue(syncData, -1);
                                                    }
                                                }
                                            }
                                        }

                                        // === СПОСОБ 3: Сбрасываем цель в MonsterSyncer ===
                                        FieldInfo targetPosField = typeof(MonsterSyncer).GetField("targetPos",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                        if (targetPosField != null)
                                        {
                                            targetPosField.SetValue(syncer, Vector3.zero);
                                        }
                                    }

                                    count++;
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // Логируем только ошибки, не спамим
                        if (!ex.Message.Contains("null"))
                            logger.LogWarning($"Ошибка для {monster.name}: {ex.Message}");
                    }
                }

                if (enabled)
                    logger.LogInfo($"🛡️ Агрессия на себя ОТКЛЮЧЕНА для {count} монстров");
                else
                    logger.LogInfo($"🛡️ Агрессия на себя ВКЛЮЧЕНА для {count} монстров");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка NoAggroSelf: {ex.Message}");
            }
        }

        /// <summary>
        /// Полностью отключить агрессию у всех монстров
        /// </summary>
        private void SetNoAggroAll(bool enabled)
        {
            try
            {
                Player[] monsters = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && p.ai)
                    .ToArray();

                int count = 0;

                foreach (Player monster in monsters)
                {
                    try
                    {
                        MonsterSyncer syncer = monster.GetComponent<MonsterSyncer>();
                        if (syncer != null)
                        {
                            FieldInfo botField = typeof(MonsterSyncer).GetField("bot",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                            if (botField != null)
                            {
                                Bot bot = botField.GetValue(syncer) as Bot;
                                if (bot != null)
                                {
                                    // === ОТКЛЮЧАЕМ АГРЕССИЮ ПОЛНОСТЬЮ ===
                                    FieldInfo aggroField = typeof(Bot).GetField("aggro",
                                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                    if (aggroField != null)
                                    {
                                        aggroField.SetValue(bot, !enabled);
                                    }

                                    // === УБИРАЕМ ЦЕЛЬ ===
                                    FieldInfo syncDataField = typeof(Bot).GetField("syncData",
                                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                    if (syncDataField != null)
                                    {
                                        object syncData = syncDataField.GetValue(bot);
                                        if (syncData != null)
                                        {
                                            FieldInfo targetPlayerIdField = syncData.GetType().GetField("targetPlayerId",
                                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                            if (targetPlayerIdField != null)
                                            {
                                                targetPlayerIdField.SetValue(syncData, -1);
                                            }

                                            // Также убираем targetPos в syncData, если есть
                                            FieldInfo targetPosFieldSync = syncData.GetType().GetField("targetPos",
                                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                            if (targetPosFieldSync != null && targetPosFieldSync.FieldType == typeof(Vector3))
                                            {
                                                targetPosFieldSync.SetValue(syncData, Vector3.zero);
                                            }
                                        }
                                    }

                                    // === УБИРАЕМ ЦЕЛЬ В MONSTERSYNCER ===
                                    FieldInfo targetPosField = typeof(MonsterSyncer).GetField("targetPos",
                                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                    if (targetPosField != null)
                                    {
                                        targetPosField.SetValue(syncer, Vector3.zero);
                                    }

                                    // === ОТКЛЮЧАЕМ ПОИСК ЦЕЛЕЙ ===
                                    // (если есть поле searchForTarget — отключаем)
                                    FieldInfo searchField = typeof(Bot).GetField("searchForTarget",
                                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                    if (searchField != null && searchField.FieldType == typeof(bool))
                                    {
                                        searchField.SetValue(bot, false);
                                    }

                                    count++;
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        if (!ex.Message.Contains("null"))
                            logger.LogWarning($"Ошибка для {monster.name}: {ex.Message}");
                    }
                }

                if (enabled)
                    logger.LogInfo($"🚫 Агрессия ВСЕХ монстров ОТКЛЮЧЕНА ({count} монстров)");
                else
                    logger.LogInfo($"✅ Агрессия ВСЕХ монстров ВКЛЮЧЕНА ({count} монстров)");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка NoAggroAll: {ex.Message}");
            }
        }

        /// <summary>
        /// Отключить агрессию на всех игроков (быстрый вызов)
        /// </summary>
        private void DisableAllAggression()
        {
            noAggroAll = true;
            noAggroSelf = false; // Отключаем, чтобы не конфликтовало
            SetNoAggroAll(true);
        }

        /// <summary>
        /// Включить агрессию на всех игроков (быстрый вызов)
        /// </summary>
        private void EnableAllAggression()
        {
            noAggroAll = false;
            noAggroSelf = false;
            SetNoAggroAll(false);
        }
        private void GameWindow(int windowID)
        {
            // === УПРАВЛЕНИЕ ДНЯМИ ===
            GUILayout.Label("=== Day Manager ===", GUILayout.Height(25));

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Current Day: {SurfaceNetworkHandler.RoomStats?.CurrentDay ?? 0}", UITheme.Label);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-1", GUILayout.Height(28), GUILayout.Width(40)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newDay = Mathf.Max(1, SurfaceNetworkHandler.RoomStats.CurrentDay - 1);
                    SurfaceNetworkHandler.RoomStats.SetCurrentDay(newDay);
                    logger.LogInfo($"День уменьшен до: {newDay}");
                }
            }
            if (GUILayout.Button("+1", GUILayout.Height(28), GUILayout.Width(40)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newDay = SurfaceNetworkHandler.RoomStats.CurrentDay + 1;
                    SurfaceNetworkHandler.RoomStats.SetCurrentDay(newDay);
                    logger.LogInfo($"День увеличен до: {newDay}");
                }
            }
            if (GUILayout.Button("+5", GUILayout.Height(28), GUILayout.Width(40)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newDay = SurfaceNetworkHandler.RoomStats.CurrentDay + 5;
                    SurfaceNetworkHandler.RoomStats.SetCurrentDay(newDay);
                    logger.LogInfo($"День увеличен до: {newDay}");
                }
            }
            if (GUILayout.Button("Reset", GUILayout.Height(28), GUILayout.Width(60)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    SurfaceNetworkHandler.RoomStats.SetCurrentDay(1);
                    logger.LogInfo("День сброшен до 1");
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // === УПРАВЛЕНИЕ КВОТОЙ ===
            GUILayout.Label("=== Quota Manager ===", GUILayout.Height(25));

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Current Quota: {SurfaceNetworkHandler.RoomStats?.CurrentQuota ?? 0}", UITheme.Label);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"Target: {SurfaceNetworkHandler.RoomStats?.QuotaToReach ?? 0}", UITheme.Label);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-100", GUILayout.Height(28), GUILayout.Width(50)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newQuota = Mathf.Max(0, SurfaceNetworkHandler.RoomStats.CurrentQuota - 100);
                    SetQuotaValue(newQuota);
                    logger.LogInfo($"Квота уменьшена до: {newQuota}");
                }
            }
            if (GUILayout.Button("+100", GUILayout.Height(28), GUILayout.Width(50)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newQuota = SurfaceNetworkHandler.RoomStats.CurrentQuota + 100;
                    SetQuotaValue(newQuota);
                    logger.LogInfo($"Квота увеличена до: {newQuota}");
                }
            }
            if (GUILayout.Button("+500", GUILayout.Height(28), GUILayout.Width(50)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newQuota = SurfaceNetworkHandler.RoomStats.CurrentQuota + 500;
                    SetQuotaValue(newQuota);
                    logger.LogInfo($"Квота увеличена до: {newQuota}");
                }
            }
            if (GUILayout.Button("+1000", GUILayout.Height(28), GUILayout.Width(55)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newQuota = SurfaceNetworkHandler.RoomStats.CurrentQuota + 1000;
                    SetQuotaValue(newQuota);
                    logger.LogInfo($"Квота увеличена до: {newQuota}");
                }
            }
            if (GUILayout.Button("Reset", GUILayout.Height(28), GUILayout.Width(60)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    SetQuotaValue(0);
                    logger.LogInfo("Квота сброшена до 0");
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // === УПРАВЛЕНИЕ ЦЕЛЕВОЙ КВОТОЙ ===
            GUILayout.Label("=== Target Quota ===", GUILayout.Height(25));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-100", GUILayout.Height(28), GUILayout.Width(50)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newTarget = Mathf.Max(0, SurfaceNetworkHandler.RoomStats.QuotaToReach - 100);
                    SetTargetQuotaValue(newTarget);
                    logger.LogInfo($"Целевая квота уменьшена до: {newTarget}");
                }
            }
            if (GUILayout.Button("+100", GUILayout.Height(28), GUILayout.Width(50)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newTarget = SurfaceNetworkHandler.RoomStats.QuotaToReach + 100;
                    SetTargetQuotaValue(newTarget);
                    logger.LogInfo($"Целевая квота увеличена до: {newTarget}");
                }
            }
            if (GUILayout.Button("+500", GUILayout.Height(28), GUILayout.Width(50)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newTarget = SurfaceNetworkHandler.RoomStats.QuotaToReach + 500;
                    SetTargetQuotaValue(newTarget);
                    logger.LogInfo($"Целевая квота увеличена до: {newTarget}");
                }
            }
            if (GUILayout.Button("+1000", GUILayout.Height(28), GUILayout.Width(55)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newTarget = SurfaceNetworkHandler.RoomStats.QuotaToReach + 1000;
                    SetTargetQuotaValue(newTarget);
                    logger.LogInfo($"Целевая квота увеличена до: {newTarget}");
                }
            }
            if (GUILayout.Button("Reset", GUILayout.Height(28), GUILayout.Width(60)))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    SurfaceNetworkHandler.RoomStats.CalculateNewQuota(true);
                    ForceUpdateStats();
                    logger.LogInfo("Целевая квота сброшена");
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // === MONSTER CONTROL ===
            GUILayout.Label("=== Monster Control ===", GUILayout.Height(25));

            // === ЗАМЕДЛЕНИЕ МОНСТРОВ ===
            GUILayout.BeginHorizontal();
            if (slowMonsters)
            {
                GUI.color = Color.green;
                if (GUILayout.Button($"Slow: ON", GUILayout.Height(35)))
                {
                    slowMonsters = false;
                    SlowAllMonsters(false);
                    logger.LogInfo("Slow Monsters: OFF");
                }
            }
            else
            {
                GUI.color = Color.red;
                if (GUILayout.Button($"Slow: OFF", GUILayout.Height(35)))
                {
                    slowMonsters = true;
                    SlowAllMonsters(true);
                    logger.LogInfo("Slow Monsters: ON");
                }
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // === FREEZE MONSTERS ===
            GUILayout.BeginHorizontal();
            if (freezeMonsters)
            {
                GUI.color = Color.cyan;
                if (GUILayout.Button($"Freeze: ON", GUILayout.Height(35)))
                {
                    freezeMonsters = false;
                    FreezeAllMonsters(false);
                    logger.LogInfo("Freeze Monsters: OFF");
                }
            }
            else
            {
                GUI.color = Color.gray;
                if (GUILayout.Button($"Freeze: OFF", GUILayout.Height(35)))
                {
                    freezeMonsters = true;
                    FreezeAllMonsters(true);
                    logger.LogInfo("Freeze Monsters: ON");
                }
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // ============================================================
            // 🆕 НОВЫЙ БЛОК: АГРЕССИЯ МОНСТРОВ
            // ============================================================
            GUILayout.Label("=== Aggression Control ===", GUILayout.Height(25));

            // === NO AGGRO SELF ===
            GUILayout.BeginHorizontal();
            if (noAggroSelf)
            {
                GUI.color = new Color(0.2f, 0.8f, 0.2f);
                if (GUILayout.Button($"🛡️ No Aggro Self: ON", GUILayout.Height(35)))
                {
                    noAggroSelf = false;
                    // Если выключаем, но noAggroAll включен — оставляем noAggroAll
                    if (!noAggroAll)
                    {
                        SetNoAggroSelf(false);
                    }
                    else
                    {
                        // Если включен noAggroAll — ничего не меняем
                        logger.LogInfo("🛡️ No Aggro Self выключен (но No Aggro All активен)");
                    }
                }
            }
            else
            {
                GUI.color = Color.gray;
                if (GUILayout.Button($"🛡️ No Aggro Self: OFF", GUILayout.Height(35)))
                {
                    noAggroSelf = true;
                    // Если noAggroAll включен — выключаем его (несовместимо)
                    if (noAggroAll)
                    {
                        noAggroAll = false;
                        SetNoAggroAll(false);
                        logger.LogInfo("⚠️ No Aggro All выключен (несовместимо с No Aggro Self)");
                    }
                    SetNoAggroSelf(true);
                }
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // === NO AGGRO ALL ===
            GUILayout.BeginHorizontal();
            if (noAggroAll)
            {
                GUI.color = new Color(0.8f, 0.2f, 0.2f);
                if (GUILayout.Button($"🚫 No Aggro All: ON", GUILayout.Height(35)))
                {
                    noAggroAll = false;
                    // Если noAggroSelf включен — выключаем его и восстанавливаем агрессию
                    if (noAggroSelf)
                    {
                        noAggroSelf = false;
                        SetNoAggroSelf(false);
                    }
                    SetNoAggroAll(false);
                }
            }
            else
            {
                GUI.color = Color.gray;
                if (GUILayout.Button($"🚫 No Aggro All: OFF", GUILayout.Height(35)))
                {
                    noAggroAll = true;
                    // Если noAggroSelf включен — выключаем его
                    if (noAggroSelf)
                    {
                        noAggroSelf = false;
                        SetNoAggroSelf(false);
                        logger.LogInfo("⚠️ No Aggro Self выключен (несовместимо с No Aggro All)");
                    }
                    SetNoAggroAll(true);
                }
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // === УБИТЬ ВСЕХ МОНСТРОВ ===
            GUI.color = Color.red;
            if (GUILayout.Button("💀 Kill All Monsters", GUILayout.Height(35)))
            {
                KillAllMonsters();
            }
            GUI.color = Color.white;

            GUILayout.Space(5);

            // === ALL MOB AGGRESSION (выбор цели) ===
            GUI.color = new Color(1f, 0.3f, 0f);
            if (GUILayout.Button("🎯 All Mob Aggression (Select Target)", GUILayout.Height(35)))
            {
                ShowAggroMenu = !ShowAggroMenu;
                if (ShowAggroMenu)
                {
                    allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                        .Where(p => p != null && !p.ai)
                        .ToArray();
                    logger.LogInfo($"All Mob Aggression открыто. Игроков: {allPlayers?.Length ?? 0}");
                }
                else
                {
                    aggroForceActive = false;
                    selectedAggroTarget = null;
                    logger.LogInfo("All Mob Aggression закрыта");
                }
            }
            GUI.color = Color.white;
            GUILayout.Space(5);

            // === ВКЛЮЧИТЬ/ВЫКЛЮЧИТЬ АГРЕССИЮ ВСЕХ МОНСТРОВ (быстрые кнопки) ===
            GUILayout.BeginHorizontal();
            GUI.color = new Color(0.3f, 0.8f, 1f);
            if (GUILayout.Button("✅ Enable All Aggro", GUILayout.Height(28)))
            {
                EnableAllAggression();
            }
            GUI.color = new Color(1f, 0.5f, 0f);
            if (GUILayout.Button("❌ Disable All Aggro", GUILayout.Height(28)))
            {
                DisableAllAggression();
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            GUI.DragWindow();
        }

        // ===== ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ =====

        /// <summary>
        /// Установить значение квоты через рефлексию
        /// </summary>
        private void SetQuotaValue(int value)
        {
            try
            {
                var stats = SurfaceNetworkHandler.RoomStats;
                if (stats == null) return;

                // Ищем поле currentQuoutaInternal (приватное поле для CurrentQuota)
                FieldInfo quotaField = typeof(RoomStatsHolder).GetField("currentQuoutaInternal",
                    BindingFlags.NonPublic | BindingFlags.Instance);

                if (quotaField != null)
                {
                    quotaField.SetValue(stats, value);
                    ForceUpdateStats();
                    logger.LogInfo($"Квота установлена на: {value}");
                }
                else
                {
                    logger.LogError("Поле currentQuoutaInternal не найдено!");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка установки квоты: {ex.Message}");
            }
        }


        // НОВЫЕ НАСТРОЙКИ ESP
        public bool espShowDistance = true;
        public bool espShowNames = true;

        /// <summary>
        /// Обновить дальность ESP
        /// </summary>
        private void UpdateESPDistance(float distance)
        {
            ESPRenderer.SetMaxDistance(distance);
            logger.LogInfo($"ESP Distance: {distance:F0}m");
        }

        /// <summary>
        /// Обновить размер текста ESP
        /// </summary>
        private void UpdateESPTextSize(int size)
        {
            ESPRenderer.SetTextSize(size);
            logger.LogInfo($"ESP Text Size: {size}");
        }

        /// <summary>
        /// Установить значение целевой квоты через рефлексию
        /// </summary>
        private void SetTargetQuotaValue(int value)
        {
            try
            {
                var stats = SurfaceNetworkHandler.RoomStats;
                if (stats == null) return;

                // Ищем поле m_quotaToReachInternal (приватное поле для QuotaToReach)
                FieldInfo targetField = typeof(RoomStatsHolder).GetField("m_quotaToReachInternal",
                    BindingFlags.NonPublic | BindingFlags.Instance);

                if (targetField != null)
                {
                    targetField.SetValue(stats, value);
                    ForceUpdateStats();
                    logger.LogInfo($"Целевая квота установлена на: {value}");
                }
                else
                {
                    logger.LogError("Поле m_quotaToReachInternal не найдено!");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка установки целевой квоты: {ex.Message}");
            }
        }

        /// <summary>
        /// Принудительно обновить статистику через рефлексию
        /// </summary>
        private void ForceUpdateStats()
        {
            try
            {
                var stats = SurfaceNetworkHandler.RoomStats;
                if (stats == null) return;

                // Ищем приватный метод OnStatsUpdated
                MethodInfo updateMethod = typeof(RoomStatsHolder).GetMethod("OnStatsUpdated",
                    BindingFlags.NonPublic | BindingFlags.Instance);

                if (updateMethod != null)
                {
                    updateMethod.Invoke(stats, null);
                }
                else
                {
                    // Альтернатива: вызываем AddMoney(0) чтобы вызвать обновление
                    stats.AddMoney(0);
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка обновления статистики: {ex.Message}");
            }
        }

        private Dictionary<Player, float> frozenHealth = new Dictionary<Player, float>();
        private void PlayersWindow(int windowID)
        {
            // Получаем актуальный список игроков
            Player[] currentPlayers = allPlayers?.Where(p => p != null && !p.ai).ToArray() ?? new Player[0];
            int playerCount = currentPlayers.Length;

            // Считаем высоту для каждого игрока
            float playerHeight = 35f; // Высота одной строки игрока
            float extraHeight = 0f;

            // Если есть выбранный игрок - добавляем высоту для кнопок управления
            if (selectedPlayer != null)
            {
                // 4 строки кнопок + отступы
                extraHeight = 160f;

                // Если открыто окно ввода ника - добавляем еще высоту
                if (showNameInput)
                {
                    extraHeight += 70f;
                }
            }

            // Высота списка: заголовок + строки игроков + дополнительные кнопки
            float listHeight = 40f + (playerCount * playerHeight) + extraHeight;
            listHeight = Mathf.Clamp(listHeight, 80f, 480f); // Минимум 80, максимум 480

            // Высота всего окна
            float totalHeight = listHeight + 120f; // +120 для нижних кнопок
            totalHeight = Mathf.Clamp(totalHeight, 300f, 600f);
            PlayersMenuRect.height = totalHeight;

            GUILayout.Label($"<b>Players in lobby: {playerCount}</b>", GUILayout.Height(25));
            GUILayout.Space(5);

            playersScrollPos = GUILayout.BeginScrollView(playersScrollPos, GUILayout.Width(330), GUILayout.Height(listHeight));

            if (playerCount > 0)
            {
                foreach (Player player in currentPlayers)
                {
                    if (player == null) continue;
                    if (player.ai) continue;

                    bool isLocal = player == Player.localPlayer;
                    bool isSelected = selectedPlayer == player;
                    string playerName = VisorController.GetPlayerName(player);
                    bool isNameSpoofed = NameSpoofer.IsNameSpoofed(player);
                    string status = isLocal ? " (YOU)" : "";

                    GUILayout.BeginHorizontal();

                    GUI.backgroundColor = isSelected ? new Color(0.2f, 0.5f, 0.2f) : Color.gray;

                    string displayName = isNameSpoofed ? $"✏️ {playerName}" : playerName;
                    string buttonText = $"{displayName}{status}";

                    if (GUILayout.Button(buttonText, GUILayout.Height(30), GUILayout.Width(180)))
                    {
                        if (selectedPlayer == player)
                        {
                            selectedPlayer = null;
                            showNameInput = false;
                            logger.LogInfo($"Deselected {playerName}");
                        }
                        else
                        {
                            selectedPlayer = player;
                            selectedPlayerName = playerName;
                            nameInputText = NameSpoofer.GetDisplayName(player);
                            showNameInput = false;
                            logger.LogInfo($"Selected: {playerName}");
                        }
                    }

                    GUI.backgroundColor = Color.gray;

                    float health = player.data?.health ?? 0;
                    bool isDead = player.data?.dead ?? false;

                    Color healthColor = isDead ? Color.red : (health > 50 ? Color.green : (health > 25 ? Color.yellow : Color.red));
                    GUI.color = healthColor;
                    GUILayout.Label($"HP: {health:F0}", GUILayout.Width(60));
                    GUI.color = isDead ? Color.red : Color.green;
                    GUILayout.Label(isDead ? "DEAD" : "ALIVE", GUILayout.Width(50));
                    GUI.color = Color.white;

                    GUILayout.EndHorizontal();

                    // Если игрок выбран - показываем кнопки управления
                    if (isSelected)
                    {
                        // Первая строка кнопок
                        GUILayout.BeginHorizontal();
                        GUILayout.Space(20);

                        if (GUILayout.Button("Heal", GUILayout.Width(60), GUILayout.Height(25)))
                        {
                            HealPlayer(player);
                        }

                        if (GUILayout.Button("Damage", GUILayout.Width(60), GUILayout.Height(25)))
                        {
                            DamagePlayer(player, 5f);
                        }

                        if (GUILayout.Button("Kill", GUILayout.Width(60), GUILayout.Height(25)))
                        {
                            KillPlayer(player);
                        }

                        if (GUILayout.Button("Revive", GUILayout.Width(60), GUILayout.Height(25)))
                        {
                            RevivePlayer(player);
                        }

                        GUILayout.EndHorizontal();

                        // Вторая строка - телепорты
                        GUILayout.BeginHorizontal();
                        GUILayout.Space(20);

                        if (GUILayout.Button("To Me", GUILayout.Width(60), GUILayout.Height(25)))
                        {
                            TeleportToMe(player);
                        }

                        if (GUILayout.Button("To Him", GUILayout.Width(60), GUILayout.Height(25)))
                        {
                            TeleportToHim(player);
                        }

                        if (GUILayout.Button("To Dome", GUILayout.Width(70), GUILayout.Height(25)))
                        {
                            TeleportSelfToDome();
                        }

                        if (GUILayout.Button("Shock", GUILayout.Width(60), GUILayout.Height(25)))
                        {
                            ShockPlayer(player);
                        }

                        // ===== ADD MC =====
                        GUI.color = new Color(1f, 0.8f, 0f);
                        if (GUILayout.Button("+1000 MC", GUILayout.Width(70), GUILayout.Height(25)))
                        {
                            AddMetaCoinsToPlayer(player, 1000);
                        }
                        GUI.color = Color.white;

                        GUILayout.EndHorizontal();

                        // Третья строка - Godmode toggle
                        GUILayout.BeginHorizontal();
                        GUILayout.Space(20);

                        bool isGodmode = IsGodmodeEnabled(player);

                        if (isGodmode)
                        {
                            GUI.color = Color.green;
                            if (GUILayout.Button("Godmode: ON", GUILayout.Width(100), GUILayout.Height(25)))
                            {
                                ToggleGodmode(player);
                            }
                            GUI.color = Color.white;
                        }
                        else
                        {
                            GUI.color = Color.red;
                            if (GUILayout.Button("Godmode: OFF", GUILayout.Width(100), GUILayout.Height(25)))
                            {
                                ToggleGodmode(player);
                            }
                            GUI.color = Color.white;
                        }

                        GUILayout.EndHorizontal();

                        // ===== ЧЕТВЕРТАЯ СТРОКА: ИЗМЕНЕНИЕ НИКА =====
                        GUILayout.BeginHorizontal();
                        GUILayout.Space(20);

                        if (GUILayout.Button("📝 Set Nickname", GUILayout.Width(120), GUILayout.Height(25)))
                        {
                            showNameInput = !showNameInput;
                            if (showNameInput)
                            {
                                nameInputText = NameSpoofer.GetDisplayName(player);
                                logger.LogInfo($"Opened name input for {selectedPlayerName}");
                            }
                        }

                        if (isNameSpoofed)
                        {
                            GUI.color = Color.yellow;
                            if (GUILayout.Button("Reset Name", GUILayout.Width(100), GUILayout.Height(25)))
                            {
                                NameSpoofer.ResetPlayerName(player);
                                nameInputText = VisorController.GetPlayerName(player);
                                selectedPlayerName = nameInputText;
                                showNameInput = false;
                                logger.LogInfo($"Reset name for {selectedPlayerName}");
                            }
                            GUI.color = Color.white;
                        }

                        GUILayout.EndHorizontal();

                        // ===== ОКНО ВВОДА НИКА =====
                        if (showNameInput && selectedPlayer != null)
                        {
                            GUILayout.BeginHorizontal();
                            GUILayout.Space(30);

                            GUILayout.BeginVertical("box", GUILayout.Width(250));

                            GUILayout.Label($"New nickname for {selectedPlayerName}:", GUILayout.Height(20));

                            GUILayout.BeginHorizontal();

                            nameInputText = GUILayout.TextField(nameInputText, GUILayout.Height(30), GUILayout.Width(170));

                            if (GUILayout.Button("Apply", GUILayout.Height(30), GUILayout.Width(60)))
                            {
                                if (!string.IsNullOrEmpty(nameInputText))
                                {
                                    NameSpoofer.SetPlayerName(selectedPlayer, nameInputText);
                                    selectedPlayerName = nameInputText;
                                    showNameInput = false;
                                    logger.LogInfo($"Changed name to '{nameInputText}' for {selectedPlayerName}");
                                }
                            }

                            GUILayout.EndHorizontal();

                            GUILayout.Space(5);

                            GUILayout.BeginHorizontal();
                            GUILayout.FlexibleSpace();
                            if (GUILayout.Button("Close", GUILayout.Height(25), GUILayout.Width(80)))
                            {
                                showNameInput = false;
                            }
                            GUILayout.FlexibleSpace();
                            GUILayout.EndHorizontal();

                            GUILayout.EndVertical();

                            GUILayout.EndHorizontal();
                        }

                        GUILayout.Space(5);
                    }
                }
            }
            else
            {
                GUILayout.Label("No players found");
            }

            GUILayout.EndScrollView();

            GUILayout.Space(5);

            // ===== НИЖНИЙ БЛОК: КНОПКИ МАССОВЫХ ДЕЙСТВИЙ =====

            // Первая строка - основные действия
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Heal All", GUILayout.Height(28)))
            {
                HealAllPlayers();
            }

            if (GUILayout.Button("Kill All", GUILayout.Height(28)))
            {
                KillAllPlayers();
            }

            if (GUILayout.Button("Revive All", GUILayout.Height(28)))
            {
                ReviveAllPlayers();
            }

            if (GUILayout.Button("To Dome All", GUILayout.Height(28)))
            {
                TeleportAllToDome();
            }

            GUI.color = new Color(0.5f, 0.5f, 1f);
            if (GUILayout.Button("Sleep All", GUILayout.Height(28)))
            {
                ForceAllSleep();
            }
            GUI.color = Color.white;

            GUILayout.EndHorizontal();

            // Вторая строка - MC и имена
            GUILayout.BeginHorizontal();

            // ===== ADD MC ALL =====
            GUI.color = new Color(1f, 0.8f, 0f);
            if (GUILayout.Button("Add MC All (2000)", GUILayout.Height(28)))
            {
                AddMetaCoinsToAll(2000);
            }
            GUI.color = Color.white;

            if (GUILayout.Button("📝 Set All Names", GUILayout.Height(28)))
            {
                showNameInputAll = !showNameInputAll;
                if (showNameInputAll)
                {
                    nameInputAllText = "";
                    logger.LogInfo("Opened name input for ALL players");
                }
            }

            if (GUILayout.Button("🔄 Reset All Names", GUILayout.Height(28)))
            {
                NameSpoofer.ResetAllNames();
                logger.LogInfo("Reset ALL names");
            }

            GUILayout.EndHorizontal();

            // Окно ввода ника для всех игроков
            if (showNameInputAll)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Space(30);

                GUILayout.BeginVertical("box", GUILayout.Width(250));

                GUILayout.Label("Set nickname for ALL players:", GUILayout.Height(20));
                GUILayout.BeginHorizontal();

                nameInputAllText = GUILayout.TextField(nameInputAllText, GUILayout.Height(30), GUILayout.Width(170));

                if (GUILayout.Button("Apply All", GUILayout.Height(30), GUILayout.Width(60)))
                {
                    if (!string.IsNullOrEmpty(nameInputAllText))
                    {
                        NameSpoofer.SetAllPlayersName(nameInputAllText);
                        showNameInputAll = false;
                        logger.LogInfo($"Applied name '{nameInputAllText}' to ALL players");
                    }
                }

                GUILayout.EndHorizontal();
                GUILayout.Space(5);
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Close", GUILayout.Height(25), GUILayout.Width(80)))
                {
                    showNameInputAll = false;
                }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }

            GUI.DragWindow();
        }
        /// <summary>
        /// Принудительно уложить всех игроков спать
        /// </summary>
        private void ForceAllSleep()
        {
            try
            {
                // Находим все кровати в сцене
                Bed[] beds = UnityEngine.Object.FindObjectsOfType<Bed>();

                if (beds == null || beds.Length == 0)
                {
                    logger.LogError("❌ Кровати не найдены в сцене!");
                    return;
                }

                // Находим всех игроков
                Player[] players = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();

                if (players == null || players.Length == 0)
                {
                    logger.LogError("❌ Игроки не найдены!");
                    return;
                }

                logger.LogInfo($"Найдено кроватей: {beds.Length}, игроков: {players.Length}");

                // Укладываем каждого игрока на кровать
                int slept = 0;
                for (int i = 0; i < Mathf.Min(beds.Length, players.Length); i++)
                {
                    if (beds[i] != null && players[i] != null)
                    {
                        try
                        {
                            beds[i].RequestSleep(players[i]);
                            slept++;
                            logger.LogInfo($"🛏️ {GetPlayerName(players[i])} уложен спать");
                        }
                        catch (Exception ex)
                        {
                            logger.LogError($"Ошибка укладывания {GetPlayerName(players[i])}: {ex.Message}");
                        }
                    }
                }

                logger.LogInfo($"🛏️ Уложено спать {slept} игроков");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка Force All Sleep: {ex.Message}");
            }
        }
        private void TeleportAllToDome()
        {
            if (allPlayers == null) return;
            foreach (Player player in allPlayers)
            {
                if (player != null && !player.ai)
                {
                    TeleportToDome(player);
                }
            }
            logger.LogInfo("Teleported all players to dome");
        }
        // Словарь для хранения состояния Godmode
        private Dictionary<Player, bool> godmodePlayers = new Dictionary<Player, bool>();

        private bool IsGodmodeEnabled(Player player)
        {
            if (player == null) return false;
            if (godmodePlayers.ContainsKey(player))
                return godmodePlayers[player];
            return false;
        }

        private void ToggleGodmode(Player player)
        {
            if (player == null || player.data == null) return;

            if (godmodePlayers.ContainsKey(player))
            {
                godmodePlayers[player] = !godmodePlayers[player];

                if (!godmodePlayers[player])
                {
                    // Выключаем Godmode - убираем из списка заморозки
                    if (frozenHealth.ContainsKey(player))
                    {
                        frozenHealth.Remove(player);
                    }
                    logger.LogInfo($"Godmode OFF for {GetPlayerName(player)}");
                }
                else
                {
                    // Включаем Godmode - замораживаем текущее здоровье
                    frozenHealth[player] = player.data.health;
                    logger.LogInfo($"Godmode ON for {GetPlayerName(player)} (HP frozen at {player.data.health:F0})");
                }
            }
            else
            {
                godmodePlayers[player] = true;
                frozenHealth[player] = player.data.health;
                logger.LogInfo($"Godmode ON for {GetPlayerName(player)} (HP frozen at {player.data.health:F0})");
            }
        }

        private void DamagePlayer(Player player, float damage)
        {
            if (player == null || player.data == null) return;

            try
            {
                // Уменьшаем здоровье
                player.data.health -= damage;

                // Если здоровье <= 0 - убиваем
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
                        }
                        catch { }
                    }
                }

                logger.LogInfo($"Dealt {damage} damage to {GetPlayerName(player)} (HP: {player.data.health})");
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to damage {GetPlayerName(player)}: {ex.Message}");
            }
        }





        // ==========================================
        // ===== ПОЛУЧИТЬ ВСЕ ПРЕДМЕТЫ ИЗ БАЗЫ =====
        // ==========================================

        /// <summary>
        /// Получить все имена предметов из базы (без прямого использования Item)
        /// </summary>
        public static List<string> GetAllItemNamesFromDatabase()
        {
            List<string> itemNames = new List<string>();

            try
            {
                // Используем рефлексию для доступа к Objects
                var database = ItemDatabase.Instance;
                if (database == null)
                {
                    logger.LogError("❌ ItemDatabase не инициализирован!");
                    return itemNames;
                }

                // Получаем Objects через рефлексию
                var objectsField = typeof(ItemDatabase).GetField("Objects",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (objectsField == null)
                {
                    logger.LogError("❌ Поле Objects не найдено в ItemDatabase!");
                    return itemNames;
                }

                var objects = objectsField.GetValue(database) as System.Collections.IList;
                if (objects == null || objects.Count == 0)
                {
                    logger.LogWarning("⚠️ В ItemDatabase нет предметов!");
                    return itemNames;
                }

                foreach (var obj in objects)
                {
                    if (obj == null) continue;

                    // Получаем имя через рефлексию
                    var nameField = obj.GetType().GetField("name",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (nameField != null)
                    {
                        string name = nameField.GetValue(obj) as string;
                        if (!string.IsNullOrEmpty(name))
                        {
                            if (name.Contains("(Clone)"))
                                name = name.Replace("(Clone)", "").Trim();
                            itemNames.Add(name);
                        }
                    }
                }

                logger.LogInfo($"📦 Найдено предметов в базе: {itemNames.Count}");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка получения предметов: {ex.Message}");
            }

            return itemNames;
        }

        /// <summary>
        /// Получить все предметы из базы (для отладки)
        /// </summary>
        public static List<string> GetAllItemsInfo()
        {
            List<string> itemInfo = new List<string>();

            try
            {
                var database = ItemDatabase.Instance;
                if (database == null)
                {
                    logger.LogError("❌ ItemDatabase не инициализирован!");
                    return itemInfo;
                }

                var objectsField = typeof(ItemDatabase).GetField("Objects",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (objectsField == null)
                {
                    logger.LogError("❌ Поле Objects не найдено в ItemDatabase!");
                    return itemInfo;
                }

                var objects = objectsField.GetValue(database) as System.Collections.IList;
                if (objects == null || objects.Count == 0)
                {
                    logger.LogWarning("⚠️ В ItemDatabase нет предметов!");
                    return itemInfo;
                }

                foreach (var obj in objects)
                {
                    if (obj == null) continue;

                    string name = obj.GetType().GetField("name")?.GetValue(obj) as string ?? "Unknown";
                    bool spawnable = false;
                    bool purchasable = false;
                    int price = 0;
                    string itemType = "Unknown";

                    // Получаем поля через рефлексию
                    var spawnableField = obj.GetType().GetField("spawnable");
                    if (spawnableField != null && spawnableField.FieldType == typeof(bool))
                        spawnable = (bool)spawnableField.GetValue(obj);

                    var purchasableField = obj.GetType().GetField("purchasable");
                    if (purchasableField != null && purchasableField.FieldType == typeof(bool))
                        purchasable = (bool)purchasableField.GetValue(obj);

                    var priceField = obj.GetType().GetField("price");
                    if (priceField != null && priceField.FieldType == typeof(int))
                        price = (int)priceField.GetValue(obj);

                    var typeField = obj.GetType().GetField("itemType");
                    if (typeField != null)
                        itemType = typeField.GetValue(obj)?.ToString() ?? "Unknown";

                    if (name.Contains("(Clone)"))
                        name = name.Replace("(Clone)", "").Trim();

                    string info = $"📦 {name} | Тип: {itemType} | Спавн: {(spawnable ? "✅" : "❌")} | Покупка: {(purchasable ? "✅" : "❌")} | Цена: {price}";
                    itemInfo.Add(info);
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка получения информации о предметах: {ex.Message}");
            }

            return itemInfo;
        }

        /// <summary>
        /// Вывести все предметы в лог
        /// </summary>
        public static void DebugAllItems()
        {
            List<string> items = GetAllItemsInfo();

            if (items.Count == 0)
            {
                logger.LogWarning("⚠️ Предметы не найдены!");
                return;
            }

            logger.LogInfo($"=== ВСЕ ПРЕДМЕТЫ ({items.Count}) ===");

            foreach (string item in items)
            {
                logger.LogInfo(item);
            }
        }

        /// <summary>
        /// Обновить список предметов в itemList
        /// </summary>
        private void RefreshItemList()
        {
            try
            {
                List<string> itemNames = GetAllItemNamesFromDatabase();

                if (itemNames.Count > 0)
                {
                    itemList = itemNames.ToArray();
                    logger.LogInfo($"🔄 Список предметов обновлён: {itemList.Length} предметов");
                }
                else
                {
                    logger.LogWarning("⚠️ Не удалось обновить список предметов");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка обновления списка предметов: {ex.Message}");
            }
        }

        /// <summary>
        /// Попытка спавна предмета по имени
        /// </summary>
        public void SpawnItemByName(string itemName)
        {
            try
            {
                if (Player.localPlayer == null)
                {
                    logger.LogError("LocalPlayer is null");
                    return;
                }

                // Ищем предмет в ItemDatabase
                var database = ItemDatabase.Instance;
                if (database == null)
                {
                    logger.LogError("❌ ItemDatabase не инициализирован!");
                    return;
                }

                var objectsField = typeof(ItemDatabase).GetField("Objects",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (objectsField == null)
                {
                    logger.LogError("❌ Поле Objects не найдено!");
                    return;
                }

                var objects = objectsField.GetValue(database) as System.Collections.IList;
                if (objects == null)
                {
                    logger.LogError("❌ Objects is null!");
                    return;
                }

                object foundItem = null;
                foreach (var obj in objects)
                {
                    if (obj == null) continue;

                    var nameField = obj.GetType().GetField("name",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (nameField != null)
                    {
                        string name = nameField.GetValue(obj) as string;
                        if (name.Contains("(Clone)"))
                            name = name.Replace("(Clone)", "").Trim();

                        if (name == itemName)
                        {
                            foundItem = obj;
                            break;
                        }
                    }
                }

                if (foundItem == null)
                {
                    logger.LogError($"❌ Предмет '{itemName}' не найден в базе!");
                    return;
                }

                // Пытаемся заспавнить через метод SpawnItem
                var spawnMethod = typeof(Item).GetMethod("SpawnItem",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

                if (spawnMethod != null)
                {
                    spawnMethod.Invoke(null, new object[] { foundItem });
                    logger.LogInfo($"✅ Предмет '{itemName}' заспавнен!");
                    return;
                }

                // Альтернативный способ через рефлексию
                var itemObjectField = foundItem.GetType().GetField("itemObject",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (itemObjectField != null)
                {
                    GameObject itemPrefab = itemObjectField.GetValue(foundItem) as GameObject;
                    if (itemPrefab != null)
                    {
                        Camera mainCam = Camera.main;
                        if (mainCam != null)
                        {
                            Vector3 spawnPos = mainCam.transform.position + mainCam.transform.forward * 3f;
                            spawnPos.y += 1.5f;

                            // Создаём через Photon или Instantiate
                            GameObject spawned = PhotonNetwork.Instantiate(itemPrefab.name, spawnPos, Quaternion.identity);
                            if (spawned != null)
                            {
                                logger.LogInfo($"✅ Предмет '{itemName}' заспавнен через Photon!");
                                return;
                            }
                        }
                    }
                }

                logger.LogError($"❌ Не удалось заспавнить предмет '{itemName}'!");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка спавна предмета: {ex.Message}");
            }
        }



        /// <summary>
        /// Надёжно телепортирует локального игрока: игрок здесь на Rigidbody-физике,
        /// поэтому простого transform.position = ... недостаточно — Rigidbody хранит
        /// свою внутреннюю позицию и скорость, и на следующем FixedUpdate тянет объект
        /// обратно туда, откуда он "ехал". Явно синхронизируем и Rigidbody, и transform.
        /// </summary>
        private void TeleportLocalPlayerTo(Vector3 targetPosition)
        {
            if (Player.localPlayer == null) return;

            Player.localPlayer.transform.position = targetPosition;

            Rigidbody[] rigidbodies = Player.localPlayer.GetComponentsInChildren<Rigidbody>();
            foreach (Rigidbody rb in rigidbodies)
            {
                if (rb == null) continue;
                rb.position = targetPosition;
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            Physics.SyncTransforms();
        }

        /// <summary>
        /// Телепортирует ТОЛЬКО тебя к куполу — использует уже закэшированные в
        /// GameObjectManager ссылки на реальный DivingBell/UseDivingBellButton вместо
        /// слепого перебора всех объектов сцены (тот перебор мог цеплять случайный
        /// объект с похожим именем — отсюда "телепорт за карту").
        /// В сцене шахты (во время погружения) физического DivingBell не существует —
        /// телепорт туда там принципиально невозможен, это не баг.
        /// </summary>
        private void TeleportSelfToDome()
        {
            if (Player.localPlayer == null) return;

            var manager = Content.Manager.GameObjectManager.Instance;
            Transform anchor = manager?.divingBellButton != null
                ? manager.divingBellButton.transform
                : manager?.divingBell != null
                    ? manager.divingBell.transform
                    : null;

            if (anchor == null)
            {
                logger.LogError("TeleportSelfToDome: DivingBell не найден в этой сцене (в шахте купола не существует).");
                return;
            }

            Vector3 target = anchor.position + Vector3.up * 1f;
            TeleportLocalPlayerTo(target);
            logger.LogInfo($"Teleported you to dome at {target}");
        }








        private void TeleportToMe(Player player)
        {
            if (player == null) return;
            if (player == Player.localPlayer)
            {
                TeleportLocalPlayerTo(Player.localPlayer.transform.position);
                logger.LogInfo($"Teleported you to yourself?");
                return;
            }
            player.transform.position = Player.localPlayer.transform.position;
            logger.LogInfo($"Teleported {GetPlayerName(player)} to you");
        }

        private void TeleportToHim(Player player)
        {
            if (player == null || Player.localPlayer == null) return;
            TeleportLocalPlayerTo(player.transform.position);
            logger.LogInfo($"Teleported you to {GetPlayerName(player)}");
        }

        private void TeleportToDome(Player player)
        {
            if (player == null) return;

            try
            {
                // Ищем DivingBell в игре
                DivingBell divingBell = UnityEngine.Object.FindObjectOfType<DivingBell>();
                if (divingBell != null)
                {
                    // Телепортируем внутрь купола
                    Vector3 domePos = divingBell.transform.position;
                    // Поднимаем чуть выше чтобы не застрять в полу
                    domePos.y += 2f;
                    player.transform.position = domePos;
                    logger.LogInfo($"Teleported {GetPlayerName(player)} to dome");
                    return;
                }

                // Если DivingBell не найден, ищем UseDivingBellButton
                UseDivingBellButton button = UnityEngine.Object.FindObjectOfType<UseDivingBellButton>();
                if (button != null)
                {
                    Vector3 buttonPos = button.transform.position;
                    buttonPos.y += 2f;
                    player.transform.position = buttonPos;
                    logger.LogInfo($"Teleported {GetPlayerName(player)} to dome button");
                    return;
                }

                // Если ничего не найдено - ищем по тегу или имени
                GameObject dome = GameObject.FindGameObjectWithTag("DivingBell");
                if (dome != null)
                {
                    Vector3 domePos = dome.transform.position;
                    domePos.y += 2f;
                    player.transform.position = domePos;
                    logger.LogInfo($"Teleported {GetPlayerName(player)} to dome (by tag)");
                    return;
                }

                // Ищем любой объект с DivingBell в названии
                GameObject[] allObjects = UnityEngine.Object.FindObjectsOfType<GameObject>();
                foreach (GameObject obj in allObjects)
                {
                    if (obj.name.ToLower().Contains("divingbell") || obj.name.ToLower().Contains("dome"))
                    {
                        Vector3 objPos = obj.transform.position;
                        objPos.y += 2f;
                        player.transform.position = objPos;
                        logger.LogInfo($"Teleported {GetPlayerName(player)} to {obj.name}");
                        return;
                    }
                }

                logger.LogError("DivingBell not found in game!");
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to teleport to dome: {ex.Message}");
            }
        }

        // ============ Индивидуальные методы для игроков ============

        private void HealPlayer(Player player)
        {
            if (player != null && player.data != null && !player.ai)
            {
                player.data.health = 100f;
                if (player.data.dead)
                {
                    player.CallRevive();
                }
                logger.LogInfo($"Healed {GetPlayerName(player)}");
            }
        }

        private void KillPlayer(Player player)
        {
            if (player != null && player.data != null && !player.ai)
            {
                if (!player.data.dead)
                {
                    try
                    {
                        MethodInfo method = player.GetType().GetMethod("CallDie", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (method != null)
                        {
                            method.Invoke(player, null);
                            logger.LogInfo($"Killed {GetPlayerName(player)}");
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogError($"Failed to kill {GetPlayerName(player)}: {ex.Message}");
                    }
                }
            }
        }


        private void RevivePlayer(Player player)
        {
            if (player != null && player.data != null && player.data.dead && !player.ai)
            {
                player.CallRevive();
                logger.LogInfo($"Revived {GetPlayerName(player)}");
            }
        }

        private void TeleportPlayer(Player player)
        {
            if (player != null && Player.localPlayer != null && !player.ai)
            {
                player.transform.position = Player.localPlayer.transform.position;
                logger.LogInfo($"Teleported {GetPlayerName(player)} to you");
            }
        }


        private void ShockPlayer(Player player)
        {
            if (player != null && player.refs != null && player.refs.view != null && !player.ai)
            {
                try
                {
                    player.refs.view.RPC("RPCA_CallTakeDamageAndTase", RpcTarget.All, new object[] { 0f, 1f });
                    logger.LogInfo($"Shocked {GetPlayerName(player)}");
                }
                catch (Exception ex)
                {
                    logger.LogError($"Failed to shock {GetPlayerName(player)}: {ex.Message}");
                }
            }
        }

        private void GodmodePlayer(Player player)
        {
            if (player != null && player.data != null && !player.ai)
            {
                player.data.health = 9999f;
                logger.LogInfo($"Godmode enabled for {GetPlayerName(player)}");
            }
        }

        // ============ Методы для всех игроков ============

        private void HealAllPlayers()
        {
            if (allPlayers == null) return;
            foreach (Player player in allPlayers)
            {
                if (player != null && player.data != null && !player.ai)
                {
                    player.data.health = 100f;
                    if (player.data.dead)
                    {
                        player.CallRevive();
                    }
                }
            }
            logger.LogInfo("Healed all players");
        }

        private void KillAllPlayers()
        {
            if (allPlayers == null) return;
            foreach (Player player in allPlayers)
            {
                if (player != null && player != Player.localPlayer && player.data != null && !player.ai)
                {
                    if (!player.data.dead)
                    {
                        try
                        {
                            MethodInfo method = player.GetType().GetMethod("CallDie", BindingFlags.Instance | BindingFlags.NonPublic);
                            if (method != null)
                            {
                                method.Invoke(player, null);
                            }
                        }
                        catch (Exception ex)
                        {
                            logger.LogError($"Failed to kill player: {ex.Message}");
                        }
                    }
                }
            }
            logger.LogInfo("Killed all players");
        }

        private void ReviveAllPlayers()
        {
            if (allPlayers == null) return;
            foreach (Player player in allPlayers)
            {
                if (player != null && player.data != null && !player.ai)
                {
                    if (player.data.dead)
                    {
                        player.CallRevive();
                    }
                }
            }
            logger.LogInfo("Revived all players");
        }


        private int spawnTab = 0; // 0 - Monsters, 1 - Items, 2 - Hats
        private string[] spawnTabs = new string[] { "Monsters", "Items", "Hats" };
        private Vector2 monsterScrollPos = Vector2.zero;
        private Vector2 itemsScrollPos = Vector2.zero;
        private int selectedMonsterIndex = 0;
        private int selectedItemIndex = 0;




        // ==========================================
        // ===== META COINS FUNCTIONS =====
        // ==========================================

        /// <summary>
        /// Добавить Meta Coins игроку
        /// </summary>
        public static void AddMetaCoinsToPlayer(Player player, int amount)
        {
            if (player == null)
            {
                logger.LogError("❌ Игрок не найден!");
                return;
            }

            try
            {
                // Если игрок локальный - добавляем через MetaProgressionHandler
                if (player == Player.localPlayer)
                {
                    var metaHandler = RetrievableSingleton<MetaProgressionHandler>.Instance;
                    if (metaHandler != null)
                    {
                        var field = typeof(MetaProgressionHandler).GetField("metaCoins",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                        if (field != null)
                        {
                            int currentCoins = (int)field.GetValue(metaHandler);
                            int newCoins = currentCoins + amount;
                            field.SetValue(metaHandler, newCoins);

                            var updateMethod = typeof(MetaProgressionHandler).GetMethod("UpdateAndSave",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            if (updateMethod != null)
                            {
                                updateMethod.Invoke(metaHandler, null);
                            }

                            logger.LogInfo($"🪙 Добавлено {amount} MC игроку {GetPlayerName(player)} (Всего: {newCoins})");
                            return;
                        }
                    }
                }

                // Для других игроков - пытаемся через RPC или рефлексию
                logger.LogWarning($"⚠️ Добавление MC для {GetPlayerName(player)} работает только для локального игрока");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка добавления MC: {ex.Message}");
            }
        }

        /// <summary>
        /// Добавить Meta Coins всем игрокам (только локальному)
        /// </summary>
        public static void AddMetaCoinsToAll(int amount)
        {
            try
            {
                var metaHandler = RetrievableSingleton<MetaProgressionHandler>.Instance;
                if (metaHandler == null)
                {
                    logger.LogError("❌ MetaProgressionHandler не найден!");
                    return;
                }

                var field = typeof(MetaProgressionHandler).GetField("metaCoins",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (field != null)
                {
                    int currentCoins = (int)field.GetValue(metaHandler);
                    int newCoins = currentCoins + amount;
                    field.SetValue(metaHandler, newCoins);

                    var updateMethod = typeof(MetaProgressionHandler).GetMethod("UpdateAndSave",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (updateMethod != null)
                    {
                        updateMethod.Invoke(metaHandler, null);
                    }

                    logger.LogInfo($"🪙 Добавлено {amount} MC ВСЕМ игрокам (Всего у вас: {newCoins})");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка добавления MC всем: {ex.Message}");
            }
        }



        // ==========================================
        // ===== HAT FUNCTIONS =====
        // ==========================================

        /// <summary>
        /// Получить все шляпы из базы
        /// </summary>
        public static List<Hat> GetAllHats()
        {
            List<Hat> allHats = new List<Hat>();

            try
            {
                if (HatDatabase.instance != null && HatDatabase.instance.hats != null)
                {
                    allHats.AddRange(HatDatabase.instance.hats);
                    logger.LogInfo($"📋 Найдено шляп: {allHats.Count}");
                }
                else
                {
                    logger.LogError("❌ HatDatabase не инициализирован!");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка получения шляп: {ex.Message}");
            }

            return allHats;
        }

        /// <summary>
        /// Получить все имена шляп
        /// </summary>
        public static List<string> GetAllHatNames()
        {
            List<string> hatNames = new List<string>();

            try
            {
                if (HatDatabase.instance != null && HatDatabase.instance.hats != null)
                {
                    foreach (Hat hat in HatDatabase.instance.hats)
                    {
                        if (hat != null)
                        {
                            hatNames.Add(hat.GetName());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка получения имён шляп: {ex.Message}");
            }

            return hatNames;
        }

        /// <summary>
        /// Разблокировать все шляпы
        /// </summary>
        public static void UnlockAllHats()
        {
            try
            {
                if (HatDatabase.instance == null || HatDatabase.instance.hats == null)
                {
                    logger.LogError("❌ HatDatabase не инициализирован!");
                    return;
                }

                int count = 0;
                foreach (Hat hat in HatDatabase.instance.hats)
                {
                    if (hat != null)
                    {
                        int index = HatDatabase.instance.GetIndexOfHat(hat);
                        MetaProgressionHandler.UnlockHat(index);
                        count++;
                    }
                }

                logger.LogInfo($"🎩 Разблокировано {count} шляп!");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка разблокировки шляп: {ex.Message}");
            }
        }

        /// <summary>
        /// Принудительно добавить шляпу в магазин (ресток)
        /// </summary>
        public static void ForceRestockShopRPC()
        {
            try
            {
                HatShop shop = HatShop.instance;
                if (shop == null)
                {
                    shop = UnityEngine.Object.FindObjectOfType<HatShop>();
                    if (shop != null)
                        HatShop.instance = shop;
                }

                if (shop == null)
                {
                    logger.LogError("HatShop не найден!");
                    return;
                }

                if (!PhotonNetwork.IsMasterClient)
                {
                    logger.LogWarning("Только хост может рестокнуть магазин!");
                    return;
                }

                // Получаем PhotonView
                PhotonView view = shop.GetComponent<PhotonView>();
                if (view == null)
                {
                    logger.LogError("PhotonView не найден на HatShop!");
                    return;
                }

                // Генерируем новый seed
                int newSeed = DateTime.Today.Date.GetHashCode() + UnityEngine.Random.Range(0, 999);

                // Вызываем RPC
                view.RPC("RPCA_StockShop", RpcTarget.All, new object[] { newSeed });

                logger.LogInfo($"Магазин шляп обновлён через RPC (seed: {newSeed})");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка RPC рестока: {ex.Message}");
            }
        }

        /// <summary>
        /// Получить информацию о шляпе
        /// </summary>
        public static string GetHatInfo(Hat hat)
        {
            if (hat == null) return "❌ Шляпа не найдена";

            string name = hat.GetName();
            string rarity = hat.rarity.ToString();
            int price = hat.GetBasePrice();

            return $"{name} | Редкость: {rarity} | Цена: {price} MC";
        }


        private string[] hatNames = new string[]
{
    "Balaclava", "Beanie", "Bucket hat", "Cat ears", "Chefs hat",
    "Floppy hat", "Homburg", "Curly hair", "Bowler hat", "Cap",
    "Propeller hat", "Clown hair", "Cowboy hat", "Crown", "Halo",
    "Horns", "Hotdog hat", "Jesters hat", "Ghost hat", "Milk hat",
    "News cap", "Pirate hat", "Sports helmet", "Savannah hair",
    "Tooop hat", "Top hat", "Party hat", "Shroom hat", "Ushanka",
    "Witch hat", "Hard hat"
};

        private int selectedHatIndex = 0;
        private Vector2 hatScrollPos = Vector2.zero;



        /// <summary>
        /// Получить список всех монстров из игры через рефлексию
        /// </summary>
        public static List<string> GetAllMonstersFromGame()
        {
            List<string> monsterNames = new List<string>();

            try
            {
                // === СПОСОБ 1: Через MonsterSpawner (ищем поля с монстрами) ===
                var spawnerType = Type.GetType("MonsterSpawner, Assembly-CSharp");
                if (spawnerType != null)
                {
                    // Ищем поле monster (строка)
                    var monsterField = spawnerType.GetField("monster",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    // Ищем поле monsterPrefab (GameObject)
                    var monsterPrefabField = spawnerType.GetField("monsterPrefab",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    // Ищем массив или список монстров
                    var monstersField = spawnerType.GetField("monsters",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);

                    if (monstersField != null)
                    {
                        var monsters = monstersField.GetValue(null) as System.Collections.IList;
                        if (monsters != null)
                        {
                            foreach (var m in monsters)
                            {
                                if (m != null)
                                {
                                    string name = m.ToString();
                                    if (!string.IsNullOrEmpty(name) && !monsterNames.Contains(name))
                                    {
                                        if (name.Contains("(Clone)"))
                                            name = name.Replace("(Clone)", "").Trim();
                                        monsterNames.Add(name);
                                    }
                                }
                            }
                        }
                    }

                    // Ищем поле monsterList
                    var monsterListField = spawnerType.GetField("monsterList",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);

                    if (monsterListField != null)
                    {
                        var list = monsterListField.GetValue(null) as System.Collections.IList;
                        if (list != null)
                        {
                            foreach (var m in list)
                            {
                                if (m != null)
                                {
                                    string name = m.ToString();
                                    if (!string.IsNullOrEmpty(name) && !monsterNames.Contains(name))
                                    {
                                        if (name.Contains("(Clone)"))
                                            name = name.Replace("(Clone)", "").Trim();
                                        monsterNames.Add(name);
                                    }
                                }
                            }
                        }
                    }
                }

                // === СПОСОБ 2: Ищем все префабы монстров через Resources ===
                if (monsterNames.Count == 0)
                {
                    // Пробуем загрузить все из папки Monsters
                    GameObject[] allPrefabs = Resources.LoadAll<GameObject>("");
                    foreach (GameObject prefab in allPrefabs)
                    {
                        if (prefab != null)
                        {
                            // Проверяем наличие компонента MonsterSyncer или Bot
                            if (prefab.GetComponent<MonsterSyncer>() != null ||
                                prefab.GetComponent<Bot>() != null ||
                                prefab.GetComponent<Player>() != null && prefab.GetComponent<Player>().ai)
                            {
                                string name = prefab.name;
                                if (name.Contains("(Clone)"))
                                    name = name.Replace("(Clone)", "").Trim();
                                if (!monsterNames.Contains(name))
                                    monsterNames.Add(name);
                            }
                        }
                    }
                }

                // === СПОСОБ 3: Ищем через все загруженные объекты ===
                if (monsterNames.Count == 0)
                {
                    // Ищем все объекты типа MonsterSyncer в ресурсах
                    MonsterSyncer[] allSyncers = Resources.FindObjectsOfTypeAll<MonsterSyncer>();
                    foreach (MonsterSyncer syncer in allSyncers)
                    {
                        if (syncer != null)
                        {
                            string name = syncer.gameObject.name;
                            if (name.Contains("(Clone)"))
                                name = name.Replace("(Clone)", "").Trim();
                            if (!monsterNames.Contains(name))
                                monsterNames.Add(name);
                        }
                    }
                }

                // === СПОСОБ 4: Через существующий список (если ничего не нашли) ===
                if (monsterNames.Count == 0)
                {
                    logger.LogWarning("⚠️ Не удалось найти монстров в игре, использую стандартный список");
                    monsterNames.AddRange(new string[]
                    {
                "AnglerMimic", "BarnacleBall", "BigSlap", "Bombs", "Dog", "Ear",
                "EyeGuy", "Flicker", "Ghost", "Jelly", "Knifo", "Larva",
                "MimicInfiltrator", "Mouthe", "Slurper", "Snatcho", "Spider",
                "Snail", "Toolkit_Fan", "Toolkit_Hammer", "Toolkit_Iron",
                "Toolkit_Vaccuum", "Toolkit_Whisk", "Toolkit_Wisk",
                "Weeping", "Zombe"
                    });
                }

                logger.LogInfo($"👾 Найдено монстров в игре: {monsterNames.Count}");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка получения монстров: {ex.Message}");
            }

            return monsterNames;
        }

        private void RefreshMonsterList()
        {
            try
            {
                List<string> monsterNames = GetAllMonstersFromGame();

                if (monsterNames.Count > 0)
                {
                    monsterList = monsterNames.ToArray();
                    logger.LogInfo($"🔄 Список монстров обновлён: {monsterList.Length} монстров");
                }
                else
                {
                    logger.LogWarning("⚠️ Не удалось обновить список монстров");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка обновления списка монстров: {ex.Message}");
            }
        }
        // Список монстров
        // Список монстров (обновленный)
        private string[] monsterList = new string[]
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

        // Список предметов (обновленный)
        private string[] itemList = new string[]
        {
    // Инструменты и оборудование
    "Defibrilator",
    "RescueHook",
    "ShockStick",
    "Winch",
    "GrabberArm",
    "Hugger",
    "Clapper",
    
    // Фонарики
    "Old Flashlight",
    "Modern Flashlight",
    "Modern Flashlight Pro",
    "Long Flashlight",
    "Long Flashlight Pro",
    "Wide Flashlight 2",
    "Wide Flashlight 3",
    "FakeOldFlashlight",
    
    // Камеры
    "Camera",
    "CameraBroken",
    
    // Еда и предметы
    "Apple",
    "Bone",
    "Brain on a stick",
    "Chorby",
    "Shroom",
    "Skull",
    "Spine",
    "Ribcage",
    
    // Оружие и взрывчатка
    "Bomb",
    "NorfGun",
    "PartyPopper",
    
    // Эмоции
    "Emote_Applause",
    "Emote_Choke",
    "Emote_Choked",
    "Emote_Dance4TokTok",
    "Emote_FingerScratch",
    "Emote_HalfBackflip",
    "Emote_Handstand",
    "Emote_HuggerHeal",
    "Emote_JumpJack",
    "Emote_MiddleFings",
    "Emote_Peace",
    "Emote_PushUp",
    "Emote_Shrug",
    "Emote_Stretch",
    "Emote_Thumbnail1",
    "Emote_Thumbnail2",
    "Emote_ThumbsUp",
    
    // Прочее
    "Boom Mic",
    "Reporter Mic",
    "Disc",
    "LostDisc",
    "SoundPlayer",
    "WalkieTalkie",
    "SketchPad",
    "TitleCardItemBgWhite",
    "GooBall",
    "Flare",
    "Container",
    "Radio",
    "HardHat",
    "HermansBag",
    "SirMonsterBurger",
    
    // Мебель и декор
    "Animal statue",
    "Aminal stateu",
    "FredGull",
    "Old Painting"
        };


        private void SpawnWindow(int windowID)
        {
            // Вкладки
            spawnTab = GUILayout.Toolbar(spawnTab, spawnTabs, GUILayout.Height(30));
            GUILayout.Space(10);

            if (spawnTab == 0)
            {
                // ===== MONSTERS TAB =====
                GUILayout.Label($"<b>Monsters: {monsterList.Length}</b>", GUILayout.Height(25));
                GUILayout.Space(5);

                // ===== КНОПКА ОБНОВЛЕНИЯ =====
                GUI.color = new Color(0.3f, 0.8f, 1f);
                if (GUILayout.Button("🔄 Refresh Monster List", GUILayout.Height(25)))
                {
                    RefreshMonsterList();
                }
                GUI.color = Color.white;
                GUILayout.Space(5);

                monsterScrollPos = GUILayout.BeginScrollView(monsterScrollPos, GUILayout.Width(330), GUILayout.Height(180));

                for (int i = 0; i < monsterList.Length; i++)
                {
                    bool isSelected = selectedMonsterIndex == i;
                    string monsterName = monsterList[i];

                    GUI.backgroundColor = isSelected ? new Color(0.2f, 0.5f, 0.2f) : Color.gray;

                    if (GUILayout.Button(monsterName, GUILayout.Height(28)))
                    {
                        selectedMonsterIndex = i;
                        logger.LogInfo($"Selected monster: {monsterName}");
                    }

                    GUI.backgroundColor = Color.gray;
                }

                GUILayout.EndScrollView();

                GUILayout.Space(10);

                // Кнопка спавна выбранного монстра
                GUI.color = Color.red;
                if (GUILayout.Button($"Spawn {monsterList[selectedMonsterIndex]}", GUILayout.Height(35)))
                {
                    SpawnMonster(monsterList[selectedMonsterIndex]);
                }
                GUI.color = Color.white;
            }
            else if (spawnTab == 1)
            {
                // ===== ITEMS TAB =====
                GUILayout.Label($"<b>Items: {itemList.Length}</b>", GUILayout.Height(25));
                GUILayout.Space(5);

                // ===== КНОПКА ОБНОВЛЕНИЯ СПИСКА =====
                GUI.color = new Color(0.3f, 0.8f, 1f);
                if (GUILayout.Button("🔄 Refresh Item List", GUILayout.Height(25)))
                {
                    RefreshItemList();
                }
                GUI.color = Color.white;
                GUILayout.Space(5);

                itemsScrollPos = GUILayout.BeginScrollView(itemsScrollPos, GUILayout.Width(330), GUILayout.Height(250));

                for (int i = 0; i < itemList.Length; i++)
                {
                    bool isSelected = selectedItemIndex == i;
                    string itemName = itemList[i];

                    GUI.backgroundColor = isSelected ? new Color(0.2f, 0.5f, 0.2f) : Color.gray;

                    if (GUILayout.Button(itemName, GUILayout.Height(30)))
                    {
                        selectedItemIndex = i;
                        logger.LogInfo($"Selected item: {itemName}");
                    }

                    GUI.backgroundColor = Color.gray;
                }

                GUILayout.EndScrollView();

                GUILayout.Space(10);

                // Кнопка спавна выбранного предмета
                GUI.color = Color.yellow;
                if (GUILayout.Button($"Spawn {itemList[selectedItemIndex]}", GUILayout.Height(35)))
                {
                    SpawnItem(itemList[selectedItemIndex]);
                }
                GUI.color = Color.white;
            }
            else if (spawnTab == 2)
            {
                // ===== HATS TAB =====
                GUILayout.Label($"<b>Hats: {hatNames.Length}</b>", GUILayout.Height(25));
                GUILayout.Space(5);

                hatScrollPos = GUILayout.BeginScrollView(hatScrollPos, GUILayout.Width(330), GUILayout.Height(200));

                for (int i = 0; i < hatNames.Length; i++)
                {
                    bool isSelected = selectedHatIndex == i;
                    string hatName = hatNames[i];

                    GUI.backgroundColor = isSelected ? new Color(0.2f, 0.5f, 0.2f) : Color.gray;

                    if (GUILayout.Button(hatName, GUILayout.Height(25)))
                    {
                        selectedHatIndex = i;
                        logger.LogInfo($"Selected hat: {hatName}");
                    }

                    GUI.backgroundColor = Color.gray;
                }

                GUILayout.EndScrollView();

                GUILayout.Space(10);

                // === ВЫДАТЬ ШЛЯПУ СЕБЕ ===
                GUI.color = new Color(1f, 0.8f, 0f);
                if (GUILayout.Button($"Give {hatNames[selectedHatIndex]} to me", GUILayout.Height(35)))
                {
                    GiveHatToPlayer(hatNames[selectedHatIndex], Player.localPlayer);
                }
                GUI.color = Color.white;

                GUILayout.Space(5);

                // === ВЫДАТЬ ШЛЯПУ ВСЕМ ===
                GUI.color = new Color(0.5f, 1f, 0.5f);
                if (GUILayout.Button($"Give {hatNames[selectedHatIndex]} to ALL", GUILayout.Height(35)))
                {
                    GiveHatToAll(hatNames[selectedHatIndex]);
                }
                GUI.color = Color.white;

                GUILayout.Space(5);

                // === УБРАТЬ ШЛЯПУ ===
                GUI.color = Color.red;
                if (GUILayout.Button("Remove Hat from me", GUILayout.Height(30)))
                {
                    RemoveHatFromPlayer(Player.localPlayer);
                }
                GUI.color = Color.white;

                GUILayout.Space(5);

                if (GUILayout.Button("Remove Hats from ALL", GUILayout.Height(30)))
                {
                    RemoveHatsFromAll();
                }
                GUI.color = Color.white;

                GUILayout.Space(10);

                // ==========================================
                // ===== НОВЫЕ КНОПКИ =====
                // ==========================================
                GUILayout.Label("=== Extra Actions ===", UITheme.Header);
                GUILayout.Space(5);

                // === РАЗБЛОКИРОВАТЬ ВСЕ ШЛЯПЫ ===
                GUI.color = new Color(1f, 0.5f, 0f);
                if (GUILayout.Button("Unlock ALL Hats", GUILayout.Height(35)))
                {
                    UnlockAllHats();
                }
                GUI.color = Color.white;

                GUILayout.Space(5);

                // === РЕСТОКНУТЬ МАГАЗИН ===
                if (PhotonNetwork.IsMasterClient)
                {
                    GUI.color = new Color(0.3f, 0.8f, 1f);
                    if (GUILayout.Button("Restock Shop (Host)", GUILayout.Height(35)))
                    {
                        ForceRestockShopRPC();
                    }
                    GUI.color = Color.white;
                }
                else
                {
                    GUI.color = Color.gray;
                    GUILayout.Button("Restock Shop (Host only)", GUILayout.Height(35));
                    GUI.color = Color.white;
                }

                GUILayout.Space(5);

                // === ПОКАЗАТЬ КОЛИЧЕСТВО ШЛЯП ===
                int hatCount = GetAllHats().Count;
                GUILayout.Label($"Total hats in database: {hatCount}", UITheme.Label);
            }

            GUI.DragWindow();
        }



        // ==========================================
        // ===== HAT SYSTEM (РАБОЧАЯ ВЕРСИЯ) =====
        // ==========================================

        /// <summary>
        /// Получить индекс шляпы по имени
        /// </summary>
        private int GetHatIndexByName(string hatName)
        {
            try
            {
                // Ищем в HatDatabase
                if (HatDatabase.instance != null && HatDatabase.instance.hats != null)
                {
                    for (int i = 0; i < HatDatabase.instance.hats.Length; i++)
                    {
                        Hat hat = HatDatabase.instance.hats[i];
                        if (hat != null)
                        {
                            string name = hat.GetName();
                            if (name == hatName || hat.displayName == hatName)
                            {
                                return i;
                            }
                        }
                    }
                }

                // Если не нашли - ищем через Resources
                Hat[] allHats = Resources.FindObjectsOfTypeAll<Hat>();
                foreach (Hat hat in allHats)
                {
                    if (hat != null)
                    {
                        string name = hat.GetName();
                        if (name == hatName || hat.displayName == hatName)
                        {
                            // Пытаемся найти индекс в базе
                            if (HatDatabase.instance != null && HatDatabase.instance.hats != null)
                            {
                                for (int i = 0; i < HatDatabase.instance.hats.Length; i++)
                                {
                                    if (HatDatabase.instance.hats[i] == hat)
                                    {
                                        return i;
                                    }
                                }
                            }
                            return hat.runtimeHatIndex;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка поиска индекса шляпы: {ex.Message}");
            }
            return -1;
        }



        /// <summary>
        /// Выдать шляпу игроку 
        /// </summary>
        private void GiveHatToPlayer(string hatName, Player player)
        {
            if (player == null) return;

            try
            {
                logger.LogInfo($"👒 Попытка выдать шляпу '{hatName}' игроку {GetPlayerName(player)}");

                // Получаем индекс шляпы
                int hatIndex = GetHatIndexByName(hatName);
                if (hatIndex < 0)
                {
                    logger.LogError($"❌ Шляпа '{hatName}' не найдена в базе!");
                    return;
                }

                logger.LogInfo($"Найден индекс шляпы: {hatIndex}");

                // === ШАГ 1: Разблокируем шляпу (добавляем в инвентарь) ===
                MetaProgressionHandler.UnlockHat(hatIndex);
                logger.LogInfo($"✅ Шляпа '{hatName}' разблокирована (индекс: {hatIndex})");

                // === ШАГ 2: Экипируем шляпу (надеваем) ===
                // Используем найденный метод Call_EquipHat
                player.Call_EquipHat(hatIndex);
                logger.LogInfo($"✅ Шляпа '{hatName}' надета на {GetPlayerName(player)}");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка выдачи шляпы: {ex.Message}");
            }
        }

        /// <summary>
        /// Выдать шляпу всем игрокам
        /// </summary>
        private void GiveHatToAll(string hatName)
        {
            try
            {
                int hatIndex = GetHatIndexByName(hatName);
                if (hatIndex < 0)
                {
                    logger.LogError($"❌ Шляпа '{hatName}' не найдена!");
                    return;
                }

                // Разблокируем шляпу для всех
                MetaProgressionHandler.UnlockHat(hatIndex);

                // Надеваем на всех игроков
                if (allPlayers != null)
                {
                    foreach (Player player in allPlayers)
                    {
                        if (player != null && !player.ai)
                        {
                            try
                            {
                                player.Call_EquipHat(hatIndex);
                                logger.LogInfo($"✅ Шляпа '{hatName}' надета на {GetPlayerName(player)}");
                            }
                            catch (Exception ex)
                            {
                                logger.LogError($"Ошибка надевания на {GetPlayerName(player)}: {ex.Message}");
                            }
                        }
                    }
                }

                logger.LogInfo($"👒 Шляпа '{hatName}' выдана ВСЕМ игрокам");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка выдачи шляпы всем: {ex.Message}");
            }
        }

        /// <summary>
        /// Убрать шляпу с игрока
        /// </summary>
        private void RemoveHatFromPlayer(Player player)
        {
            if (player == null) return;

            try
            {
                logger.LogInfo($"🗑️ Попытка снять шляпу с игрока {GetPlayerName(player)}");

                // Используем Call_RemoveHat
                player.Call_RemoveHat();
                logger.LogInfo($"✅ Шляпа снята с игрока {GetPlayerName(player)}");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка снятия шляпы: {ex.Message}");
            }
        }

        /// <summary>
        /// Убрать шляпы со всех игроков
        /// </summary>
        private void RemoveHatsFromAll()
        {
            if (allPlayers == null) return;

            try
            {
                foreach (Player player in allPlayers)
                {
                    if (player != null && !player.ai)
                    {
                        try
                        {
                            player.Call_RemoveHat();
                            logger.LogInfo($"✅ Шляпа снята с {GetPlayerName(player)}");
                        }
                        catch (Exception ex)
                        {
                            logger.LogError($"Ошибка снятия с {GetPlayerName(player)}: {ex.Message}");
                        }
                    }
                }
                logger.LogInfo("🗑️ Шляпы удалены со ВСЕХ игроков");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка: {ex.Message}");
            }
        }


        private void SpawnMonster(string monsterName)
        {
            try
            {
                // Используем реальный метод из MonsterSpawner
                Type spawnerType = typeof(MonsterSpawner);
                if (spawnerType != null)
                {
                    // Метод 1: SpawnMonster(string monster) - спавн перед камерой
                    MethodInfo spawnMethod = spawnerType.GetMethod("SpawnMonster",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                        null, new Type[] { typeof(string) }, null);

                    if (spawnMethod != null)
                    {
                        spawnMethod.Invoke(null, new object[] { monsterName });
                        logger.LogInfo($"Spawned monster: {monsterName} (in front of camera)");
                        return;
                    }

                    // Метод 2: SpawnMonster(string monster, Vector3 position) - спавн в позиции
                    MethodInfo spawnMethodWithPos = spawnerType.GetMethod("SpawnMonster",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                        null, new Type[] { typeof(string), typeof(Vector3) }, null);

                    if (spawnMethodWithPos != null)
                    {
                        // Спавним перед игроком
                        Camera mainCam = Camera.main;
                        if (mainCam != null)
                        {
                            Vector3 spawnPos = mainCam.transform.position + mainCam.transform.forward * 5f;
                            spawnMethodWithPos.Invoke(null, new object[] { monsterName, spawnPos });
                            logger.LogInfo($"Spawned monster: {monsterName} at position");
                            return;
                        }
                    }
                }

                // Если методы не найдены - пробуем через PhotonNetwork напрямую
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 spawnPos = cam.transform.position + cam.transform.forward * 5f;
                    spawnPos.y += 1f;

                    // Проверяем, есть ли префаб с таким именем
                    GameObject prefab = Resources.Load<GameObject>(monsterName);
                    if (prefab != null)
                    {
                        GameObject spawned = PhotonNetwork.Instantiate(monsterName, spawnPos, Quaternion.identity, 0, null);
                        if (spawned != null)
                        {
                            logger.LogInfo($"Spawned monster via Photon: {monsterName}");
                            return;
                        }
                    }
                }

                logger.LogError($"Cannot spawn monster: {monsterName}");
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to spawn monster: {ex.Message}");
            }
        }

        private void SpawnItem(string itemName)
        {
            try
            {
                if (Player.localPlayer == null)
                {
                    logger.LogError("LocalPlayer is null");
                    return;
                }

                // Ищем предмет так же, как в ESP - через ItemInstance
                Item foundItem = null;

                // Сначала ищем через ItemInstance (как в ESP)
                ItemInstance[] allItemInstances = UnityEngine.Object.FindObjectsOfType<ItemInstance>();
                foreach (ItemInstance itemInstance in allItemInstances)
                {
                    if (itemInstance != null && itemInstance.item != null)
                    {
                        string name = itemInstance.item.name;
                        if (name.Contains("(Clone)"))
                        {
                            name = name.Replace("(Clone)", "").Trim();
                        }

                        if (name == itemName)
                        {
                            foundItem = itemInstance.item;
                            break;
                        }
                    }
                }

                // Если не нашли - ищем через Resources
                if (foundItem == null)
                {
                    Item[] allItems = Resources.FindObjectsOfTypeAll<Item>();
                    foreach (Item item in allItems)
                    {
                        if (item != null)
                        {
                            string name = item.name;
                            if (name.Contains("(Clone)"))
                            {
                                name = name.Replace("(Clone)", "").Trim();
                            }

                            if (name == itemName)
                            {
                                foundItem = item;
                                break;
                            }
                        }
                    }
                }

                // Если не нашли - ищем через обычный FindObjectsOfType
                if (foundItem == null)
                {
                    Item[] sceneItems = UnityEngine.Object.FindObjectsOfType<Item>();
                    foreach (Item item in sceneItems)
                    {
                        if (item != null)
                        {
                            string name = item.name;
                            if (name.Contains("(Clone)"))
                            {
                                name = name.Replace("(Clone)", "").Trim();
                            }

                            if (name == itemName)
                            {
                                foundItem = item;
                                break;
                            }
                        }
                    }
                }

                if (foundItem == null)
                {
                    logger.LogError($"Item not found: {itemName}");
                    return;
                }

                // Спавним предмет
                Camera mainCam = Camera.main;
                if (mainCam == null)
                {
                    logger.LogError("Main camera not found");
                    return;
                }

                Vector3 spawnPos = mainCam.transform.position + mainCam.transform.forward * 3f;
                spawnPos.y += 1.5f;

                Player.localPlayer.RequestCreatePickup(foundItem, new ItemInstanceData(Guid.NewGuid()), spawnPos, Quaternion.identity);

                logger.LogInfo($"Spawned item: {itemName}");
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to spawn item: {ex.Message}");
            }
        }







        private string metaCoinsInput = "1000";

        // ==========================================
        // ===== ФУНКЦИЯ ДОБАВЛЕНИЯ МЕТА-МОНЕТ =====
        // ==========================================

        /// <summary>
        /// Добавить мета-монеты
        /// </summary>
        private void AddMetaCoins(int amount)
        {
            try
            {
                var metaHandler = RetrievableSingleton<MetaProgressionHandler>.Instance;
                if (metaHandler != null)
                {
                    // Ищем поле metaCoins через рефлексию
                    var field = typeof(MetaProgressionHandler).GetField("metaCoins",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (field != null)
                    {
                        int currentCoins = (int)field.GetValue(metaHandler);
                        int newCoins = currentCoins + amount;
                        field.SetValue(metaHandler, newCoins);

                        // Вызываем UpdateAndSave
                        var updateMethod = typeof(MetaProgressionHandler).GetMethod("UpdateAndSave",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        if (updateMethod != null)
                        {
                            updateMethod.Invoke(metaHandler, null);
                        }

                        logger.LogInfo($"🪙 Added {amount} Meta Coins (Total: {newCoins})");
                    }
                    else
                    {
                        logger.LogError("metaCoins field not found!");
                    }
                }
                else
                {
                    logger.LogError("MetaProgressionHandler not found!");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to add Meta Coins: {ex.Message}");
            }
        }

        public bool disableRemoveMoney = false;
        public bool disableRemoveMC = false;
        public bool freeShopItems = false;
        // ==========================================
        // ===== MONEY HACKS =====
        // ==========================================

        public void ToggleDisableRemoveMoney()
        {
            MoneyHacks.ToggleDisableRemoveMoney();
        }

        public void ToggleDisableRemoveMC()
        {
            MoneyHacks.ToggleDisableRemoveMC();
        }

        public void ToggleFreeShopItems()
        {
            MoneyHacks.ToggleFreeShopItems();
        }







        // В MainController.cs, в методе RoomWindow
        // ==========================================
        // ===== ROOM WINDOW (ОБНОВЛЕННЫЙ) =====
        // ==========================================

        private void RoomWindow(int windowID)
        {
            // Увеличиваем ширину окна
            RoomMenuRect.width = 750;

            string hostName = GetHostName();
            int playerCount = PhotonNetwork.CurrentRoom?.PlayerCount ?? 0;
            int maxPlayers = PhotonNetwork.CurrentRoom?.MaxPlayers ?? 0;

            GUILayout.BeginHorizontal();

            // =============================================
            // ===== ЛЕВАЯ КОЛОНКА =====
            // =============================================
            GUILayout.BeginVertical(GUILayout.Width(355));

            // === БЛОК 1: LOBBY INFO ===
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("Lobby Info");
            GUILayout.Space(3);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Host: {hostName}", UITheme.Label);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{playerCount}/{maxPlayers}", UITheme.Label);
            GUILayout.EndHorizontal();

            GUILayout.Space(3);
            GUILayout.BeginHorizontal();
            bool isMaster = PhotonNetwork.IsMasterClient;
            if (isMaster)
            {
                GUI.enabled = false;
                GUILayout.Button("You are Host", GUILayout.Height(28));
                GUI.enabled = true;
            }
            else
            {
                if (GUILayout.Button("Take Host", GUILayout.Height(28)))
                {
                    TakeHost();
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(5);

            // === БЛОК 2: GAME CONTROL ===
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("Game Control");
            GUILayout.Space(3);

            bool isGameStarted = SurfaceNetworkHandler.HasStarted;
            if (isGameStarted)
            {
                if (GUILayout.Button("Stop Game", GUILayout.Height(28)))
                {
                    StopGame();
                }
            }
            else
            {
                if (GUILayout.Button("Start Game", GUILayout.Height(28)))
                {
                    StartGame();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(5);

            // === БЛОК 3: MONEY CHANGER ===
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("Money Changer");
            GUILayout.Space(3);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Money:", UITheme.Label, GUILayout.Width(50));
            moneyInput = GUILayout.TextField(moneyInput, GUILayout.Height(25));
            if (GUILayout.Button("Add", GUILayout.Height(25), GUILayout.Width(60)))
            {
                if (int.TryParse(moneyInput, out int moneyAmount))
                {
                    AddMoneyToPlayer(moneyAmount);
                    logger.LogInfo($"Added {moneyAmount} money");
                }
                else
                {
                    logger.LogError("Invalid money input");
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(3);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+100", GUILayout.Height(25))) AddMoneyToPlayer(100);
            if (GUILayout.Button("+1000", GUILayout.Height(25))) AddMoneyToPlayer(1000);
            if (GUILayout.Button("+10000", GUILayout.Height(25))) AddMoneyToPlayer(10000);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(5);

            // === БЛОК 4: META COINS ===
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("Meta Coins");
            GUILayout.Space(3);

            try
            {
                int currentMC = GetCurrentMetaCoins();
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Current: {currentMC} MC", UITheme.Label);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            catch { }

            GUILayout.BeginHorizontal();
            metaCoinsInput = GUILayout.TextField(metaCoinsInput, GUILayout.Height(25));
            if (GUILayout.Button("Add MC", GUILayout.Height(25), GUILayout.Width(60)))
            {
                if (int.TryParse(metaCoinsInput, out int amount))
                {
                    AddMetaCoins(amount);
                }
                else
                {
                    logger.LogError("Invalid Meta Coins input");
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(3);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+100", GUILayout.Height(25))) AddMetaCoins(100);
            if (GUILayout.Button("+1000", GUILayout.Height(25))) AddMetaCoins(1000);
            if (GUILayout.Button("+10000", GUILayout.Height(25))) AddMetaCoins(10000);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.EndVertical(); // Конец левой колонки

            // =============================================
            // ===== ПРАВАЯ КОЛОНКА =====
            // =============================================
            GUILayout.BeginVertical(GUILayout.Width(355));

            // === БЛОК 5: MONEY HACKS ===
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("Money Hacks");
            GUILayout.Space(3);

            GUILayout.BeginHorizontal();
            disableRemoveMoney = UITheme.DrawToggleButton("No Money Lose", disableRemoveMoney, 25f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            disableRemoveMC = UITheme.DrawToggleButton("No MC Lose", disableRemoveMC, 25f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            freeShopItems = UITheme.DrawToggleButton("Free Shop", freeShopItems, 25f);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(5);

            // === БЛОК 6: TIME OF DAY ===
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("Time of Day");
            GUILayout.Space(3);

            try
            {
                EveningToggler toggler = UnityEngine.Object.FindObjectOfType<EveningToggler>();
                if (toggler != null)
                {
                    string currentTime = "Unknown";
                    if (toggler.day != null && toggler.day.activeSelf)
                        currentTime = "Morning";
                    else if (toggler.evening != null && toggler.evening.activeSelf)
                        currentTime = "Evening";

                    GUILayout.Label($"Current: {currentTime}", UITheme.Label);
                }
            }
            catch { }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Morning", GUILayout.Height(28))) SetTimeOfDay("Morning");
            if (GUILayout.Button("Evening", GUILayout.Height(28))) SetTimeOfDay("Evening");
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(5);

            // === БЛОК 7: DAYS MANAGER ===
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("Days Manager");
            GUILayout.Space(3);

            GUILayout.Label($"Current: {DayController.GetStatusText()}", UITheme.Label);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-1", GUILayout.Height(25), GUILayout.Width(40))) DayController.AddDaysPerQuota(-1);
            if (GUILayout.Button("+1", GUILayout.Height(25), GUILayout.Width(40))) DayController.AddDaysPerQuota(1);
            if (GUILayout.Button("+5", GUILayout.Height(25), GUILayout.Width(40))) DayController.AddDaysPerQuota(5);
            if (GUILayout.Button("Reset", GUILayout.Height(25), GUILayout.Width(60)))
            {
                var stats = SurfaceNetworkHandler.RoomStats;
                if (stats != null)
                {
                    var prop = typeof(RoomStatsHolder).GetProperty("DaysPerQutoa",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (prop != null)
                    {
                        prop.SetValue(stats, 3, null);
                        logger.LogInfo("Days reset to 3");
                    }
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(5);

            // === БЛОК 8: SELECT LEVEL ===
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("Select Level");
            GUILayout.Space(3);

            GUILayout.BeginHorizontal();

            for (int i = 0; i < levelNames.Length; i++)
            {
                bool isSelected = (selectedLevel == i);
                GUI.backgroundColor = isSelected ? UITheme.Accent : Color.gray;

                if (GUILayout.Button(levelNames[i], GUILayout.Height(28)))
                {
                    selectedLevel = i;
                    SetLevel(i);
                    logger.LogInfo($"Выбран уровень: {levelSceneNames[i]}");
                }

                GUI.backgroundColor = Color.gray;
            }

            GUILayout.EndHorizontal();

            string currentLevel = GetCurrentLevelName();
            GUILayout.Label($"Current: {currentLevel}", UITheme.Label);

            GUILayout.EndVertical();

            GUILayout.Space(5);

            // === БЛОК 9: TASK ===
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("Task views");
            GUILayout.Space(3);

            if (GUILayout.Button("Complete Quest", GUILayout.Height(28)))
            {
                ViewsController.CompleteQuest();
            }

            GUILayout.EndVertical();

            GUILayout.EndVertical(); // Конец правой колонки

            GUILayout.EndHorizontal();

            // =============================================
            // ===== НИЖНИЙ БЛОК: DIVING BELL CONTROL =====
            // =============================================
            GUILayout.Space(5);
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("Diving Bell Control");
            GUILayout.Space(3);

            GUILayout.BeginHorizontal();
            GUILayout.Label(DivingBellController.GetBellStatus(), UITheme.Label);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"Door: {DivingBellController.GetDoorStatus()}", UITheme.Label);
            GUILayout.EndHorizontal();

            GUILayout.Space(3);
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Press Button", GUILayout.Height(28)))
            {
                DivingBellController.PressButton();
            }

            if (GUILayout.Button("Teleport", GUILayout.Height(28)))
            {
                TeleportSelfToDome();
            }

            if (DivingBellController.IsDoorOpen())
            {
                if (GUILayout.Button("Close", GUILayout.Height(28))) DivingBellController.CloseDoor();
            }
            else
            {
                if (GUILayout.Button("Open", GUILayout.Height(28))) DivingBellController.OpenDoor();
            }

            if (DivingBellController.IsDoorLocked())
            {
                if (GUILayout.Button("Unlock", GUILayout.Height(28))) DivingBellController.UnlockDoor();
            }
            else
            {
                if (GUILayout.Button("Lock", GUILayout.Height(28))) DivingBellController.LockDoor();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUI.DragWindow();
        }


        // ==========================================
        // ===== УПРАВЛЕНИЕ ВРЕМЕНЕМ (Функция #1) =====
        // ==========================================

        /// <summary>
        /// Сменить время суток
        /// </summary>
        // ==========================================
        // ===== УПРАВЛЕНИЕ ВРЕМЕНЕМ (Функция #1) =====
        // ==========================================

        /// <summary>
        /// Сменить время суток (РАБОЧАЯ ВЕРСИЯ)
        /// </summary>
        private void SetTimeOfDay(string time)
        {
            try
            {
                logger.LogInfo($"🌅 Попытка смены времени на: {time}");

                // Находим все EveningToggler в сцене (ПРЯМОЙ ВЫЗОВ)
                EveningToggler[] togglers = UnityEngine.Object.FindObjectsOfType<EveningToggler>();

                if (togglers == null || togglers.Length == 0)
                {
                    logger.LogError("❌ EveningToggler не найден в сцене!");
                    return;
                }

                logger.LogInfo($"Найдено EveningToggler: {togglers.Length}");

                // Преобразуем строку в TimeOfDay
                TimeOfDay targetTime;
                switch (time.ToLower())
                {
                    case "morning":
                        targetTime = TimeOfDay.Morning;
                        break;
                    case "evening":
                        targetTime = TimeOfDay.Evening;
                        break;
                    default:
                        logger.LogError($"❌ Неизвестное время: {time}. Доступно: Morning, Evening");
                        return;
                }

                // Вызываем DayTimeChanged для каждого toggler
                foreach (EveningToggler toggler in togglers)
                {
                    if (toggler != null)
                    {
                        toggler.DayTimeChanged(targetTime);
                        logger.LogInfo($"✅ DayTimeChanged вызван для {toggler.name}");
                    }
                }

                logger.LogInfo($"🌅 Время успешно изменено на: {time}");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка смены времени: {ex.Message}");
                logger.LogError(ex.StackTrace);
            }
        }

        private int GetCurrentMetaCoins()
        {
            try
            {
                var metaHandler = RetrievableSingleton<MetaProgressionHandler>.Instance;
                if (metaHandler != null)
                {
                    // Ищем поле metaCoins через рефлексию
                    var field = typeof(MetaProgressionHandler).GetField("metaCoins",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (field != null)
                    {
                        return (int)field.GetValue(metaHandler);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to get Meta Coins: {ex.Message}");
            }
            return 0;
        }



        private void SetMoneyToPlayer(int money)
        {
            try
            {
                var stats = SurfaceNetworkHandler.RoomStats;
                if (stats != null)
                {
                    // Используем рефлексию для установки Money
                    var moneyField = typeof(RoomStatsHolder).GetField("<Money>k__BackingField",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (moneyField != null)
                    {
                        moneyField.SetValue(stats, money);
                        logger.LogInfo($"Money set to {money}");

                        // Вызываем OnStatsUpdated для обновления UI
                        var onStatsUpdated = typeof(RoomStatsHolder).GetMethod("OnStatsUpdated",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        if (onStatsUpdated != null)
                        {
                            onStatsUpdated.Invoke(stats, null);
                        }
                    }
                    else
                    {
                        // Альтернативный способ - ищем поле money
                        var field = typeof(RoomStatsHolder).GetField("_Money",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                        if (field != null)
                        {
                            field.SetValue(stats, money);
                            logger.LogInfo($"Money set to {money}");

                            var onStatsUpdated = typeof(RoomStatsHolder).GetMethod("OnStatsUpdated",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            if (onStatsUpdated != null)
                            {
                                onStatsUpdated.Invoke(stats, null);
                            }
                        }
                        else
                        {
                            logger.LogError("Money field not found!");
                        }
                    }
                }
                else
                {
                    logger.LogError("RoomStats is null!");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to set money: {ex.Message}");
            }
        }
        private void AddMoneyToPlayer(int money)
        {
            SurfaceNetworkHandler.RoomStats.AddMoney(money);
        }




        public static void TakeHost()
        {
            try
            {
                if (!PhotonNetwork.InRoom)
                {
                    MainController.logger.LogError("Вы не в комнате!");
                    return;
                }

                if (PhotonNetwork.IsMasterClient)
                {
                    MainController.logger.LogInfo("Вы уже хост!");
                    return;
                }

                MainController.logger.LogInfo("Пытаемся стать хостом...");

                // ========================================
                // СПОСОБ 1: Стандартный SetMasterClient
                // ========================================
                try
                {
                    MainController.logger.LogInfo("[1] Пробуем PhotonNetwork.SetMasterClient...");
                    PhotonNetwork.SetMasterClient(PhotonNetwork.LocalPlayer);
                    System.Threading.Thread.Sleep(300);

                    if (PhotonNetwork.IsMasterClient)
                    {
                        MainController.logger.LogInfo("Стали хостом через SetMasterClient!");
                        return;
                    }
                }
                catch (Exception ex)
                {
                    MainController.logger.LogWarning($"Способ 1 не сработал: {ex.Message}");
                }

                // ========================================
                // СПОСОБ 2: Room.SetMasterClient через рефлексию
                // ========================================
                try
                {
                    MainController.logger.LogInfo("[2] Пробуем Room.SetMasterClient через рефлексию...");
                    var room = PhotonNetwork.CurrentRoom;
                    if (room != null)
                    {
                        var method = room.GetType().GetMethod("SetMasterClient",
                            BindingFlags.Public | BindingFlags.Instance);

                        if (method != null)
                        {
                            method.Invoke(room, new object[] { PhotonNetwork.LocalPlayer });
                            System.Threading.Thread.Sleep(300);

                            if (PhotonNetwork.IsMasterClient)
                            {
                                MainController.logger.LogInfo("Стали хостом через Room.SetMasterClient!");
                                return;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MainController.logger.LogWarning($"Способ 2 не сработал: {ex.Message}");
                }

                // ========================================
                // СПОСОБ 3: Прямая отправка свойства 248
                // ========================================
                try
                {
                    MainController.logger.LogInfo("[3] Пробуем OpSetPropertiesOfRoom со свойством 248...");
                    var room = PhotonNetwork.CurrentRoom;
                    if (room != null)
                    {
                        var clientField = room.GetType().GetField("LoadBalancingClient",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                        if (clientField != null)
                        {
                            var client = clientField.GetValue(room);
                            if (client != null)
                            {
                                var gameProperties = new ExitGames.Client.Photon.Hashtable();
                                gameProperties[248] = PhotonNetwork.LocalPlayer.ActorNumber;

                                var expectedProperties = new ExitGames.Client.Photon.Hashtable();
                                expectedProperties[248] = room.MasterClientId;

                                var method = client.GetType().GetMethod("OpSetPropertiesOfRoom",
                                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                                    null, new Type[] { typeof(ExitGames.Client.Photon.Hashtable),
                                              typeof(ExitGames.Client.Photon.Hashtable),
                                              typeof(WebFlags) }, null);

                                if (method != null)
                                {
                                    method.Invoke(client, new object[] { gameProperties, expectedProperties, null });
                                    System.Threading.Thread.Sleep(300);

                                    if (PhotonNetwork.IsMasterClient)
                                    {
                                        MainController.logger.LogInfo("Стали хостом через OpSetPropertiesOfRoom!");
                                        return;
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MainController.logger.LogWarning($"Способ 3 не сработал: {ex.Message}");
                }

                // ========================================
                // СПОСОБ 4: Принудительная смена через masterClientId
                // ========================================
                try
                {
                    MainController.logger.LogInfo("[4] Пробуем принудительную смену masterClientId...");
                    var room = PhotonNetwork.CurrentRoom;
                    if (room != null)
                    {
                        var field = room.GetType().GetField("masterClientId",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                        if (field != null)
                        {
                            int oldMasterId = (int)field.GetValue(room);
                            int newMasterId = PhotonNetwork.LocalPlayer.ActorNumber;

                            field.SetValue(room, newMasterId);
                            MainController.logger.LogInfo($"   masterClientId изменён с {oldMasterId} на {newMasterId}");

                            // Обновляем локальный кэш PhotonNetwork
                            var isMasterField = typeof(PhotonNetwork).GetField("m_IsMasterClient",
                                BindingFlags.NonPublic | BindingFlags.Static);

                            if (isMasterField != null)
                            {
                                isMasterField.SetValue(null, true);
                            }

                            // Обновляем IsMasterClient у игрока
                            var playersField = room.GetType().GetField("players",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                            if (playersField != null)
                            {
                                var players = playersField.GetValue(room) as Dictionary<int, Player>;
                                if (players != null)
                                {
                                    // Снимаем флаг у старого мастера
                                    if (players.ContainsKey(oldMasterId))
                                    {
                                        var oldMaster = players[oldMasterId];
                                        var isMasterClientField = typeof(Player).GetField("IsMasterClient",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                                        if (isMasterClientField != null)
                                        {
                                            isMasterClientField.SetValue(oldMaster, false);
                                        }
                                    }

                                    // Ставим флаг новому мастеру
                                    if (players.ContainsKey(newMasterId))
                                    {
                                        var newMaster = players[newMasterId];
                                        var isMasterClientField = typeof(Player).GetField("IsMasterClient",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                                        if (isMasterClientField != null)
                                        {
                                            isMasterClientField.SetValue(newMaster, true);
                                        }
                                    }
                                }
                            }

                            MainController.logger.LogInfo("Стали хостом принудительно через рефлексию!");
                            return;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MainController.logger.LogWarning($"Способ 4 не сработал: {ex.Message}");
                }

                // ========================================
                // СПОСОБ 5: Через RPC (если есть)
                // ========================================
                try
                {
                    MainController.logger.LogInfo("[5] Пробуем найти RPC для смены хоста...");
                    PhotonView view = UnityEngine.Object.FindObjectOfType<PhotonView>();
                    if (view != null)
                    {
                        var methods = view.GetType().GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        foreach (var method in methods)
                        {
                            var rpcAttr = method.GetCustomAttribute<Photon.Pun.PunRPC>();
                            if (rpcAttr != null)
                            {
                                string name = method.Name;
                                if (name.Contains("Master") || name.Contains("Host") ||
                                    name.Contains("Transfer") || name.Contains("SetMaster"))
                                {
                                    MainController.logger.LogInfo($"   Найден RPC: {name}, пробуем вызвать...");
                                    try
                                    {
                                        method.Invoke(view, new object[] { PhotonNetwork.LocalPlayer.ActorNumber });
                                        System.Threading.Thread.Sleep(300);

                                        if (PhotonNetwork.IsMasterClient)
                                        {
                                            MainController.logger.LogInfo($"Стали хостом через RPC: {name}!");
                                            return;
                                        }
                                    }
                                    catch { }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MainController.logger.LogWarning($"Способ 5 не сработал: {ex.Message}");
                }

                // ========================================
                // СПОСОБ 6: Форсированный захват через LoadBalancingClient
                // ========================================
                try
                {
                    MainController.logger.LogInfo("Пробуем OpSetMasterClient через LoadBalancingClient...");

                    var clientField = typeof(PhotonNetwork).GetField("client",
                        BindingFlags.NonPublic | BindingFlags.Static);

                    if (clientField != null)
                    {
                        var client = clientField.GetValue(null);
                        if (client != null)
                        {
                            var method = client.GetType().GetMethod("OpSetMasterClient",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                                null, new Type[] { typeof(int) }, null);

                            if (method != null)
                            {
                                method.Invoke(client, new object[] { PhotonNetwork.LocalPlayer.ActorNumber });
                                System.Threading.Thread.Sleep(300);

                                if (PhotonNetwork.IsMasterClient)
                                {
                                    MainController.logger.LogInfo("Стали хостом через OpSetMasterClient!");
                                    return;
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MainController.logger.LogWarning($"Способ 6 не сработал: {ex.Message}");
                }

                // ========================================
                // ВСЁ ПРОВАЛИЛОСЬ
                // ========================================
                MainController.logger.LogError("НЕ УДАЛОСЬ СТАТЬ ХОСТОМ НИ ОДНИМ СПОСОБОМ!");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"КРИТИЧЕСКАЯ ОШИБКА: {ex.Message}");
                MainController.logger.LogError(ex.StackTrace);
            }
        }

        /// <summary>
        /// Переключить радугу для выбранного игрока
        /// </summary>
        public void ToggleRainbowForPlayer(Player player)
        {
            if (player == null) return;

            bool currentState = RainbowFace.IsPlayerRainbowEnabled(player);
            VisorController.SetRainbowForPlayer(player, !currentState, rainbowSpeed);
        }

        /// <summary>
        /// Обновить скорость радуги
        /// </summary>
        public void UpdateRainbowSpeed(float newSpeed)
        {
            rainbowSpeed = Mathf.Clamp(newSpeed, 0.01f, 1f);
            RainbowFace.Speed = rainbowSpeed;
            logger.LogInfo($"🌈 Скорость радуги: {rainbowSpeed:F2}");
        }
        private void CloseAllMenusForce()
        {
            MenuOpen = false;
            ShowEspMenu = false;
            ShowSelfMenu = false;
            ShowPlayersMenu = false;
            ShowVisorMenu = false;
            ShowSpawnMenu = false;
            ShowRoomMenu = false;
            ShowGameMenu = false;
            ShowAggroMenu = false; // ← ДОБАВИТЬ
            ShowTrollMenu = false;

            // Дополнительно - сбрасываем фокус с окон
            GUI.FocusControl(null);

            logger.LogInfo("🔒 Все меню принудительно закрыты");
        }



        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Insert))
            {
                if (MenuOpen)
                {
                    savedEspState = ShowEspMenu;
                    savedSelfState = ShowSelfMenu;
                    savedPlayersState = ShowPlayersMenu;
                    savedVisorState = ShowVisorMenu;
                    savedSpawnState = ShowSpawnMenu;
                    savedRoomState = ShowRoomMenu;
                    savedGameState = ShowGameMenu;
                    savedTrollState = ShowTrollMenu;
                    savedAggroState = ShowAggroMenu; // ← ДОБАВИТЬ

                    CloseAllMenusForce();
                }
                else
                {
                    MenuOpen = true;
                    ShowEspMenu = savedEspState;
                    ShowSelfMenu = savedSelfState;
                    ShowPlayersMenu = savedPlayersState;
                    ShowVisorMenu = savedVisorState;
                    ShowSpawnMenu = savedSpawnState;
                    ShowRoomMenu = savedRoomState;
                    ShowTrollMenu = savedTrollState; 
                    ShowGameMenu = savedGameState;
                    ShowAggroMenu = savedAggroState; // ← ДОБАВИТЬ

                    logger.LogInfo($"🔓 Меню открыты. GameMenu: {ShowGameMenu}");
                }
            }

            if (rainbowFaceAll || allPlayers?.Any(p => RainbowFace.IsPlayerRainbowEnabled(p)) == true)
            {
                RainbowFace.Update();
            }

            if (noClipEnabled)
            {
                NoClipController.Update();
            }

            // Горячие клавиши для NoClip
            if (Input.GetKeyDown(KeyCode.F2))
            {
                ToggleNoClip();
            }

            // Увеличение/уменьшение скорости NoClip
            if (noClipEnabled)
            {
                if (Input.GetKeyDown(KeyCode.PageUp))
                {
                    UpdateNoClipSpeed(noClipSpeed + 2f);
                }
                if (Input.GetKeyDown(KeyCode.PageDown))
                {
                    UpdateNoClipSpeed(noClipSpeed - 2f);
                }

            }
            UpdateSelfModules();

            if (infBattery)
            {
                UpdateBattery();
            }

            if (aggroForceActive && selectedAggroTarget != null)
            {
                aggroUpdateCooldown += Time.deltaTime;

                // Обновляем агрессию каждые 0.5 секунд
                if (aggroUpdateCooldown >= 0.5f)
                {
                    aggroUpdateCooldown = 0f;
                    UpdateAggroTarget(selectedAggroTarget);
                }
            }

            ESPRenderer.Update();

            playersUpdateTime += Time.deltaTime;
            if (playersUpdateTime >= playersUpdateInterval)
            {
                allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();
                playersUpdateTime = 0f;
            }
            SyncESPSettings();

            foreach (var kvp in godmodePlayers)
            {
                Player player = kvp.Key;
                if (player == null) continue;
                if (!kvp.Value) continue; // Godmode выключен

                if (player.data == null) continue;

                // Если здоровье изменилось - возвращаем замороженное значение
                if (frozenHealth.ContainsKey(player))
                {
                    float frozenValue = frozenHealth[player];
                    if (player.data.health != frozenValue)
                    {
                        player.data.health = frozenValue;
                    }
                }
                else
                {
                    // Если нет замороженного значения - создаем
                    frozenHealth[player] = player.data.health;
                }
            }

        }
        /// <summary>
        /// Постоянное обновление цели агрессии
        /// </summary>
        private void UpdateAggroTarget(Player targetPlayer)
        {
            if (targetPlayer == null) return;

            try
            {
                Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
                int count = 0;

                foreach (Player monster in players)
                {
                    if (monster != null && monster.ai)
                    {
                        try
                        {
                            MonsterSyncer syncer = monster.GetComponent<MonsterSyncer>();
                            if (syncer != null)
                            {
                                FieldInfo botField = typeof(MonsterSyncer).GetField("bot",
                                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                if (botField != null)
                                {
                                    Bot bot = botField.GetValue(syncer) as Bot;
                                    if (bot != null)
                                    {
                                        // Обновляем позицию цели
                                        FieldInfo targetPosField = typeof(MonsterSyncer).GetField("targetPos",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                        if (targetPosField != null)
                                        {
                                            targetPosField.SetValue(syncer, targetPlayer.transform.position);
                                        }

                                        // Обновляем syncData.targetPlayerId
                                        FieldInfo syncDataField = typeof(Bot).GetField("syncData",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                        if (syncDataField != null)
                                        {
                                            object syncData = syncDataField.GetValue(bot);
                                            if (syncData != null)
                                            {
                                                FieldInfo targetPlayerIdField = syncData.GetType().GetField("targetPlayerId",
                                                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                                if (targetPlayerIdField != null)
                                                {
                                                    targetPlayerIdField.SetValue(syncData, targetPlayer.refs.view.ViewID);
                                                }
                                            }
                                        }

                                        // Обновляем позицию в Bot
                                        FieldInfo targetPositionField = typeof(Bot).GetField("targetPosition",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                        if (targetPositionField != null && targetPositionField.FieldType == typeof(Vector3))
                                        {
                                            targetPositionField.SetValue(bot, targetPlayer.transform.position);
                                        }

                                        // Включаем агрессию (если выключилась)
                                        FieldInfo aggroField = typeof(Bot).GetField("aggro",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                        if (aggroField != null)
                                        {
                                            bool currentAggro = (bool)aggroField.GetValue(bot);
                                            if (!currentAggro)
                                            {
                                                aggroField.SetValue(bot, true);
                                            }
                                        }

                                        count++;
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            // Не спамим ошибки
                        }
                    }
                }
            }
            catch { }
        }
        private void UpdateSelfModules()
        {
            if (Player.localPlayer == null) return;

            if (infHealth)
            {
                Player.localPlayer.data.health = 100f;
            }

            if (infStamina)
            {
                Player.localPlayer.data.currentStamina = 100f;
            }

            if (infOxy)
            {
                Player.localPlayer.data.remainingOxygen = 500f;
            }

            if (infJump)
            {
                Player.localPlayer.data.sinceGrounded = 0.4f;
                Player.localPlayer.data.sinceJump = 0.7f;
            }

            PlayerController[] playerControllers = UnityEngine.Object.FindObjectsOfType<PlayerController>();
            foreach (PlayerController controller in playerControllers)
            {
                if (controller != null)
                {
                    controller.sprintMultiplier = speedMultiplier;
                }
            }
        }

        private void UpdateBattery()
        {
            timeSinceLastUpdate += Time.deltaTime;
            if (timeSinceLastUpdate >= updateInterval)
            {
                flashlights = UnityEngine.Object.FindObjectsOfType<Flashlight>().ToList();
                defibs = UnityEngine.Object.FindObjectsOfType<Defib>().ToList();
                shockSticks = UnityEngine.Object.FindObjectsOfType<ShockStick>().ToList();
                rescueHooks = UnityEngine.Object.FindObjectsOfType<RescueHook>().ToList();
                flares = UnityEngine.Object.FindObjectsOfType<Flare>().ToList();
                timeSinceLastUpdate = 0f;
            }

            timeSinceLastUpdate2 += Time.deltaTime;
            if (timeSinceLastUpdate2 >= updateInterval3)
            {
                videoCameras = UnityEngine.Object.FindObjectsOfType<VideoCamera>().ToList();
                timeSinceLastUpdate2 = 0f;
            }

            RunBattery();
            RunVideoCameraTime();
            RunFlareLifeTime();
        }

        private static FieldInfo videoRecorderInfoField;
        private static FieldInfo videoTimeLeftField;

        private void RunVideoCameraTime()
        {
            if (videoCameras == null) return;

            foreach (VideoCamera videoCamera in videoCameras)
            {
                if (videoCamera == null) continue;

                if (videoRecorderInfoField == null)
                {
                    videoRecorderInfoField = videoCamera.GetType().GetField("m_recorderInfoEntry", BindingFlags.Instance | BindingFlags.NonPublic);
                }
                if (videoRecorderInfoField == null) continue;

                object value = videoRecorderInfoField.GetValue(videoCamera);
                if (value == null) continue;

                if (videoTimeLeftField == null)
                {
                    videoTimeLeftField = value.GetType().GetField("timeLeft", BindingFlags.Instance | BindingFlags.Public);
                }
                if (videoTimeLeftField == null) continue;

                try
                {
                    videoTimeLeftField.SetValue(value, 100f);
                }
                catch (Exception) { }
            }
        }

        private void RunBattery()
        {
            RunBatteryForType<Flashlight>(flashlights, typeof(Flashlight));
            RunBatteryForType<Defib>(defibs, typeof(Defib));
            RunBatteryForType<ShockStick>(shockSticks, typeof(ShockStick));
            RunBatteryForType<RescueHook>(rescueHooks, typeof(RescueHook));
        }

        private static readonly Dictionary<Type, FieldInfo> batteryFieldCache = new Dictionary<Type, FieldInfo>();

        private void RunBatteryForType<T>(List<T> objects, Type type)
        {
            if (objects == null) return;

            if (!batteryFieldCache.TryGetValue(type, out FieldInfo field))
            {
                field = type.GetField("m_batteryEntry", BindingFlags.Instance | BindingFlags.NonPublic);
                batteryFieldCache[type] = field;
            }
            if (field == null) return;

            foreach (T obj in objects)
            {
                if (obj == null) continue;

                BatteryEntry batteryEntry = (BatteryEntry)field.GetValue(obj);
                if (batteryEntry != null)
                {
                    batteryEntry.AddCharge(100f);
                }
            }
        }
        private string metaInput = "100";
        private static readonly FieldInfo flareLifeTimeField =
            typeof(Flare).GetField("m_lifeTimeEntry", BindingFlags.Instance | BindingFlags.NonPublic);

        private void RunFlareLifeTime()
        {
            if (flares == null || flareLifeTimeField == null) return;

            foreach (Flare obj in flares)
            {
                if (obj == null) continue;

                LifeTimeEntry lifeTimeEntry = (LifeTimeEntry)flareLifeTimeField.GetValue(obj);
                if (lifeTimeEntry != null)
                {
                    lifeTimeEntry.AddLifeTime(100f);
                }
            }
        }
    }
}