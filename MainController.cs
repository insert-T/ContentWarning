using BepInEx.Logging;
using Content.Manager;
using DefaultNamespace;
using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ContentWarning
{

    public class MainController : MonoBehaviour
    {
        public static ManualLogSource logger = BepInEx.Logging.Logger.CreateLogSource("INSERT.CC");

        public bool MenuOpen;
        public Rect MenuRect = new Rect(400, 200, 200, 260);

        // Toggle состояния для дополнительных меню
        public bool ShowEspMenu;
        public Rect EspMenuRect = new Rect(605, 200, 250, 250);


        public bool ShowSelfMenu;
        public Rect SelfMenuRect = new Rect(810, 200, 250, 350);

        public bool ShowPlayersMenu;
        public Rect PlayersMenuRect = new Rect(1015, 200, 350, 500);

        public bool ShowSpawnMenu;
        public Rect SpawnMenuRect = new Rect(1220, 200, 200, 150);

        public bool ShowRoomMenu;
        public Rect RoomMenuRect = new Rect(1425, 200, 350, 650); // Было 200, 200


        private bool showSceneInfo = true;
        private Rect sceneInfoRect = new Rect(10, 10, 260, 200);

        // Сохраненные состояния для восстановления
        private bool savedEspState;
        private bool savedSelfState;
        private bool savedPlayersState;
        private bool savedSpawnState;
        private bool savedRoomState;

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


        // Показывать ли меню визора
        public bool ShowVisorMenu;
        public Rect VisorMenuRect = new Rect(400, 300, 350, 300);

        // Сохраненные состояния для восстановления
        private bool savedVisorState;

        // Ввод текста для визора
        private string visorInputText = "";
        private string selectedVisorPlayerName = "";
        private Player selectedVisorPlayer = null;
        private Vector2 visorScrollPos = Vector2.zero;
        private float visorUpdateTimer = 0f;
        private string[] visorPresets = new string[] { "X", ":)", ":D", "O_o", "|-(", "<3", "K", "O.o" };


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

        private void OnGUI()
        {

            if (showSceneInfo)
            {
                SceneInfo.Update();

                string sceneType = SceneInfo.GetSceneType();
                string sceneName = SceneInfo.GetSceneName();
                int buildIndex = SceneInfo.GetSceneBuildIndex();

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

                GUI.color = Color.white;
            }
            // Главное меню
            if (MenuOpen)
            {
                MenuRect = GUILayout.Window(1, MenuRect, MainWindow, "Insightware | INSERT");
            }

            // Дополнительные меню
            if (ShowEspMenu)
            {
                EspMenuRect = GUILayout.Window(2, EspMenuRect, EspWindow, "ESP");
            }
            if (ShowSelfMenu)
            {
                SelfMenuRect = GUILayout.Window(3, SelfMenuRect, SelfWindow, "Self");
            }
            if (ShowPlayersMenu)
            {
                PlayersMenuRect = GUILayout.Window(4, PlayersMenuRect, PlayersWindow, "Players");
            }
            if (ShowVisorMenu)
            {
                VisorMenuRect = GUILayout.Window(7, VisorMenuRect, VisorWindow, "Visor Control"); // НОВОЕ
            }
            if (ShowSpawnMenu)
            {
                SpawnMenuRect = GUILayout.Window(5, SpawnMenuRect, SpawnWindow, "Spawn");
            }
            if (ShowRoomMenu)
            {
                RoomMenuRect = GUILayout.Window(6, RoomMenuRect, RoomWindow, "Room");
            }

            // Рендерим ESP
            if (espPlayers || espMonsters || espItems || espTriggers || espAggro)
            {
                ESPRenderer.Render(espPlayers, espMonsters, espItems, espTriggers, espAggro);
            }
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
                    string playerName = GetPlayerName(player);
                    bool isLocal = player == Player.localPlayer;

                    GUILayout.BeginHorizontal();

                    GUI.backgroundColor = isSelected ? new Color(0.2f, 0.5f, 0.2f) : Color.gray;

                    string buttonText = isLocal ? $"{playerName} (YOU)" : playerName;
                    if (GUILayout.Button(buttonText, GUILayout.Height(25), GUILayout.Width(200)))
                    {
                        selectedVisorPlayer = player;
                        selectedVisorPlayerName = playerName;
                        logger.LogInfo($"Selected visor player: {playerName}");
                    }

                    GUI.backgroundColor = Color.gray;

                    // Показываем текущий текст визора
                    string currentText = VisorController.GetVisorText(player);
                    GUI.color = Color.cyan;
                    GUILayout.Label($"📝 {currentText}", GUILayout.Width(80));
                    GUI.color = Color.white;

                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.Label("No players found");
            }

            GUILayout.EndScrollView();

            GUILayout.Space(10);

            // ===== СРЕДНЯЯ ЧАСТЬ: УПРАВЛЕНИЕ ВИЗОРОМ =====
            if (selectedVisorPlayer != null)
            {
                // Имя выбранного игрока
                GUI.color = Color.green;
                GUILayout.Label($"Selected: {selectedVisorPlayerName}", GUILayout.Height(22));
                GUI.color = Color.white;

                GUILayout.Space(5);

                // ===== ВВОД ТЕКСТА =====
                GUILayout.Label("Enter text (max 3 chars):", GUILayout.Height(20));

                GUILayout.BeginHorizontal();

                visorInputText = GUILayout.TextField(visorInputText, GUILayout.Height(30), GUILayout.Width(150));

                if (GUILayout.Button("Apply", GUILayout.Height(30), GUILayout.Width(70)))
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

                // ===== БЫСТРЫЕ ПРЕСЕТЫ =====
                GUILayout.Label("Presets:", GUILayout.Height(20));

                GUILayout.BeginHorizontal();

                foreach (string preset in visorPresets)
                {
                    if (GUILayout.Button(preset, GUILayout.Height(25), GUILayout.Width(45)))
                    {
                        VisorController.SetVisorText(selectedVisorPlayer, preset);
                        visorInputText = preset;
                        logger.LogInfo($"Set visor text to '{preset}' for {selectedVisorPlayerName}");
                    }
                }

                GUILayout.EndHorizontal();

                GUILayout.Space(10);

                // ===== ДОПОЛНИТЕЛЬНЫЕ НАСТРОЙКИ =====
                GUILayout.Label("--- Settings ---", GUILayout.Height(20));

                GUILayout.BeginHorizontal();

                // Случайный текст
                if (GUILayout.Button("🎲 Random", GUILayout.Height(25)))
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

                // Очистить (установить пустую строку)
                if (GUILayout.Button("Empty", GUILayout.Height(25)))
                {
                    VisorController.SetVisorText(selectedVisorPlayer, "");
                    visorInputText = "";
                    logger.LogInfo($"Cleared visor for {selectedVisorPlayerName}");
                }

                GUILayout.EndHorizontal();

                GUILayout.Space(10);

                // ===== ПРИМЕНЕНИЕ КО ВСЕМ ИГРОКАМ =====
                GUILayout.Label("--- Apply to All ---", GUILayout.Height(20));

                GUILayout.BeginHorizontal();

                if (GUILayout.Button("📢 Apply to All", GUILayout.Height(25)))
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
            ShowEspMenu = GUILayout.Toggle(ShowEspMenu, " ESP", GUILayout.Height(30));
            ShowSelfMenu = GUILayout.Toggle(ShowSelfMenu, " Self", GUILayout.Height(30));
            ShowPlayersMenu = GUILayout.Toggle(ShowPlayersMenu, " Players", GUILayout.Height(30));
            ShowVisorMenu = GUILayout.Toggle(ShowVisorMenu, " Visor changer", GUILayout.Height(30));
            ShowSpawnMenu = GUILayout.Toggle(ShowSpawnMenu, " Spawn", GUILayout.Height(30));
            ShowRoomMenu = GUILayout.Toggle(ShowRoomMenu, " Room", GUILayout.Height(30));

            GUI.DragWindow();
        }

        private void EspWindow(int windowID)
        {
            espPlayers = GUILayout.Toggle(espPlayers, " Players ESP", GUILayout.Height(30));
            espMonsters = GUILayout.Toggle(espMonsters, " Monsters ESP", GUILayout.Height(30));
            espItems = GUILayout.Toggle(espItems, " Items ESP", GUILayout.Height(30));
            espTriggers = GUILayout.Toggle(espTriggers, " Triggers ESP", GUILayout.Height(30));
            GUILayout.Space(5);
            if (espMonsters)
            {

                GUI.color = new Color(1f, 0.5f, 0f);
                espAggro = GUILayout.Toggle(espAggro, "Aggro Info", GUILayout.Height(30));
                GUI.color = Color.white;
            }

            GUI.DragWindow();
        }

        private void SelfWindow(int windowID)
        {
            infHealth = GUILayout.Toggle(infHealth, " Infinite Health", GUILayout.Height(30));
            infStamina = GUILayout.Toggle(infStamina, " Infinite Stamina", GUILayout.Height(30));
            infOxy = GUILayout.Toggle(infOxy, " Infinite Oxygen", GUILayout.Height(30));
            infJump = GUILayout.Toggle(infJump, " Infinite Jump", GUILayout.Height(30));
            infBattery = GUILayout.Toggle(infBattery, " Infinite Battery", GUILayout.Height(30));

            GUILayout.Space(10);
            GUILayout.Label("=== NoClip ===", GUILayout.Height(25));

            if (noClipEnabled)
            {
                GUI.color = Color.green;
                if (GUILayout.Button($"🌀 NoClip: ON", GUILayout.Height(35)))
                {
                    ToggleNoClip();
                }
            }
            else
            {
                GUI.color = Color.red;
                if (GUILayout.Button($"🌀 NoClip: OFF", GUILayout.Height(35)))
                {
                    ToggleNoClip();
                }
            }
            GUI.color = Color.white;

            // Регулировка скорости NoClip
            GUILayout.Space(5);

            // Информация об управлении
            GUILayout.Space(5);
            GUI.color = Color.yellow;
            GUILayout.Label("WASD - Move | Space - Up | Shift - Down", GUILayout.Height(18));
            GUILayout.Label("Bind F2 toggle", GUILayout.Height(18));
            GUI.color = Color.white;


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


     
      

        private void PlayersWindow(int windowID)
        {
            GUILayout.Label($"<b>Players in lobby: {allPlayers?.Length ?? 0}</b>", GUILayout.Height(25));
            GUILayout.Space(5);

            playersScrollPos = GUILayout.BeginScrollView(playersScrollPos, GUILayout.Width(330), GUILayout.Height(350));

            if (allPlayers != null && allPlayers.Length > 0)
            {
                foreach (Player player in allPlayers)
                {
                    if (player == null) continue;

                    // Пропускаем ботов
                    if (player.ai) continue;

                    bool isLocal = player == Player.localPlayer;
                    bool isSelected = selectedPlayer == player;
                    string playerName = GetPlayerName(player);
                    string status = isLocal ? " (YOU)" : "";

                    GUILayout.BeginHorizontal();

                    GUI.backgroundColor = isSelected ? new Color(0.2f, 0.5f, 0.2f) : Color.gray;

                    string buttonText = $"{playerName}{status}";
                    if (GUILayout.Button(buttonText, GUILayout.Height(30), GUILayout.Width(200)))
                    {
                        if (selectedPlayer == player)
                        {
                            selectedPlayer = null;
                            logger.LogInfo($"Deselected {playerName}");
                        }
                        else
                        {
                            selectedPlayer = player;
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
                            TeleportToDome(player);
                        }

                        if (GUILayout.Button("Shock", GUILayout.Width(60), GUILayout.Height(25)))
                        {
                            ShockPlayer(player);
                        }

                        GUILayout.EndHorizontal();

                        // Третья строка - Godmode toggle
                        GUILayout.BeginHorizontal();
                        GUILayout.Space(20);

                        // Проверяем текущее состояние Godmode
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

            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Heal All", GUILayout.Height(30)))
            {
                HealAllPlayers();
            }

            if (GUILayout.Button("Kill All", GUILayout.Height(30)))
            {
                KillAllPlayers();
            }

            if (GUILayout.Button("Revive All", GUILayout.Height(30)))
            {
                ReviveAllPlayers();
            }

            if (GUILayout.Button("To Dome All", GUILayout.Height(30)))
            {
                TeleportAllToDome();
            }

            GUILayout.EndHorizontal();

            GUI.DragWindow();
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
                    // Выключаем Godmode - возвращаем нормальное здоровье
                    player.data.health = 100f;
                    logger.LogInfo($"Godmode OFF for {GetPlayerName(player)}");
                }
                else
                {
                    logger.LogInfo($"Godmode ON for {GetPlayerName(player)}");
                }
            }
            else
            {
                godmodePlayers[player] = true;
                logger.LogInfo($"Godmode ON for {GetPlayerName(player)}");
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

        private void TeleportToMe(Player player)
        {
            if (player == null || Player.localPlayer == null) return;
            player.transform.position = Player.localPlayer.transform.position;
            logger.LogInfo($"Teleported {GetPlayerName(player)} to you");
        }

        private void TeleportToHim(Player player)
        {
            if (player == null || Player.localPlayer == null) return;
            Player.localPlayer.transform.position = player.transform.position;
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


        private int spawnTab = 0; // 0 - Monsters, 1 - Items
        private string[] spawnTabs = new string[] { "Monsters", "Items" };
        private Vector2 monsterScrollPos = Vector2.zero;
        private Vector2 itemsScrollPos = Vector2.zero;
        private int selectedMonsterIndex = 0;
        private int selectedItemIndex = 0;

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

                monsterScrollPos = GUILayout.BeginScrollView(monsterScrollPos, GUILayout.Width(330), GUILayout.Height(250));

                for (int i = 0; i < monsterList.Length; i++)
                {
                    bool isSelected = selectedMonsterIndex == i;
                    string monsterName = monsterList[i];

                    // Кнопка с названием монстра
                    GUI.backgroundColor = isSelected ? new Color(0.2f, 0.5f, 0.2f) : Color.gray;

                    if (GUILayout.Button(monsterName, GUILayout.Height(30)))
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

                itemsScrollPos = GUILayout.BeginScrollView(itemsScrollPos, GUILayout.Width(330), GUILayout.Height(250));

                for (int i = 0; i < itemList.Length; i++)
                {
                    bool isSelected = selectedItemIndex == i;
                    string itemName = itemList[i];

                    // Кнопка с названием предмета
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

            GUI.DragWindow();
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
        private void RoomWindow(int windowID)
        {
            // === Хост лобби ===
            GUILayout.Label("=== Lobby Info ===", GUILayout.Height(25));

            // Получаем информацию о хосте
            string hostName = GetHostName();
            GUILayout.Label($"Host: {hostName}", GUILayout.Height(25));

            // Показываем количество игроков
            int playerCount = PhotonNetwork.CurrentRoom?.PlayerCount ?? 0;
            int maxPlayers = PhotonNetwork.CurrentRoom?.MaxPlayers ?? 0;
            GUILayout.Label($"Players: {playerCount}/{maxPlayers}", GUILayout.Height(20));

            // Кнопка Take Host
            GUILayout.BeginHorizontal();
            bool isMaster = PhotonNetwork.IsMasterClient;

            if (isMaster)
            {
                GUI.color = Color.gray;
                GUILayout.Button("👑 You are Host", GUILayout.Height(30));
                GUI.color = Color.white;
            }
            else
            {
                GUI.color = Color.red;
                if (GUILayout.Button("👑 Take Host", GUILayout.Height(30)))
                {
                    TakeHost();
                }
                GUI.color = Color.white;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // === Money Changer ===
            GUILayout.Label("=== Money Changer ===", GUILayout.Height(25));
            GUILayout.Label("Money:", GUILayout.Height(20));
            moneyInput = GUILayout.TextField(moneyInput, GUILayout.Height(30));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Money", GUILayout.Height(30)))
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

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+100", GUILayout.Height(30)))
            {
                AddMoneyToPlayer(100);
            }
            if (GUILayout.Button("+1000", GUILayout.Height(30)))
            {
                AddMoneyToPlayer(1000);
            }
            if (GUILayout.Button("+10000", GUILayout.Height(30)))
            {
                AddMoneyToPlayer(10000);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // === Meta Coins ===
            // === Meta Coins ===
            GUILayout.Label("=== Meta Coins ===", GUILayout.Height(25));

            // Показываем текущее количество
            try
            {
                int currentMC = GetCurrentMetaCoins();
                GUI.color = Color.yellow;
                GUILayout.Label($"Current: {currentMC} MC", GUILayout.Height(25));
                GUI.color = Color.white;
            }
            catch { }

            metaCoinsInput = GUILayout.TextField(metaCoinsInput, GUILayout.Height(30));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Add MC", GUILayout.Height(30)))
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

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+100", GUILayout.Height(30)))
            {
                AddMetaCoins(100);
            }
            if (GUILayout.Button("+1000", GUILayout.Height(30)))
            {
                AddMetaCoins(1000);
            }
            if (GUILayout.Button("+10000", GUILayout.Height(30)))
            {
                AddMetaCoins(10000);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // === Money Hacks ===
            GUILayout.Label("=== Money Hacks ===", GUILayout.Height(25));

            // Кнопка Disable Remove Money
            if (disableRemoveMoney)
            {
                GUI.color = Color.green;
                if (GUILayout.Button("✅ Disable Remove Money", GUILayout.Height(30)))
                {
                    ToggleDisableRemoveMoney();
                }
            }
            else
            {
                GUI.color = Color.red;
                if (GUILayout.Button("❌ Disable Remove Money", GUILayout.Height(30)))
                {
                    ToggleDisableRemoveMoney();
                }
            }
            GUI.color = Color.white;

            // Кнопка Disable Remove MC
            if (disableRemoveMC)
            {
                GUI.color = Color.green;
                if (GUILayout.Button("✅ Disable Remove MC", GUILayout.Height(30)))
                {
                    ToggleDisableRemoveMC();
                }
            }
            else
            {
                GUI.color = Color.red;
                if (GUILayout.Button("❌ Disable Remove MC", GUILayout.Height(30)))
                {
                    ToggleDisableRemoveMC();
                }
            }
            GUI.color = Color.white;

            // Кнопка Free Shop Items
            if (freeShopItems)
            {
                GUI.color = Color.green;
                if (GUILayout.Button("✅ Free Shop Items", GUILayout.Height(30)))
                {
                    ToggleFreeShopItems();
                }
            }
            else
            {
                GUI.color = Color.red;
                if (GUILayout.Button("❌ Free Shop Items", GUILayout.Height(30)))
                {
                    ToggleFreeShopItems();
                }
            }
            GUI.color = Color.white;

            GUILayout.Space(10);

            // === Task ===
            GUILayout.Label("=== Task ===", GUILayout.Height(25));
            if (GUILayout.Button("Complete Quest", GUILayout.Height(32)))
            {
                ViewsController.CompleteQuest();
            }

            GUILayout.Space(10);

            // === Days Manager ===
            GUILayout.Label("=== Days Manager ===", GUILayout.Height(25));
            GUILayout.Label($"Current: {DayController.GetStatusText()}", GUILayout.Height(20));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-1", GUILayout.Height(30), GUILayout.Width(45)))
                DayController.AddDaysPerQuota(-1);
            if (GUILayout.Button("+1", GUILayout.Height(30), GUILayout.Width(45)))
                DayController.AddDaysPerQuota(1);
            if (GUILayout.Button("+5", GUILayout.Height(30), GUILayout.Width(45)))
                DayController.AddDaysPerQuota(5);
            if (GUILayout.Button("Reset", GUILayout.Height(30), GUILayout.Width(60)))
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

            GUILayout.Space(10);

            // ==========================================
            // ===== УПРАВЛЕНИЕ КУПОЛОМ =====
            // ==========================================
            GUILayout.Label("=== Diving Bell Control ===", GUILayout.Height(25));

            // Статус купола
            GUI.color = Color.cyan;
            GUILayout.Label(DivingBellController.GetBellStatus(), GUILayout.Height(25));
            GUI.color = Color.white;
            GUILayout.BeginHorizontal();

            // Нажать кнопку
            GUI.color = new Color(1f, 0.5f, 0f);
            if (GUILayout.Button("Press Button", GUILayout.Height(30)))
            {
                DivingBellController.PressButton();
            }
            GUI.color = Color.white;

            // Телепорт в купол
            GUI.color = new Color(0.5f, 0f, 1f);
            if (GUILayout.Button("Teleport", GUILayout.Height(30)))
            {
                DivingBellController.EmergencyTeleportToBell();
            }
            GUI.color = Color.white;

            GUILayout.EndHorizontal();

            // ===== УПРАВЛЕНИЕ ДВЕРЬЮ =====
            GUILayout.Space(5);
            GUILayout.Label($"Door: {DivingBellController.GetDoorStatus()}", GUILayout.Height(25));

            GUILayout.BeginHorizontal();

            // Кнопка Open/Close (переключатель)
            if (DivingBellController.IsDoorOpen())
            {
                GUI.color = Color.red;
                if (GUILayout.Button("Close Door", GUILayout.Height(30)))
                {
                    DivingBellController.CloseDoor();
                }
            }
            else
            {
                GUI.color = Color.green;
                if (GUILayout.Button("Open Door", GUILayout.Height(30)))
                {
                    DivingBellController.OpenDoor();
                }
            }

            // Кнопка Lock/Unlock (переключатель)
            if (DivingBellController.IsDoorLocked())
            {
                GUI.color = Color.green;
                if (GUILayout.Button("Unlock Door", GUILayout.Height(30)))
                {
                    DivingBellController.UnlockDoor();
                }
            }
            else
            {
                GUI.color = Color.red;
                if (GUILayout.Button("Lock Door", GUILayout.Height(30)))
                {
                    DivingBellController.LockDoor();
                }
            }

            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            GUI.DragWindow();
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
                // Проверяем, есть ли мы в комнате
                if (!PhotonNetwork.InRoom)
                {
                    MainController.logger.LogError("Вы не в комнате!");
                    return;
                }

                // Проверяем, не являемся ли уже мастером
                if (PhotonNetwork.IsMasterClient)
                {
                    MainController.logger.LogInfo("Вы уже хост!");
                    return;
                }

                // Проверяем, есть ли другой мастер
                bool masterExists = false;
                foreach (var player in PhotonNetwork.CurrentRoom.Players.Values)
                {
                    if (player.IsMasterClient)
                    {
                        masterExists = true;
                        break;
                    }
                }

                if (!masterExists)
                {
                    MainController.logger.LogError("Не найден текущий мастер!");
                    return;
                }

                // Забираем хост через Photon
                PhotonNetwork.SetMasterClient(PhotonNetwork.LocalPlayer);
                MainController.logger.LogInfo("Вы стали хостом лобби!");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"Ошибка при смене хоста: {ex.Message}");
            }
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
                    savedVisorState = ShowVisorMenu; // НОВОЕ
                    savedSpawnState = ShowSpawnMenu;
                    savedRoomState = ShowRoomMenu;

                    MenuOpen = false;
                    ShowEspMenu = false;
                    ShowSelfMenu = false;
                    ShowPlayersMenu = false;
                    ShowVisorMenu = false; // НОВОЕ
                    ShowSpawnMenu = false;
                    ShowRoomMenu = false;
                }
                else
                {
                    MenuOpen = true;
                    ShowEspMenu = savedEspState;
                    ShowSelfMenu = savedSelfState;
                    ShowPlayersMenu = savedPlayersState;
                    ShowVisorMenu = savedVisorState; // НОВОЕ
                    ShowSpawnMenu = savedSpawnState;
                    ShowRoomMenu = savedRoomState;
                }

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

            ESPRenderer.Update();

            playersUpdateTime += Time.deltaTime;
            if (playersUpdateTime >= playersUpdateInterval)
            {
                allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();
                playersUpdateTime = 0f;
            }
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