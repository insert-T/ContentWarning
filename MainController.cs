using BepInEx.Logging;
using Content.Manager;
using DefaultNamespace;
using ExitGames.Client.Photon;
using Insightware;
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

        public bool MenuOpen;
        public Rect MenuRect = new Rect(400, 200, 200, 260);

        public bool ShowEspMenu;
        public Rect EspMenuRect = new Rect(605, 200, 250, 250);

        public bool ShowGameMenu;
        public Rect GameMenuRect = new Rect(400, 200, 350, 600);

        public bool ShowSelfMenu;
        public Rect SelfMenuRect = new Rect(810, 200, 250, 350);

        public bool ShowPlayersMenu;
        public Rect PlayersMenuRect = new Rect(1015, 200, 350, 400);

        public bool ShowSpawnMenu;
        public Rect SpawnMenuRect = new Rect(1220, 200, 200, 150);

        public bool ShowRoomMenu;
        public Rect RoomMenuRect = new Rect(1020, 200, 750, 640);

        private bool showSceneInfo = true;
        private Rect sceneInfoRect = new Rect(10, 10, 260, 200);

        public bool ShowCrashMenu;
        public Rect CrashMenuRect = new Rect(400, 200, 350, 420);



        private bool savedEspState;
        private bool savedSelfState;
        private bool savedPlayersState;
        private bool savedSpawnState;
        private bool savedRoomState;
        private bool savedGameState;

        public bool slowMonsters = false;
        public bool freezeMonsters = false;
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

        public bool ShowTrollMenu;
        public Rect TrollMenuRect = new Rect(400, 200, 400, 550);
        private Vector2 trollScrollPos = Vector2.zero;
        private Player selectedTrollTarget = null;
        private float trollUpdateTimer = 0f;
        private bool savedTrollState;
        private string[] trollEmoteNames = new string[] { "Dance4TokTok", "JumpJack", "Handstand", "HalfBackflip", "PushUp", "ThumbsUp", "Peace", "Shrug" };
        private string[] trollNameSpam = new string[] { "Noob", "LOL", "XD", "Fail", "EZ", "GG", "Hacker", "Cheater" };

        public DIFFICULTY selectedDifficulty = DIFFICULTY.medium;
        private string[] difficultyNames = new string[] { "Very Easy", "Easy", "Medium", "Hard", "Very Hard" };
        private int[] difficultyValues = new int[] { 10, 50, 100, 150, 200 };
        public bool rainbowFaceAll = false;
        public float rainbowSpeed = 0.1f;

        public bool ShowVisorMenu;
        public Rect VisorMenuRect = new Rect(400, 300, 350, 300);
        private float aggroUpdateTimer = 0f;
        private bool aggroForceActive = false;
        private float aggroUpdateCooldown = 0f;
        private bool savedVisorState;

        private string visorInputText = "";
        private string selectedVisorPlayerName = "";
        private Player selectedVisorPlayer = null;
        private Vector2 visorScrollPos = Vector2.zero;
        private float visorUpdateTimer = 0f;
        private string[] visorPresets = new string[] { "X", ":)", ":D", "O_o", "|-(", "<3", "K", "O.o" };

        public int selectedLevel = 0;
        private string[] levelNames = new string[] { "🏭 Factory", "⛏️ Mines", "⚓ Harbour" };
        private string[] levelSceneNames = new string[] { "FactoryScene", "MinesScene", "HarbourScene" };

        public bool infHealth = false;
        public bool infStamina = false;
        public bool infOxy = false;
        public bool infJump = false;
        public float speedMultiplier = 2.3f;
        private float minSpeed = 0.5f;
        private float maxSpeed = 10f;

        public bool espPlayers = false;
        public bool espMonsters = false;
        public bool espItems = false;
        public bool espTriggers = false;
        public bool espAggro = false;
        private string moneyInput = "1000";

        public bool noClipEnabled = false;
        public float noClipSpeed = 10f;
        private Player[] allPlayers;
        private float playersUpdateTime = 0f;
        private float playersUpdateInterval = 2f;

        private Player selectedPlayer = null;
        private Vector2 playersScrollPos = Vector2.zero;

        public bool ShowAggroMenu;
        public Rect AggroMenuRect = new Rect(400, 200, 250, 300);
        private bool savedAggroState;
        private Player selectedAggroTarget = null;
        private Vector2 aggroScrollPos = Vector2.zero;

        public bool espPlayerNames = true;
        public bool espPlayerDistance = true;
        public bool espMonsterBox = false;
        public bool espMonsterCornerBox = false;
        public bool espMonsterNames = true;
        public bool espMonsterDistance = true;
        public bool espMonsterTracers = false;
        public float espMaxDistance = 999f;
        public int espTextSize = 12;

        public bool disableRemoveMoney = false;
        public bool disableRemoveMC = false;
        public bool freeShopItems = false;

        private int spawnTab = 0;
        private string[] spawnTabs = new string[] { "Monsters", "Items", "Hats" };
        private Vector2 monsterScrollPos = Vector2.zero;
        private Vector2 itemsScrollPos = Vector2.zero;
        private int selectedMonsterIndex = 0;
        private int selectedItemIndex = 0;

        public bool rayDuplicateEnabled = false;
        public bool ShowRaycastMenu;
        public Rect RaycastMenuRect = new Rect(605, 460, 300, 500);
        private bool savedRaycastState;
        private int selectedRaySpawnItemIndex = 0;
        private Vector2 raySpawnScrollPos = Vector2.zero;
        private Vector2 rayInspectScrollPos = Vector2.zero;
        private string[] rayModeNames = new string[] { "Duplicate", "Delete", "Teleport", "Kill", "Inspect", "Freeze", "Spawn", "Grab" };
        private string[] rayModeIcons = new string[] { "📄", "🗑️", "🌀", "💀", "🔍", "🧊", "✨", "✋" };

        private string[] monsterList = new string[]
        {
            "AnglerMimic", "BarnacleBall", "BigSlap", "Bombs", "Dog", "Ear",
            "EyeGuy", "Flicker", "Ghost", "Jelly", "Knifo", "Larva",
            "MimicInfiltrator", "Mouthe", "Slurper", "Snatcho", "Spider",
            "Snail", "Toolkit_Fan", "Toolkit_Hammer", "Toolkit_Iron",
            "Toolkit_Vaccuum", "Toolkit_Whisk", "Toolkit_Wisk",
            "Weeping", "Zombe"
        };

        private string[] itemList = new string[]
        {
            "Defibrilator", "RescueHook", "ShockStick", "Winch", "GrabberArm", "Hugger", "Clapper",
            "Old Flashlight", "Modern Flashlight", "Modern Flashlight Pro", "Long Flashlight",
            "Long Flashlight Pro", "Wide Flashlight 2", "Wide Flashlight 3", "FakeOldFlashlight",
            "Camera", "CameraBroken", "Apple", "Bone", "Brain on a stick", "Chorby", "Shroom",
            "Skull", "Spine", "Ribcage", "Bomb", "NorfGun", "PartyPopper",
            "Emote_Applause", "Emote_Choke", "Emote_Choked", "Emote_Dance4TokTok",
            "Emote_FingerScratch", "Emote_HalfBackflip", "Emote_Handstand", "Emote_HuggerHeal",
            "Emote_JumpJack", "Emote_MiddleFings", "Emote_Peace", "Emote_PushUp",
            "Emote_Shrug", "Emote_Stretch", "Emote_Thumbnail1", "Emote_Thumbnail2",
            "Emote_ThumbsUp", "Boom Mic", "Reporter Mic", "Disc", "LostDisc", "SoundPlayer",
            "WalkieTalkie", "SketchPad", "TitleCardItemBgWhite", "GooBall", "Flare",
            "Container", "Radio", "HardHat", "HermansBag", "SirMonsterBurger",
            "Animal statue", "Aminal stateu", "FredGull", "Old Painting"
        };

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
        private string metaCoinsInput = "1000";
        private string selectedPlayerName = "";
        private string nameInputText = "";
        private string nameInputAllText = "";
        private bool showNameInput = false;
        private bool showNameInputAll = false;
        private Dictionary<Player, float> frozenHealth = new Dictionary<Player, float>();
        private Dictionary<Player, bool> godmodePlayers = new Dictionary<Player, bool>();

        public bool noAggroSelf = false;
        public bool noAggroAll = false;

        private static FieldInfo videoRecorderInfoField;
        private static FieldInfo videoTimeLeftField;
        private static readonly Dictionary<Type, FieldInfo> batteryFieldCache = new Dictionary<Type, FieldInfo>();
        private static readonly FieldInfo flareLifeTimeField = typeof(Flare).GetField("m_lifeTimeEntry", BindingFlags.Instance | BindingFlags.NonPublic);

        public void SetLevel(int levelIndex)
        {
            if (SurfaceNetworkHandler.RoomStats != null)
            {
                FieldInfo levelField = typeof(RoomStatsHolder).GetField("LevelToPlay",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (levelField != null && levelField.FieldType == typeof(int))
                {
                    levelField.SetValue(SurfaceNetworkHandler.RoomStats, levelIndex);
                    logger.LogInfo($"✅ Уровень установлен на: {levelSceneNames[levelIndex]}");
                }
                else
                {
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

        private bool isInGameScene = false;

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

            if (MenuOpen)
            {
                MenuRect = GUILayout.Window(1, MenuRect, MainWindow, "Insightware | INSERT", UITheme.Window());
            }

            if (ShowTrollMenu)
            {
                TrollMenuRect = GUILayout.Window(10, TrollMenuRect, TrollWindow, "🎭 Troll Menu | Insightware", UITheme.Window());
            }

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

            if (ShowAggroMenu)
            {
                AggroMenuRect = GUILayout.Window(9, AggroMenuRect, AggroWindow, "Aggression Target", UITheme.Window());
            }

            if (ShowRaycastMenu)
            {
                RaycastMenuRect = GUILayout.Window(11, RaycastMenuRect, RaycastToolWindow, " Raycast Tool | Insightware", UITheme.Window());
            }
            if (ShowCrashMenu)
            {
                CrashMenuRect = GUILayout.Window(12, CrashMenuRect, CrashWindow, " Crash Lobby | Insightware", UITheme.Window());
            }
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

        private void MainWindow(int windowID)
        {
            bool newSelf = UITheme.DrawToggleButton("Self", ShowSelfMenu, 30f);
            if (newSelf != ShowSelfMenu) ShowSelfMenu = newSelf;

            bool newPlayers = UITheme.DrawToggleButton("Players", ShowPlayersMenu, 30f);
            if (newPlayers != ShowPlayersMenu) ShowPlayersMenu = newPlayers;

            bool newEsp = UITheme.DrawToggleButton("ESP", ShowEspMenu, 30f);
            if (newEsp != ShowEspMenu) ShowEspMenu = newEsp;

            bool newTroll = UITheme.DrawToggleButton("Troll", ShowTrollMenu, 30f);
            if (newTroll != ShowTrollMenu) ShowTrollMenu = newTroll;

            bool newVisor = UITheme.DrawToggleButton("Visor Changer", ShowVisorMenu, 30f);
            if (newVisor != ShowVisorMenu) ShowVisorMenu = newVisor;

            bool newSpawn = UITheme.DrawToggleButton("Spawn", ShowSpawnMenu, 30f);
            if (newSpawn != ShowSpawnMenu) ShowSpawnMenu = newSpawn;

            bool newRoom = UITheme.DrawToggleButton("Room", ShowRoomMenu, 30f);
            if (newRoom != ShowRoomMenu) ShowRoomMenu = newRoom;

            bool newGame = UITheme.DrawToggleButton("Game", ShowGameMenu, 30f);
            if (newGame != ShowGameMenu) ShowGameMenu = newGame;

            bool newCrash = UITheme.DrawToggleButton("Crash", ShowCrashMenu, 30f);
            if (newCrash != ShowCrashMenu) ShowCrashMenu = newCrash;

            bool newRaycast = UITheme.DrawToggleButton("Raycast Tool", ShowRaycastMenu, 30f);
            if (newRaycast != ShowRaycastMenu) ShowRaycastMenu = newRaycast;

            GUI.DragWindow();
        }

        private void CrashWindow(int windowID)
        {
            UITheme.SectionLabel("⚠️ WARNING!");
            GUI.color = Color.red;
            GUILayout.Label("These actions will crash/destroy the lobby!", UITheme.Label);
            GUILayout.Label("Use responsibly!", UITheme.Label);
            GUI.color = Color.white;

            UITheme.Divider(10f);

            UITheme.SectionLabel("Crash Methods");

            // Метод 1: RPC Flood
            GUI.color = new Color(1f, 0.3f, 0.3f);
            if (UITheme.DrawButton("RPC Flood (Host)", 35f))
            {
                LobbyController.CrashLobbyRPCFlood();
            }

            // Метод 2: Instantiate Flood
            GUI.color = new Color(1f, 0.5f, 0f);
            if (UITheme.DrawButton("Instantiate Flood (Host)", 35f))
            {
                LobbyController.CrashLobbyInstantiateFlood();
            }

            // Метод 3: Memory Leak
            GUI.color = new Color(1f, 0f, 0.5f);
            if (UITheme.DrawButton("Memory Leak (Host)", 35f))
            {
                LobbyController.CrashLobbyMemoryLeak();
            }

            // Метод 4: Destroy Everything
            GUI.color = new Color(0.8f, 0.3f, 1f);
            if (UITheme.DrawButton("Destroy Everything (Host)", 35f))
            {
                LobbyController.DestroyEverything();
            }

            // Метод 5: Kick All
            GUI.color = new Color(1f, 0.8f, 0f);
            if (UITheme.DrawButton("Kick All Players (Host)", 35f))
            {
                LobbyController.KickAllPlayers();
            }

            // Метод 6: Infinite Loop
            GUI.color = new Color(0.3f, 0.8f, 1f);
            if (UITheme.DrawButton("Infinite Loop (Host)", 35f))
            {
                LobbyController.CrashLobbyInfiniteLoop();
            }

            // Метод 7: Network Spam
            GUI.color = new Color(0.3f, 1f, 0.3f);
            if (UITheme.DrawButton("Network Spam (Host)", 35f))
            {
                LobbyController.CrashLobbyNetworkSpam();
            }

            // Метод 8: Overflow
            GUI.color = new Color(1f, 0.5f, 0.5f);
            if (UITheme.DrawButton("Lobby Overflow (Host)", 35f))
            {
                LobbyController.CrashLobbyOverflow();
            }

            // Метод 9: Exception
            GUI.color = new Color(1f, 0f, 1f);
            if (UITheme.DrawButton("Throw Exception (Host)", 35f))
            {
                LobbyController.CrashLobbyException();
            }

            // Метод 10: Destabilize
            GUI.color = new Color(0.5f, 0.5f, 1f);
            if (UITheme.DrawButton("Destabilize Room (Host)", 35f))
            {
                LobbyController.DestabilizeRoom();
            }

            GUI.color = Color.white;

            GUI.DragWindow();
        }


        private void AggroWindow(int windowID)
        {
            UITheme.SectionLabel("Select Target");
            GUILayout.Label("Monsters will aggro on:", UITheme.Label);

            if (Time.time - aggroUpdateTimer > 1f)
            {
                allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();
                aggroUpdateTimer = Time.time;
            }

            if (selectedAggroTarget != null)
            {
                string targetName = GetPlayerName(selectedAggroTarget);
                bool isLocal = selectedAggroTarget == Player.localPlayer;

                GUILayout.Label($"Target: {targetName}{(isLocal ? " (YOU)" : "")}", UITheme.Header);

                GUILayout.BeginHorizontal();
                if (UITheme.DrawButton("Clear Target", 25f))
                {
                    selectedAggroTarget = null;
                    aggroForceActive = false;
                    logger.LogInfo("Агрессия отключена");
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label("No target selected", UITheme.Label);
            }

            UITheme.Divider(5f);

            UITheme.SectionLabel("Players");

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

                    if (UITheme.DrawButton($"{playerName}{status}", 28f))
                    {
                        selectedAggroTarget = player;
                        aggroForceActive = true;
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

            if (selectedAggroTarget != null)
            {
                GUI.color = UITheme.Accent;
                if (UITheme.DrawButton($"Aggro on {GetPlayerName(selectedAggroTarget)}", 35f))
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

        public void UpdateNoClipSpeed(float newSpeed)
        {
            noClipSpeed = Mathf.Clamp(newSpeed, 1f, 50f);
            NoClipController.Speed = noClipSpeed;
            logger.LogInfo($"NoClip скорость: {noClipSpeed:F1}");
        }


        public void KickAllPlayersRPC()
        {
            try
            {
                Debug.Log("=== KICK ALL PLAYERS (RPC) ===");

                if (!PhotonNetwork.InRoom)
                {
                    Debug.Log("Not in room!");
                    return;
                }

                // Находим все PhotonView
                var views = UnityEngine.Object.FindObjectsOfType<PhotonView>();

                foreach (var view in views)
                {
                    if (view != null && view.IsMine)
                    {
                        try
                        {
                            // Отправляем RPC всем игрокам
                            view.RPC("RPC_ForceKick", RpcTarget.All, new object[0]);
                            Debug.Log($"Sent kick RPC from: {view.name}");
                        }
                        catch (Exception ex)
                        {
                            Debug.LogError($"RPC failed: {ex.Message}");
                        }
                    }
                }

                // Выходим
                Invoke("ForceLeaveRoom", 0.5f);

                Debug.Log("=== ALL KICKED (RPC) ===");
            }
            catch (Exception ex)
            {
                Debug.LogError($"RPC error: {ex.Message}");
            }
        }

        [PunRPC]
        private void RPC_ForceKick()
        {
            try
            {
                Debug.Log($"Received kick RPC on {PhotonNetwork.LocalPlayer.NickName}");

                // Отправляем событие кика для себя
                object[] eventContent = new object[] { PhotonNetwork.LocalPlayer.ActorNumber };
                RaiseEventOptions raiseEventOptions = new RaiseEventOptions
                {
                    Receivers = ReceiverGroup.All
                };

                PhotonNetwork.RaiseEvent(123, eventContent, raiseEventOptions, SendOptions.SendReliable);

                // Выходим
                PhotonNetwork.LeaveRoom();
                PhotonNetwork.Disconnect();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Self-kick error: {ex.Message}");
            }
        }

        private void ForceLeaveRoom()
        {
            try
            {
                PhotonNetwork.LeaveRoom();
                PhotonNetwork.Disconnect();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Leave error: {ex.Message}");
            }
        }



        public void RoomDestroy()
        {
            try
            {
                Debug.Log("=== DESTROYING ROOM ===");

                if (!PhotonNetwork.InRoom)
                {
                    Debug.Log("Not in a room!");
                    return;
                }

                if (!PhotonNetwork.IsMasterClient)
                {
                    Debug.Log("Not the host! Cannot destroy room.");
                    return;
                }

                // 1. Закрываем комнату
                PhotonNetwork.CurrentRoom.IsOpen = false;
                PhotonNetwork.CurrentRoom.IsVisible = false;
                PhotonNetwork.CurrentRoom.MaxPlayers = 0;
                PhotonNetwork.CurrentRoom.EmptyRoomTtl = 0;

                // 2. Обновляем свойства комнаты (чтобы изменения применились)
                PhotonNetwork.CurrentRoom.SetCustomProperties(null);

                // 3. Кикаем всех игроков через CloseConnection
                foreach (var player in PhotonNetwork.CurrentRoom.Players.Values)
                {
                    if (player != null && !player.IsLocal)
                    {
                        try
                        {
                            PhotonNetwork.CloseConnection(player);
                            Debug.Log($"Kicked: {player.NickName}");
                        }
                        catch { }
                    }
                }

                // 4. Выходим через корутину
                StartCoroutine(LeaveAfterDelay());
            }
            catch (Exception ex)
            {
                Debug.LogError($"Destroy room error: {ex.Message}");
            }
        }

        private IEnumerator LeaveAfterDelay()
        {
            yield return new WaitForSeconds(1f);
            PhotonNetwork.LeaveRoom();
            Debug.Log("Room destroyed, all players disconnected!");
        }

        private void VisorWindow(int windowID)
        {
            UITheme.SectionLabel("Select Player");

            if (Time.time - visorUpdateTimer > 1f)
            {
                allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();
                visorUpdateTimer = Time.time;
            }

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
                    if (UITheme.DrawButton(buttonText, 25f))
                    {
                        selectedVisorPlayer = player;
                        selectedVisorPlayerName = playerName;
                        logger.LogInfo($"Selected visor player: {playerName}");
                    }

                    GUI.backgroundColor = Color.gray;

                    string currentText = VisorController.GetVisorText(player);
                    GUILayout.Label(isRainbowEnabled ? "*" : currentText, UITheme.Label, GUILayout.Width(40));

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

            if (selectedVisorPlayer != null)
            {
                UITheme.Divider(5f);

                GUILayout.Label($"Selected: {selectedVisorPlayerName}", UITheme.Header);

                UITheme.Divider(5f);

                UITheme.SectionLabel("Text Control");

                GUILayout.Label("Enter text (max 3 chars):", UITheme.Label);

                GUILayout.BeginHorizontal();

                visorInputText = GUILayout.TextField(visorInputText, GUILayout.Height(30), GUILayout.Width(120));

                if (UITheme.DrawButton("Apply", 30f))
                {
                    if (!string.IsNullOrEmpty(visorInputText))
                    {
                        VisorController.SetVisorText(selectedVisorPlayer, visorInputText);
                        logger.LogInfo($"Set visor text to '{visorInputText}' for {selectedVisorPlayerName}");
                    }
                }

                if (UITheme.DrawButton("Clear", 30f))
                {
                    visorInputText = "";
                }

                GUILayout.EndHorizontal();

                GUILayout.Space(5);

                GUILayout.Label("Presets:", UITheme.Label);

                GUILayout.BeginHorizontal();

                foreach (string preset in visorPresets)
                {
                    if (UITheme.DrawButton(preset, 25f))
                    {
                        VisorController.SetVisorText(selectedVisorPlayer, preset);
                        visorInputText = preset;
                        logger.LogInfo($"Set visor text to '{preset}' for {selectedVisorPlayerName}");
                    }
                }

                GUILayout.EndHorizontal();

                UITheme.Divider(10f);

                UITheme.SectionLabel("Rainbow Face");

                bool isRainbowOn = RainbowFace.IsPlayerRainbowEnabled(selectedVisorPlayer);

                GUILayout.BeginHorizontal();

                bool newRainbow = UITheme.DrawToggleButton("Rainbow", isRainbowOn, 30f);
                if (newRainbow != isRainbowOn)
                {
                    ToggleRainbowForPlayer(selectedVisorPlayer);
                }

                if (UITheme.DrawButton("Apply to All", 30f))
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

                GUILayout.Space(5);
                GUILayout.Label($"Speed: {rainbowSpeed:F2}", UITheme.Label);
                float newSpeed = GUILayout.HorizontalSlider(rainbowSpeed, 0.01f, 1f, GUILayout.Height(20));
                if (newSpeed != rainbowSpeed)
                {
                    UpdateRainbowSpeed(newSpeed);
                }

                UITheme.Divider(10f);

                UITheme.SectionLabel("Additional");

                GUILayout.BeginHorizontal();

                if (UITheme.DrawButton("🎲 Random Text", 25f))
                {
                    string[] randomTexts = new string[] { "X", "?!", "O_O", ">-<", "*_*", "T_T", "^_^", ":O", ">_>", "<_<" };
                    string random = randomTexts[UnityEngine.Random.Range(0, randomTexts.Length)];
                    VisorController.SetVisorText(selectedVisorPlayer, random);
                    visorInputText = random;
                    logger.LogInfo($"Set random visor text '{random}' for {selectedVisorPlayerName}");
                }

                if (UITheme.DrawButton("Reset :)", 25f))
                {
                    VisorController.SetVisorText(selectedVisorPlayer, ":)");
                    visorInputText = ":)";
                    logger.LogInfo($"Reset visor to ':)' for {selectedVisorPlayerName}");
                }

                if (UITheme.DrawButton("Empty", 25f))
                {
                    VisorController.SetVisorText(selectedVisorPlayer, "");
                    visorInputText = "";
                    logger.LogInfo($"Cleared visor for {selectedVisorPlayerName}");
                }

                GUILayout.EndHorizontal();

                UITheme.Divider(10f);

                UITheme.SectionLabel("Apply to All");

                GUILayout.BeginHorizontal();

                if (UITheme.DrawButton("📢 Apply Text", 25f))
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

                if (UITheme.DrawButton("🔄 Random All", 25f))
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

                if (UITheme.DrawButton("🌈 Rainbow All", 25f))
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
                GUILayout.Label("Select a player from the list above", UITheme.Label);
                GUI.color = Color.white;
            }

            GUI.DragWindow();
        }

        private void SelfWindow(int windowID)
        {
            UITheme.SectionLabel("Perks");

            bool newHealth = UITheme.DrawToggleButton("Infinite Health", infHealth, 30f);
            if (newHealth != infHealth) infHealth = newHealth;

            bool newStamina = UITheme.DrawToggleButton("Infinite Stamina", infStamina, 30f);
            if (newStamina != infStamina) infStamina = newStamina;

            bool newOxy = UITheme.DrawToggleButton("Infinite Oxygen", infOxy, 30f);
            if (newOxy != infOxy) infOxy = newOxy;

            bool newJump = UITheme.DrawToggleButton("Infinite Jump", infJump, 30f);
            if (newJump != infJump) infJump = newJump;

            bool newBattery = UITheme.DrawToggleButton("Infinite Battery", infBattery, 30f);
            if (newBattery != infBattery) infBattery = newBattery;

            UITheme.Divider(10f);

            UITheme.SectionLabel("NoClip");

            bool newNoClip = UITheme.DrawToggleButton("NoClip", noClipEnabled, 35f);
            if (newNoClip != noClipEnabled)
            {
                ToggleNoClip();
            }

            GUILayout.Space(8);
            GUILayout.Label("WASD — move, Space — up, Shift — down", UITheme.Label);
            GUILayout.Label("Bind: F2", UITheme.Label);

            GUI.DragWindow();
        }


        private bool duplicateControllerInitialized = false;

        public void ToggleRayDuplicate()
        {
            // DuplicateController.Initialize() нигде не вызывался — без этого
            // "initialized" оставался false и весь Update() на самой первой
            // строке сразу выходил (return), поэтому фича не работала вообще,
            // при любом состоянии тумблера.
            if (!duplicateControllerInitialized)
            {
                DuplicateController.Initialize(this);
                DuplicateController.SpawnItemName = itemList[selectedRaySpawnItemIndex];
                duplicateControllerInitialized = true;
            }

            rayDuplicateEnabled = !rayDuplicateEnabled;
            DuplicateController.IsEnabled = rayDuplicateEnabled;

            if (rayDuplicateEnabled)
            {
                Notification.Info("Duplicate", "ON - Click LMB on item", NotificationDuration.med);
            }
            else
            {
                Notification.Info("Duplicate", "OFF", NotificationDuration.sh);
            }
        }

        private void RaycastToolWindow(int windowID)
        {
            UITheme.SectionLabel("Raycast Tool");

            bool newEnabled = UITheme.DrawToggleButton(
                rayDuplicateEnabled ? "🎯 ON — ЛКМ по цели" : "🎯 OFF",
                rayDuplicateEnabled, 35f);
            if (newEnabled != rayDuplicateEnabled)
            {
                ToggleRayDuplicate();
            }

            GUILayout.Label($"Дистанция: {DuplicateController.GetDistance():F0}m", UITheme.Label);
            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("-1m", 25f))
            {
                DuplicateController.SetDistance(DuplicateController.GetDistance() - 1f);
            }
            if (UITheme.DrawButton("+1m", 25f))
            {
                DuplicateController.SetDistance(DuplicateController.GetDistance() + 1f);
            }
            GUILayout.EndHorizontal();

            UITheme.Divider(8f);
            UITheme.SectionLabel("Режим");

            DuplicateController.RayToolMode currentMode = DuplicateController.Mode;

            for (int row = 0; row < rayModeNames.Length; row += 2)
            {
                GUILayout.BeginHorizontal();

                for (int col = 0; col < 2 && (row + col) < rayModeNames.Length; col++)
                {
                    int i = row + col;
                    DuplicateController.RayToolMode thisMode = (DuplicateController.RayToolMode)i;
                    bool isSelected = currentMode == thisMode;

                    GUI.backgroundColor = isSelected ? UITheme.Accent : Color.gray;
                    if (UITheme.DrawButton($"{rayModeIcons[i]} {rayModeNames[i]}", 30f))
                    {
                        DuplicateController.Mode = thisMode;
                    }
                }

                GUILayout.EndHorizontal();
            }
            GUI.backgroundColor = Color.white;

            UITheme.Divider(8f);

            switch (currentMode)
            {
                case DuplicateController.RayToolMode.Duplicate:
                    GUILayout.Label("ЛКМ по предмету — дублирует его", UITheme.Label);
                    break;

                case DuplicateController.RayToolMode.Delete:
                    GUILayout.Label("ЛКМ по предмету — удаляет его", UITheme.Label);
                    break;

                case DuplicateController.RayToolMode.Teleport:
                    GUILayout.Label("ЛКМ в любую точку — телепорт туда", UITheme.Label);
                    break;

                case DuplicateController.RayToolMode.Kill:
                    GUILayout.Label("ЛКМ по игроку/монстру — убивает", UITheme.Label);
                    break;

                case DuplicateController.RayToolMode.Inspect:
                    GUILayout.Label("ЛКМ по объекту — покажет инфо ниже", UITheme.Label);
                    UITheme.Divider(5f);
                    rayInspectScrollPos = GUILayout.BeginScrollView(rayInspectScrollPos, GUILayout.Height(150));
                    if (DuplicateController.LastInspectLines.Count == 0)
                    {
                        GUILayout.Label("Пока ничего не инспектировано", UITheme.Label);
                    }
                    else
                    {
                        foreach (string line in DuplicateController.LastInspectLines)
                        {
                            GUILayout.Label(line, UITheme.Label);
                        }
                    }
                    GUILayout.EndScrollView();
                    break;

                case DuplicateController.RayToolMode.Freeze:
                    GUILayout.Label("ЛКМ по предмету/монстру — заморозить/разморозить", UITheme.Label);
                    break;

                case DuplicateController.RayToolMode.Spawn:
                    GUILayout.Label("ЛКМ в точку — заспавнить выбранный предмет", UITheme.Label);
                    UITheme.Divider(5f);
                    GUILayout.Label($"Выбрано: {itemList[selectedRaySpawnItemIndex]}", UITheme.Header);
                    raySpawnScrollPos = GUILayout.BeginScrollView(raySpawnScrollPos, GUILayout.Height(150));
                    for (int i = 0; i < itemList.Length; i++)
                    {
                        bool isSelected = i == selectedRaySpawnItemIndex;
                        GUI.backgroundColor = isSelected ? UITheme.Accent : Color.gray;
                        if (UITheme.DrawButton(itemList[i], 24f))
                        {
                            selectedRaySpawnItemIndex = i;
                            DuplicateController.SpawnItemName = itemList[i];
                        }
                    }
                    GUI.backgroundColor = Color.white;
                    GUILayout.EndScrollView();
                    break;

                case DuplicateController.RayToolMode.Grab:
                    GUILayout.Label("Зажмите ЛКМ на предмете — понесёте перед собой", UITheme.Label);
                    GUILayout.Label("Колесо мыши — дистанция удержания", UITheme.Label);
                    break;
            }

            GUI.DragWindow();
        }


        private void EspWindow(int windowID)
        {
            UITheme.SectionLabel("Main Toggles");

            GUILayout.BeginHorizontal();
            bool newPlayers = UITheme.DrawToggleButton("Players", espPlayers, 28f);
            if (newPlayers != espPlayers) { espPlayers = newPlayers; SyncESPSettings(); }

            bool newMonsters = UITheme.DrawToggleButton("Monsters", espMonsters, 28f);
            if (newMonsters != espMonsters) { espMonsters = newMonsters; SyncESPSettings(); }

            bool newItems = UITheme.DrawToggleButton("Items", espItems, 28f);
            if (newItems != espItems) { espItems = newItems; SyncESPSettings(); }
            GUILayout.EndHorizontal();

            UITheme.Divider(10f);

            UITheme.SectionLabel("Player ESP Settings");

            GUILayout.BeginHorizontal();
            bool newPlayerNames = UITheme.DrawToggleButton("Names", espPlayerNames, 25f);
            if (newPlayerNames != espPlayerNames) { espPlayerNames = newPlayerNames; SyncESPSettings(); }

            bool newPlayerDistance = UITheme.DrawToggleButton("Distance", espPlayerDistance, 25f);
            if (newPlayerDistance != espPlayerDistance) { espPlayerDistance = newPlayerDistance; SyncESPSettings(); }
            GUILayout.EndHorizontal();

            UITheme.Divider(10f);

            UITheme.SectionLabel("Monster ESP Settings");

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

            UITheme.Divider(10f);

            UITheme.SectionLabel("Display Settings");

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

            UITheme.Divider(10f);

            UITheme.SectionLabel("Quick Presets");

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("All ON", 28f))
            {
                espPlayers = true;
                espMonsters = true;
                espItems = true;
                espPlayerNames = true;
                espPlayerDistance = true;
                espMonsterBox = true;
                espMonsterCornerBox = false;
                espMonsterNames = true;
                espMonsterDistance = true;
                espMonsterTracers = false;
                espAggro = true;
                SyncESPSettings();
            }
            if (UITheme.DrawButton("All OFF", 28f))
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
            if (UITheme.DrawButton("Loot", 28f))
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

        private void SyncESPSettings()
        {
            ESPRenderer.ShowPlayerNames = espPlayerNames;
            ESPRenderer.ShowPlayerDistance = espPlayerDistance;
            ESPRenderer.ShowMonsterBox = espMonsterBox;
            ESPRenderer.ShowMonsterCornerBox = espMonsterCornerBox;
            ESPRenderer.ShowMonsterNames = espMonsterNames;
            ESPRenderer.ShowMonsterDistance = espMonsterDistance;
            ESPRenderer.ShowMonsterTracers = espMonsterTracers;
            ESPRenderer.ShowAggro = espAggro;
        }

        private void UpdateESPDistance(float distance)
        {
            ESPRenderer.SetMaxDistance(distance);
            logger.LogInfo($"ESP Distance: {distance:F0}m");
        }

        private void UpdateESPTextSize(int size)
        {
            ESPRenderer.SetTextSize(size);
            logger.LogInfo($"ESP Text Size: {size}");
        }

        private void TrollWindow(int windowID)
        {
            if (Time.time - trollUpdateTimer > 1f)
            {
                allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();
                trollUpdateTimer = Time.time;
            }

            UITheme.SectionLabel("Select Target");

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

                    if (UITheme.DrawButton($"{playerName}{status}", 25f))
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

            UITheme.Divider(5f);

            GUILayout.Label($"🎯 Target: {targetName}{(isLocalTarget ? " (YOU)" : "")}", UITheme.Header);

            UITheme.Divider(5f);

            UITheme.SectionLabel("Physics");

            GUILayout.BeginHorizontal();

            if (UITheme.DrawButton("💥 Launch", 28f))
            {
                TrollFunctions.LaunchPlayer(selectedTrollTarget, 1250f);
                Notification.Info("Insightware", "Visual function", NotificationDuration.med);
            }

            if (UITheme.DrawButton("🚀 Launch Up", 28f))
            {
                TrollFunctions.LaunchUp(selectedTrollTarget, 1250f);
                Notification.Info("Insightware", "Visual function", NotificationDuration.med);
            }

            if (UITheme.DrawButton("🧊 Freeze", 28f))
            {
                TrollFunctions.FreezePlayer(selectedTrollTarget, true);
                Notification.Info("Insightware", "Visual function", NotificationDuration.med);
            }

            if (UITheme.DrawButton("🧊 Unfreeze", 28f))
            {
                TrollFunctions.FreezePlayer(selectedTrollTarget, false);
                Notification.Info("Insightware", "Visual function", NotificationDuration.med);
            }

            GUILayout.EndHorizontal();

            UITheme.Divider(5f);

            UITheme.SectionLabel("Ragdoll");

            GUILayout.BeginHorizontal();

            GUI.color = new Color(1f, 0.3f, 0.3f);
            if (UITheme.DrawButton("Ragdoll", 28f))
            {
                TrollFunctions.EnableRagdoll(selectedTrollTarget);
            }
            GUI.color = Color.white;

            GUI.color = new Color(0.3f, 0.8f, 0.3f);
            if (UITheme.DrawButton("Restore", 28f))
            {
                TrollFunctions.DisableRagdoll(selectedTrollTarget);
            }
            GUI.color = Color.white;

            if (UITheme.DrawButton("Launch", 28f))
            {
                TrollFunctions.RagdollLaunch(selectedTrollTarget, 300f);
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            GUI.color = new Color(1f, 0.2f, 0.2f);
            if (UITheme.DrawButton("EXPLODE", 28f))
            {
                TrollFunctions.RagdollExplosion(selectedTrollTarget, 400f);
            }
            GUI.color = Color.white;

            GUI.color = new Color(0.3f, 0.5f, 1f);
            if (UITheme.DrawButton("Fly Up", 28f))
            {
                TrollFunctions.RagdollUp(selectedTrollTarget, 300f);
            }
            GUI.color = Color.white;

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            if (UITheme.DrawButton("⚡ Gravity x10", 28f))
            {
                TrollFunctions.SetGravityScale(selectedTrollTarget, 10f);
            }

            GUILayout.EndHorizontal();

            UITheme.Divider(5f);

            UITheme.SectionLabel("Health");

            GUILayout.BeginHorizontal();

            if (UITheme.DrawButton("💉 Damage 10", 28f))
            {
                TrollFunctions.DamagePlayer(selectedTrollTarget, 10f);
            }

            if (UITheme.DrawButton("💉 Damage 50", 28f))
            {
                TrollFunctions.DamagePlayer(selectedTrollTarget, 50f);
            }

            if (UITheme.DrawButton("💀 Kill", 28f))
            {
                TrollFunctions.KillPlayer(selectedTrollTarget);
            }

            if (UITheme.DrawButton("💚 Heal", 28f))
            {
                TrollFunctions.HealPlayer(selectedTrollTarget, 100f);
            }

            GUILayout.EndHorizontal();

            UITheme.Divider(5f);

            UITheme.SectionLabel("Visual");

            GUILayout.BeginHorizontal();

            if (UITheme.DrawButton("👻 Invisible", 28f))
            {
                TrollFunctions.SetInvisible(selectedTrollTarget, true);
                Notification.Info("Insightware", "Visual function", NotificationDuration.med);
            }

            if (UITheme.DrawButton("👻 Visible", 28f))
            {
                TrollFunctions.SetInvisible(selectedTrollTarget, false);
                Notification.Info("Insightware", "Visual function", NotificationDuration.med);
            }

            if (UITheme.DrawButton("📏 Scale 2x", 28f))
            {
                TrollFunctions.SetScale(selectedTrollTarget, 2f);
                Notification.Info("Insightware", "Visual function", NotificationDuration.med);
            }

            if (UITheme.DrawButton("📏 Scale 0.5x", 28f))
            {
                Notification.Info("Insightware", "Visual function", NotificationDuration.med);
                TrollFunctions.SetScale(selectedTrollTarget, 0.5f);
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            if (UITheme.DrawButton("🔄 Flip", 28f))
            {
                TrollFunctions.FlipPlayer(selectedTrollTarget);
            }

            if (UITheme.DrawButton("📏 Reset Scale", 28f))
            {
                TrollFunctions.SetScale(selectedTrollTarget, 1f);
            }

            GUILayout.EndHorizontal();

            UITheme.Divider(5f);

            UITheme.SectionLabel("Emotes");

            GUILayout.BeginHorizontal();

            for (int i = 0; i < Mathf.Min(trollEmoteNames.Length, 4); i++)
            {
                string emote = trollEmoteNames[i];
                if (UITheme.DrawButton(emote, 25f))
                {
                    TrollFunctions.ForceEmoteByName(selectedTrollTarget, emote, 2f);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            for (int i = 4; i < trollEmoteNames.Length; i++)
            {
                string emote = trollEmoteNames[i];
                if (UITheme.DrawButton(emote, 25f))
                {
                    TrollFunctions.ForceEmoteByName(selectedTrollTarget, emote, 2f);
                }
            }
            GUILayout.EndHorizontal();

            UITheme.Divider(5f);

            UITheme.SectionLabel("Nickname");

            GUILayout.BeginHorizontal();

            for (int i = 0; i < Mathf.Min(trollNameSpam.Length, 4); i++)
            {
                string name = trollNameSpam[i];
                if (UITheme.DrawButton(name, 25f))
                {
                    TrollFunctions.ChangeName(selectedTrollTarget, name);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            for (int i = 4; i < trollNameSpam.Length; i++)
            {
                string name = trollNameSpam[i];
                if (UITheme.DrawButton(name, 25f))
                {
                    TrollFunctions.ChangeName(selectedTrollTarget, name);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("🔄 Reset Name", 25f))
            {
                TrollFunctions.ResetName(selectedTrollTarget);
            }
            GUILayout.EndHorizontal();

            UITheme.Divider(5f);

            UITheme.SectionLabel("Combos");

            GUILayout.BeginHorizontal();

            GUI.color = new Color(1f, 0.3f, 0.3f);
            if (UITheme.DrawButton("💥 CHAOS", 35f))
            {
                TrollFunctions.ChaosMode(selectedTrollTarget);
            }
            GUI.color = Color.white;

            GUI.color = new Color(0.3f, 0.7f, 1f);
            if (UITheme.DrawButton("🚀 SPACE", 35f))
            {
                TrollFunctions.SpaceMode(selectedTrollTarget);
            }
            GUI.color = Color.white;

            GUI.color = new Color(1f, 0.8f, 0f);
            if (UITheme.DrawButton("🦘 Super Jump", 35f))
            {
                TrollFunctions.SuperJump(selectedTrollTarget, 100f);
            }
            GUI.color = Color.white;

            GUILayout.EndHorizontal();

            UITheme.Divider(5f);

            UITheme.SectionLabel("Apply to ALL");

            GUILayout.BeginHorizontal();

            GUI.color = new Color(0.3f, 0.8f, 1f);
            if (UITheme.DrawButton("🚀 All Launch", 28f))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.LaunchPlayer(p, 500f));
            }
            GUI.color = Color.white;

            GUI.color = new Color(1f, 0.3f, 0.3f);
            if (UITheme.DrawButton("💀 All Kill", 28f))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.KillPlayer(p));
            }
            GUI.color = Color.white;

            GUI.color = new Color(0.8f, 0.8f, 0f);
            if (UITheme.DrawButton("🎲 All Random", 28f))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.TeleportRandom(p));
            }
            GUI.color = Color.white;

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            if (UITheme.DrawButton("🧊 All Freeze", 28f))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.FreezePlayer(p, true));
            }

            if (UITheme.DrawButton("🧊 All Unfreeze", 28f))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.FreezePlayer(p, false));
            }

            if (UITheme.DrawButton("💚 All Heal", 28f))
            {
                TrollFunctions.ForAllPlayers(p => TrollFunctions.HealPlayer(p, 100f));
            }

            GUILayout.EndHorizontal();

            GUI.DragWindow();
        }

        private void GameWindow(int windowID)
        {

            UITheme.SectionLabel("Monster Control");

            GUILayout.BeginHorizontal();
            if (slowMonsters)
            {
                GUI.color = Color.green;
                if (UITheme.DrawButton("Slow: ON", 35f))
                {
                    slowMonsters = false;
                    SlowAllMonsters(false);
                    logger.LogInfo("Slow Monsters: OFF");
                }
            }
            else
            {
                GUI.color = Color.red;
                if (UITheme.DrawButton("Slow: OFF", 35f))
                {
                    slowMonsters = true;
                    SlowAllMonsters(true);
                    logger.LogInfo("Slow Monsters: ON");
                }
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (freezeMonsters)
            {
                GUI.color = Color.cyan;
                if (UITheme.DrawButton("Freeze: ON", 35f))
                {
                    freezeMonsters = false;
                    FreezeAllMonsters(false);
                    logger.LogInfo("Freeze Monsters: OFF");
                }
            }
            else
            {
                GUI.color = Color.gray;
                if (UITheme.DrawButton("Freeze: OFF", 35f))
                {
                    freezeMonsters = true;
                    FreezeAllMonsters(true);
                    logger.LogInfo("Freeze Monsters: ON");
                }
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            UITheme.Divider(10f);

            UITheme.SectionLabel("Aggression Control");

            GUILayout.BeginHorizontal();
            if (noAggroSelf)
            {
                GUI.color = new Color(0.2f, 0.8f, 0.2f);
                if (UITheme.DrawButton("🛡️ No Aggro Self: ON", 35f))
                {
                    noAggroSelf = false;
                    if (!noAggroAll)
                    {
                        SetNoAggroSelf(false);
                    }
                    else
                    {
                        logger.LogInfo("🛡️ No Aggro Self выключен (но No Aggro All активен)");
                    }
                }
            }
            else
            {
                GUI.color = Color.gray;
                if (UITheme.DrawButton("🛡️ No Aggro Self: OFF", 35f))
                {
                    noAggroSelf = true;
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

            GUILayout.BeginHorizontal();
            if (noAggroAll)
            {
                GUI.color = new Color(0.8f, 0.2f, 0.2f);
                if (UITheme.DrawButton("🚫 No Aggro All: ON", 35f))
                {
                    noAggroAll = false;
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
                if (UITheme.DrawButton("🚫 No Aggro All: OFF", 35f))
                {
                    noAggroAll = true;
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

            UITheme.Divider(5f);

            GUI.color = Color.red;
            if (UITheme.DrawButton("💀 Kill All Monsters", 35f))
            {
                KillAllMonsters();
            }
            GUI.color = Color.white;

            GUI.color = new Color(1f, 0.3f, 0f);
            if (UITheme.DrawButton("🎯 All Mob Aggression (Select Target)", 35f))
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

            GUILayout.BeginHorizontal();
            GUI.color = new Color(0.3f, 0.8f, 1f);
            if (UITheme.DrawButton("✅ Enable All Aggro", 28f))
            {
                EnableAllAggression();
            }
            GUI.color = new Color(1f, 0.5f, 0f);
            if (UITheme.DrawButton("❌ Disable All Aggro", 28f))
            {
                DisableAllAggression();
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            UITheme.Divider(10f);

            UITheme.SectionLabel("Items Control");

            GUI.color = new Color(1f, 0.6f, 0f);
            if (UITheme.DrawButton("🗑️ Destroy All Items", 35f))
            {
                DestroyAllItems();
            }
            GUI.color = Color.white;

            GUI.DragWindow();
        }


        private void DestroyAllItems()
        {
            try
            {
                int destroyedCount = 0;

                // Находим все объекты ItemInstance на сцене
                ItemInstance[] allItems = UnityEngine.Object.FindObjectsOfType<ItemInstance>();

                foreach (ItemInstance item in allItems)
                {
                    if (item == null || item.gameObject == null) continue;

                    // Проверяем, находится ли предмет в руках у игрока
                    bool isHeld = false;

                    try
                    {
                        // Проверяем через holder
                        var holderField = typeof(ItemInstance).GetField("holder",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                        if (holderField != null)
                        {
                            var holder = holderField.GetValue(item);
                            if (holder != null)
                            {
                                isHeld = true;
                                continue; // Пропускаем предмет, если он у кого-то в руках
                            }
                        }

                        // Альтернативная проверка: есть ли у предмета родитель-игрок
                        if (item.transform.parent != null)
                        {
                            string parentName = item.transform.parent.name.ToLower();
                            if (parentName.Contains("player") || parentName.Contains("character") ||
                                parentName.Contains("hand") || parentName.Contains("arm"))
                            {
                                isHeld = true;
                                continue;
                            }
                        }
                    }
                    catch { }

                    if (!isHeld)
                    {
                        try
                        {
                            UnityEngine.Object.Destroy(item.gameObject);
                            destroyedCount++;
                        }
                        catch (Exception ex)
                        {
                            logger.LogWarning($"Не удалось уничтожить предмет: {ex.Message}");
                        }
                    }
                }

                // Находим все объекты Pickup
                Pickup[] allPickups = UnityEngine.Object.FindObjectsOfType<Pickup>();
                int pickupDestroyed = 0;
                int totalDestroyed = destroyedCount + pickupDestroyed;
                logger.LogInfo($"🗑️ Уничтожено предметов: {totalDestroyed} (ItemInstance: {destroyedCount}, Pickup: {pickupDestroyed})");
                Notification.Info("Items", $"Destroyed {totalDestroyed} items", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка уничтожения предметов: {ex.Message}");
            }
        }

        private bool sleepLoopEnabled = false;
        private Player selectedSleepTarget = null;
        private Coroutine sleepLoopCoroutine;
        private void PlayersWindow(int windowID)
        {
            Player[] currentPlayers = allPlayers?.Where(p => p != null && !p.ai).ToArray() ?? new Player[0];
            int playerCount = currentPlayers.Length;

            float playerHeight = 35f;
            float extraHeight = 0f;

            if (selectedPlayer != null)
            {
                extraHeight = 160f;
                if (showNameInput)
                {
                    extraHeight += 70f;
                }
            }

            float listHeight = 40f + (playerCount * playerHeight) + extraHeight;
            listHeight = Mathf.Clamp(listHeight, 80f, 480f);

            float totalHeight = listHeight + 120f;
            totalHeight = Mathf.Clamp(totalHeight, 300f, 600f);
            PlayersMenuRect.height = totalHeight;

            GUILayout.Label($"Players in lobby: {playerCount}", UITheme.Header);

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

                    if (UITheme.DrawButton(buttonText, 30f))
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

                    if (isSelected)
                    {
                        GUILayout.BeginHorizontal();
                        GUILayout.Space(20);

                        if (UITheme.DrawButton("Heal", 25f))
                        {
                            HealPlayer(player);
                        }

                        if (UITheme.DrawButton("Damage", 25f))
                        {
                            DamagePlayer(player, 5f);
                        }

                        if (UITheme.DrawButton("Kill", 25f))
                        {
                            KillPlayer(player);
                        }

                        if (UITheme.DrawButton("Revive", 25f))
                        {
                            RevivePlayer(player);
                        }

                        GUILayout.EndHorizontal();

                        GUILayout.BeginHorizontal();
                        GUILayout.Space(20);

                        if (UITheme.DrawButton("To Me", 25f))
                        {
                            TeleportToMe(player);
                        }

                        if (UITheme.DrawButton("To Him", 25f))
                        {
                            TeleportToHim(player);
                        }

                        if (UITheme.DrawButton("To Dome", 25f))
                        {
                            TeleportSelfToDome();
                        }

                        if (UITheme.DrawButton("Shock", 25f))
                        {
                            ShockPlayer(player);
                        }

                        GUI.color = new Color(1f, 0.8f, 0f);
                        if (UITheme.DrawButton("+1000 MC", 25f))
                        {
                            AddMetaCoinsToPlayer(player, 1000);
                        }
                        GUI.color = Color.white;

                        GUILayout.EndHorizontal();

                        // --- ВСТАВЬТЕ ЭТОТ БЛОК ---
                        GUILayout.BeginHorizontal();
                        GUILayout.Space(20);

                        bool isSleepLoopActive = sleepLoopEnabled && selectedSleepTarget == player;
                        GUI.color = isSleepLoopActive ? Color.green : Color.gray;

                        if (UITheme.DrawButton(isSleepLoopActive ? "🛏️ Sleep: ON" : "🛏️ Sleep: OFF", 25f))
                        {
                            ToggleSleepLoop(player);
                        }

                        GUI.color = Color.white;
                        GUILayout.EndHorizontal();
                        // --- КОНЕЦ БЛОКА ---

                        GUILayout.BeginHorizontal();
                        GUILayout.Space(20);

                        bool isGodmode = IsGodmodeEnabled(player);

                        if (isGodmode)
                        {
                            GUI.color = Color.green;
                            if (UITheme.DrawButton("Godmode: ON", 25f))
                            {
                                ToggleGodmode(player);
                            }
                            GUI.color = Color.white;
                        }
                        else
                        {
                            GUI.color = Color.red;
                            if (UITheme.DrawButton("Godmode: OFF", 25f))
                            {
                                ToggleGodmode(player);
                            }
                            GUI.color = Color.white;
                        }

                        GUILayout.EndHorizontal();

                        GUILayout.BeginHorizontal();
                        GUILayout.Space(20);

                        if (UITheme.DrawButton("📝 Set Nickname", 25f))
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
                            if (UITheme.DrawButton("Reset Name", 25f))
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

                        if (showNameInput && selectedPlayer != null)
                        {
                            GUILayout.BeginHorizontal();
                            GUILayout.Space(30);

                            GUILayout.BeginVertical("box", GUILayout.Width(250));

                            GUILayout.Label($"New nickname for {selectedPlayerName}:", UITheme.Label);

                            GUILayout.BeginHorizontal();

                            nameInputText = GUILayout.TextField(nameInputText, GUILayout.Height(30), GUILayout.Width(170));

                            if (UITheme.DrawButton("Apply", 30f))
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
                            if (UITheme.DrawButton("Close", 25f))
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
                GUILayout.Label("No players found", UITheme.Label);
            }

            GUILayout.EndScrollView();

            UITheme.Divider(5f);

            GUILayout.BeginHorizontal();

            if (UITheme.DrawButton("Heal All", 28f))
            {
                HealAllPlayers();
            }

            if (UITheme.DrawButton("Kill All", 28f))
            {
                KillAllPlayers();
            }

            if (UITheme.DrawButton("Revive All", 28f))
            {
                ReviveAllPlayers();
            }

            if (UITheme.DrawButton("To Dome All", 28f))
            {
                TeleportAllToDome();
            }

            GUI.color = new Color(0.5f, 0.5f, 1f);
            if (UITheme.DrawButton("Sleep All", 28f))
            {
                ForceAllSleep();
            }
            GUI.color = Color.white;

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            GUI.color = new Color(1f, 0.8f, 0f);
            if (UITheme.DrawButton("Add MC All (2000)", 28f))
            {
                AddMetaCoinsToAll(2000);
            }
            GUI.color = Color.white;

            if (UITheme.DrawButton("📝 Set All Names", 28f))
            {
                showNameInputAll = !showNameInputAll;
                if (showNameInputAll)
                {
                    nameInputAllText = "";
                    logger.LogInfo("Opened name input for ALL players");
                }
            }

            if (UITheme.DrawButton("🔄 Reset All Names", 28f))
            {
                NameSpoofer.ResetAllNames();
                logger.LogInfo("Reset ALL names");
            }

            GUILayout.EndHorizontal();

            if (showNameInputAll)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Space(30);

                GUILayout.BeginVertical("box", GUILayout.Width(250));

                GUILayout.Label("Set nickname for ALL players:", UITheme.Label);
                GUILayout.BeginHorizontal();

                nameInputAllText = GUILayout.TextField(nameInputAllText, GUILayout.Height(30), GUILayout.Width(170));

                if (UITheme.DrawButton("Apply All", 30f))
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
                if (UITheme.DrawButton("Close", 25f))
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

        private void SpawnWindow(int windowID)
        {
            for (int i = 0; i < spawnTabs.Length; i++)
            {
                bool isSelected = (spawnTab == i);
                GUI.backgroundColor = isSelected ? UITheme.Accent : Color.gray;

                // Используем UITheme.DrawButton с кастомной высотой
                if (UITheme.DrawButton(spawnTabs[i], 30f))
                {
                    spawnTab = i;
                }

                GUI.backgroundColor = Color.gray;
            }
            GUILayout.Space(10);

            if (spawnTab == 0)
            {
                GUILayout.Label($"Monsters: {monsterList.Length}", UITheme.Header);

                GUI.color = new Color(0.3f, 0.8f, 1f);
                if (UITheme.DrawButton("🔄 Refresh Monster List", 25f))
                {
                    RefreshMonsterList();
                    Notification.Info("Monsters", "Monster list refreshed", NotificationDuration.sh);
                }
                GUI.color = Color.white;
                GUILayout.Space(5);

                monsterScrollPos = GUILayout.BeginScrollView(monsterScrollPos, GUILayout.Width(330), GUILayout.Height(180));

                for (int i = 0; i < monsterList.Length; i++)
                {
                    bool isSelected = selectedMonsterIndex == i;
                    string monsterName = monsterList[i];

                    GUI.backgroundColor = isSelected ? new Color(0.2f, 0.5f, 0.2f) : Color.gray;

                    if (UITheme.DrawButton(monsterName, 28f))
                    {
                        selectedMonsterIndex = i;
                        logger.LogInfo($"Selected monster: {monsterName}");
                    }

                    GUI.backgroundColor = Color.gray;
                }

                GUILayout.EndScrollView();

                GUI.color = Color.red;
                if (UITheme.DrawButton($"Spawn {monsterList[selectedMonsterIndex]}", 35f))
                {
                    SpawnMonster(monsterList[selectedMonsterIndex]);
                }
                GUI.color = Color.white;
            }
            else if (spawnTab == 1)
            {
                GUILayout.Label($"Items: {itemList.Length}", UITheme.Header);

                GUI.color = new Color(0.3f, 0.8f, 1f);
                if (UITheme.DrawButton("🔄 Refresh Item List", 25f))
                {
                    RefreshItemList();
                    Notification.Info("Items", "Item list refreshed", NotificationDuration.sh);
                }
                GUI.color = Color.white;
                GUILayout.Space(5);

                itemsScrollPos = GUILayout.BeginScrollView(itemsScrollPos, GUILayout.Width(330), GUILayout.Height(250));

                for (int i = 0; i < itemList.Length; i++)
                {
                    bool isSelected = selectedItemIndex == i;
                    string itemName = itemList[i];

                    GUI.backgroundColor = isSelected ? new Color(0.2f, 0.5f, 0.2f) : Color.gray;

                    if (UITheme.DrawButton(itemName, 30f))
                    {
                        selectedItemIndex = i;
                        logger.LogInfo($"Selected item: {itemName}");
                    }

                    GUI.backgroundColor = Color.gray;
                }

                GUILayout.EndScrollView();

                GUI.color = Color.yellow;
                if (UITheme.DrawButton($"Spawn {itemList[selectedItemIndex]}", 35f))
                {
                    SpawnItem(itemList[selectedItemIndex]);
                }
                GUI.color = Color.white;
            }
            else if (spawnTab == 2)
            {
                GUILayout.Label($"Hats: {hatNames.Length}", UITheme.Header);

                hatScrollPos = GUILayout.BeginScrollView(hatScrollPos, GUILayout.Width(330), GUILayout.Height(200));

                for (int i = 0; i < hatNames.Length; i++)
                {
                    bool isSelected = selectedHatIndex == i;
                    string hatName = hatNames[i];

                    GUI.backgroundColor = isSelected ? new Color(0.2f, 0.5f, 0.2f) : Color.gray;

                    if (UITheme.DrawButton(hatName, 25f))
                    {
                        selectedHatIndex = i;
                        logger.LogInfo($"Selected hat: {hatName}");
                    }

                    GUI.backgroundColor = Color.gray;
                }

                GUILayout.EndScrollView();

                GUI.color = new Color(1f, 0.8f, 0f);
                if (UITheme.DrawButton($"Give {hatNames[selectedHatIndex]} to me", 35f))
                {
                    GiveHatToPlayer(hatNames[selectedHatIndex], Player.localPlayer);
                }
                GUI.color = Color.white;

                GUI.color = new Color(0.5f, 1f, 0.5f);
                if (UITheme.DrawButton($"Give {hatNames[selectedHatIndex]} to ALL", 35f))
                {
                    GiveHatToAll(hatNames[selectedHatIndex]);
                }
                GUI.color = Color.white;

                GUI.color = Color.red;
                if (UITheme.DrawButton("Remove Hat from me", 30f))
                {
                    RemoveHatFromPlayer(Player.localPlayer);
                }
                GUI.color = Color.white;

                if (UITheme.DrawButton("Remove Hats from ALL", 30f))
                {
                    RemoveHatsFromAll();
                }

                UITheme.Divider(10f);

                UITheme.SectionLabel("Extra Actions");

                GUI.color = new Color(1f, 0.5f, 0f);
                if (UITheme.DrawButton("Unlock ALL Hats", 35f))
                {
                    UnlockAllHats();
                    Notification.Info("Hat", "Unlock all hats", NotificationDuration.sh);
                }
                GUI.color = Color.white;
                bool isMaster = PhotonNetwork.IsMasterClient;
                if (PhotonNetwork.IsMasterClient)
                {
                    GUI.color = new Color(0.3f, 0.8f, 1f);
                    if (UITheme.DrawButton("Restock Shop (Host)", 35f))
                    {
                        ForceRestockShopRPC();
                        if (isMaster == false)
                        {
                            Notification.Info("Insightware", "You must be the lobby host.", NotificationDuration.med);
                        }

                    }
                    GUI.color = Color.white;
                }
                else
                {
                    GUI.color = Color.gray;
                    GUILayout.Button("Restock Shop (Host only)", GUILayout.Height(35));
                    GUI.color = Color.white;
                }

                int hatCount = GetAllHats().Count;
                GUILayout.Label($"Total hats in database: {hatCount}", UITheme.Label);
            }

            GUI.DragWindow();
        }



        /// <summary>
        /// Переключает режим принудительного сна
        /// </summary>
        private void ToggleSleepLoop(Player player)
        {
            if (player == null) return;

            if (sleepLoopEnabled && selectedSleepTarget == player)
            {
                // Выключаем
                sleepLoopEnabled = false;
                selectedSleepTarget = null;
                if (sleepLoopCoroutine != null)
                {
                    StopCoroutine(sleepLoopCoroutine);
                    sleepLoopCoroutine = null;
                }
                logger.LogInfo($"🛏️ Sleep loop OFF для {GetPlayerName(player)}");
                Notification.Info("Sleep", $"Sleep OFF", NotificationDuration.sh);
            }
            else
            {
                // Включаем
                if (sleepLoopCoroutine != null)
                {
                    StopCoroutine(sleepLoopCoroutine);
                    sleepLoopCoroutine = null;
                }
                selectedSleepTarget = player;
                sleepLoopEnabled = true;
                sleepLoopCoroutine = StartCoroutine(SleepLoopCoroutine());
                logger.LogInfo($"🛏️ Sleep loop ON для {GetPlayerName(player)}");
                Notification.Info("Sleep", $"Sleep ON", NotificationDuration.sh);
            }
        }

        /// <summary>
        /// Корутина принудительного сна
        /// </summary>
        private IEnumerator SleepLoopCoroutine()
        {
            while (sleepLoopEnabled && selectedSleepTarget != null)
            {
                // Проверяем валидность цели
                if (selectedSleepTarget == null || selectedSleepTarget.ai || selectedSleepTarget.data == null)
                {
                    StopSleepLoop();
                    yield break;
                }

                // Проверяем жив ли игрок
                if (selectedSleepTarget.data.dead)
                {
                    yield return new WaitForSeconds(1f);
                    continue;
                }

                // Пытаемся уложить спать
                bool success = TryForceSleep(selectedSleepTarget);

                if (!success)
                {
                    // Если не получилось, пробуем альтернативный метод
                    TrySleepAlternative(selectedSleepTarget);
                }

                yield return new WaitForSeconds(0.3f);
            }

            sleepLoopCoroutine = null;
        }

        /// <summary>
        /// Пытается принудительно уложить спать
        /// </summary>
        private bool TryForceSleep(Player player)
        {
            try
            {
                if (player == null) return false;

                // Метод 1: Ищем кровать и укладываем спать
                Bed bed = FindBed();
                if (bed != null)
                {
                    // Телепортируем игрока к кровати
                    Vector3 bedPos = bed.transform.position;
                    bedPos.y += 0.5f;
                    player.transform.position = bedPos;

                    // Укладываем спать
                    bed.RequestSleep(player);
                    logger.LogInfo($"🛏️ {GetPlayerName(player)} уложен спать через Bed");
                    return true;
                }

                // Метод 2: Пытаемся через RPC
                if (player.refs != null && player.refs.view != null)
                {
                    string[] sleepRPCs = new string[] {
                "RPCA_Sleep",
                "RPCA_GoToSleep",
                "RPCA_FallAsleep",
                "RPCA_RequestSleep"
            };

                    foreach (string rpcName in sleepRPCs)
                    {
                        try
                        {
                            var method = player.refs.view.GetType().GetMethod(rpcName);
                            if (method != null)
                            {
                                player.refs.view.RPC(rpcName, RpcTarget.All, new object[0]);
                                logger.LogInfo($"🛏️ {GetPlayerName(player)} уложен спать через RPC: {rpcName}");
                                return true;
                            }
                        }
                        catch { }
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                logger.LogError($"TryForceSleep error: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Альтернативный метод принудительного сна
        /// </summary>
        private void TrySleepAlternative(Player player)
        {
            try
            {
                if (player == null) return;

                // Метод: Ищем компонент сна через рефлексию
                Component[] components = player.GetComponents<Component>();
                foreach (Component comp in components)
                {
                    if (comp == null) continue;

                    string typeName = comp.GetType().Name;
                    if (typeName.Contains("Sleep") || typeName.Contains("Bed") || typeName.Contains("Rest"))
                    {
                        try
                        {
                            // Пытаемся найти метод RequestSleep или Sleep
                            var methods = comp.GetType().GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            foreach (var method in methods)
                            {
                                if (method.Name.Contains("Sleep") || method.Name.Contains("Rest"))
                                {
                                    var parameters = method.GetParameters();
                                    if (parameters.Length == 0)
                                    {
                                        method.Invoke(comp, null);
                                        logger.LogInfo($"🛏️ {GetPlayerName(player)} уложен спать через {comp.GetType().Name}.{method.Name}");
                                        return;
                                    }
                                    else if (parameters.Length == 1 && parameters[0].ParameterType == typeof(Player))
                                    {
                                        method.Invoke(comp, new object[] { player });
                                        logger.LogInfo($"🛏️ {GetPlayerName(player)} уложен спать через {comp.GetType().Name}.{method.Name}");
                                        return;
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }

                // Последний метод: меняем состояние игрока напрямую
                try
                {
                    // Ищем поле isSleeping или sleeping
                    var fields = player.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    foreach (var field in fields)
                    {
                        if (field.Name.ToLower().Contains("sleep") && field.FieldType == typeof(bool))
                        {
                            field.SetValue(player, true);
                            logger.LogInfo($"🛏️ {GetPlayerName(player)} уложен спать через поле {field.Name}");
                            return;
                        }
                    }
                }
                catch { }
            }
            catch (Exception ex)
            {
                logger.LogError($"TrySleepAlternative error: {ex.Message}");
            }
        }

        /// <summary>
        /// Находит кровать
        /// </summary>
        private Bed FindBed()
        {
            try
            {
                Bed[] beds = UnityEngine.Object.FindObjectsOfType<Bed>();
                if (beds != null && beds.Length > 0)
                {
                    // Возвращаем первую попавшуюся кровать
                    return beds[0];
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Останавливает sleep loop
        /// </summary>
        private void StopSleepLoop()
        {
            sleepLoopEnabled = false;
            selectedSleepTarget = null;
            if (sleepLoopCoroutine != null)
            {
                StopCoroutine(sleepLoopCoroutine);
                sleepLoopCoroutine = null;
            }
            logger.LogInfo("🛏️ Sleep loop остановлен");
        }


        // ============================================================
        //  НОВЫЕ ПОЛЯ КЛАССА — добавь рядом с disableRemoveMoney/selectedLevel и т.п.
        // ============================================================
        //
        private int selectedTab = 0;
        private static readonly string[] roomTabNames = { "Lobby", "Economy", "World", "Quota/tasks", "Room" };
        private static readonly Color DangerAccent = new Color(0.82f, 0.32f, 0.32f);
        private float crashArmedUntil = -1f;
        private float crashArmedUntil1 = -1f;// "вооружение" кнопки Crash — требует повторного клика
        //
        // Если используешь UITheme.NotifyWindowOpened() для анимации появления — вызови его там же,
        // где переключаешь RoomMenu на видимый (например, в методе, который открывает окно по хоткею).

        // ============================================================
        //  ЗАМЕНА ДЛЯ RoomWindow — было 750px "простынёй" из 8 секций подряд,
        //  стало: сайдбар с 4 вкладками + контент только активной вкладки.
        // ============================================================

        private void RoomWindow(int windowID)
        {
            RoomMenuRect.width = 760;
            RoomMenuRect.height = 480;

            bool isMaster = PhotonNetwork.IsMasterClient;

            GUILayout.BeginHorizontal();

            // =============================================
            // ===== САЙДБАР =====
            // =============================================
            GUILayout.BeginVertical(GUILayout.Width(150));
            GUILayout.Space(4f);



            for (int i = 0; i < roomTabNames.Length; i++)
               {
                   Color? accent = (i == roomTabNames.Length - 1) ? DangerAccent : (Color?)null;
                if (UITheme.DrawSidebarTab(roomTabNames[i], selectedTab == i, 32f))
                {
                  selectedTab = i;
                }
             }



            GUILayout.FlexibleSpace();
            GUILayout.EndVertical();

            UITheme.Divider(1f);

            // =============================================
            // ===== КОНТЕНТ ВЫБРАННОЙ ВКЛАДКИ =====
            // =============================================
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));

            switch (selectedTab)
            {
                case 0: DrawLobbyTab(isMaster); break;
                case 1: DrawEconomyTab(); break;
                case 2: DrawWorldTab(isMaster); break;
                case 3: DrawDangerTab(); break;
                case 4: DrawRoomTab(isMaster); break;
            }

            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUI.DragWindow();
        }




        // ============================================================
        //  LOBBY — статус лобби + старт/стоп игры
        // ============================================================
        private void DrawLobbyTab(bool isMaster)
        {
            string hostName = GetHostName();
            int playerCount = PhotonNetwork.CurrentRoom?.PlayerCount ?? 0;
            int maxPlayers = PhotonNetwork.CurrentRoom?.MaxPlayers ?? 0;

            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("LOBBY INFO");
            GUILayout.Space(2);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Host: {hostName}", UITheme.Label);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{playerCount}/{maxPlayers}", UITheme.Label);
            GUILayout.EndHorizontal();

            GUILayout.Space(3);
            GUILayout.BeginHorizontal();
            if (isMaster)
            {
                GUI.enabled = false;
                UITheme.DrawButton("You are Host", 28f);
                GUI.enabled = true;
            }
            else
            {
                if (UITheme.DrawButton("Take Host", 28f))
                {
                    TakeHost();
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            UITheme.Divider(5f);

            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("GAME CONTROL");
            GUILayout.Space(2);

            bool isGameStarted = SurfaceNetworkHandler.HasStarted;
            if (isGameStarted)
            {
                if (UITheme.DrawButton("⏹ Stop Game", 28f))
                {
                    StopGame();
                    if (!isMaster) Notification.Info("Insightware", "You must be the lobby host.", NotificationDuration.med);
                }
            }
            else
            {
                if (UITheme.DrawButton("▶ Start Game", 28f))
                {
                    StartGame();
                    if (!isMaster) Notification.Info("Insightware", "You must be the lobby host.", NotificationDuration.med);
                }
            }
            GUILayout.EndVertical();

            UITheme.SectionLabel("Day Manager");

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Current Day: {SurfaceNetworkHandler.RoomStats?.CurrentDay ?? 0}", UITheme.Label);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("-1", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newDay = Mathf.Max(1, SurfaceNetworkHandler.RoomStats.CurrentDay - 1);
                    SurfaceNetworkHandler.RoomStats.SetCurrentDay(newDay);
                    logger.LogInfo($"День уменьшен до: {newDay}");
                }
            }
            if (UITheme.DrawButton("+1", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newDay = SurfaceNetworkHandler.RoomStats.CurrentDay + 1;
                    SurfaceNetworkHandler.RoomStats.SetCurrentDay(newDay);
                    logger.LogInfo($"День увеличен до: {newDay}");
                }
            }
            if (UITheme.DrawButton("+5", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newDay = SurfaceNetworkHandler.RoomStats.CurrentDay + 5;
                    SurfaceNetworkHandler.RoomStats.SetCurrentDay(newDay);
                    logger.LogInfo($"День увеличен до: {newDay}");
                }
            }
            if (UITheme.DrawButton("Reset", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    SurfaceNetworkHandler.RoomStats.SetCurrentDay(1);
                    logger.LogInfo("День сброшен до 1");
                }
            }
            GUILayout.EndHorizontal();
            UITheme.Divider(10f);
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("DISCONNECT ALL PLAYERS", DangerAccent);
            GUILayout.Space(2);

            bool armed = crashArmedUntil > Time.realtimeSinceStartup;
            string crashLabel = armed ? "⚠ Confirm Crash?" : "Crash";

            if (UITheme.DrawButton(crashLabel, 25f))
            {
                if (armed)
                {
                    crashArmedUntil = -1f;
                    KickAllPlayersRPC();
                    Notification.Info("Insightware", "Attempt disconnect...", NotificationDuration.sh);
                }
                else
                {
                    crashArmedUntil = Time.realtimeSinceStartup + 3f; 
                }
            }

            if (armed)
            {
                GUILayout.Label("Нажми ещё раз в течение 3 сек, чтобы подтвердить", UITheme.Label);
            }

            GUILayout.EndVertical();
            UITheme.Divider(10f);
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("Room destroy", DangerAccent);
            GUILayout.Space(2);

            bool armed1 = crashArmedUntil1 > Time.realtimeSinceStartup;
            string crash1Label21 = armed1 ? "⚠ Confirm destroy?" : "Room destroy";

            if (UITheme.DrawButton(crash1Label21, 25f))
            {
                if (armed1)
                {
                    crashArmedUntil1 = -1f;
                    RoomDestroy();
                    Notification.Info("Insightware", "Attempt destroy...", NotificationDuration.sh);
                }
                else
                {
                    crashArmedUntil1 = Time.realtimeSinceStartup + 3f;
                }
            }

            if (armed1)
            {
                GUILayout.Label("Нажми ещё раз в течение 3 сек, чтобы подтвердить", UITheme.Label);
            }

            GUILayout.EndVertical();
            UITheme.Divider(10f);
        }

        // ============================================================
        //  ECONOMY — деньги, мета-монеты, связанные с экономикой тумблеры
        // ============================================================
        private void DrawEconomyTab()
        {
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("MONEY");
            GUILayout.Space(2);
            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("+1000", 25f)) AddMoneyToPlayer(1000);
            if (UITheme.DrawButton("+5000", 25f)) AddMoneyToPlayer(5000);
            if (UITheme.DrawButton("+100000", 25f)) AddMoneyToPlayer(100000);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            UITheme.Divider(5f);

            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("META COINS");
            GUILayout.Space(2);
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
            if (UITheme.DrawButton("+1000", 25f)) AddMetaCoins(1000);
            if (UITheme.DrawButton("+5000", 25f)) AddMetaCoins(5000);
            if (UITheme.DrawButton("+100000", 25f)) AddMetaCoins(100000);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            UITheme.Divider(5f);

            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("HACKS");
            GUILayout.Space(2);

            bool newDisableMoney = UITheme.DrawToggleButton("No Money Lose", disableRemoveMoney, 25f);
            if (newDisableMoney != disableRemoveMoney) disableRemoveMoney = newDisableMoney;

            bool newDisableMC = UITheme.DrawToggleButton("No MC Lose", disableRemoveMC, 25f);
            if (newDisableMC != disableRemoveMC) disableRemoveMC = newDisableMC;

            bool newFreeShop = UITheme.DrawToggleButton("Free Shop", freeShopItems, 25f);
            if (newFreeShop != freeShopItems) freeShopItems = newFreeShop;

            GUILayout.EndVertical();
        }

        // ============================================================
        //  WORLD — время суток, дни, уровень, шар (Diving Bell)
        // ============================================================
        private void DrawWorldTab(bool isMaster)
        {
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("TIME OF DAY");
            GUILayout.Space(2);
            try
            {
                EveningToggler toggler = UnityEngine.Object.FindObjectOfType<EveningToggler>();
                if (toggler != null)
                {
                    string currentTime = "Unknown";
                    if (toggler.day != null && toggler.day.activeSelf)
                        currentTime = "☀ Morning";
                    else if (toggler.evening != null && toggler.evening.activeSelf)
                        currentTime = "🌙 Evening";

                    GUILayout.Label($"Current: {currentTime}", UITheme.Label);
                }
            }
            catch { }
            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("☀ Morning", 28f)) SetTimeOfDay("Morning");
            if (UITheme.DrawButton("🌙 Evening", 28f)) SetTimeOfDay("Evening");
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            UITheme.Divider(5f);

            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("DAYS");
            GUILayout.Space(2);
            GUILayout.Label($"Current: {DayController.GetStatusText()}", UITheme.Label);
            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("-1", 25f)) DayController.AddDaysPerQuota(-1);
            if (UITheme.DrawButton("+1", 25f)) DayController.AddDaysPerQuota(1);
            if (UITheme.DrawButton("+5", 25f)) DayController.AddDaysPerQuota(5);
            if (UITheme.DrawButton("Reset", 25f))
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

            UITheme.Divider(5f);

            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("LEVEL");
            GUILayout.Space(2);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < levelNames.Length; i++)
            {
                if (UITheme.DrawButton(levelNames[i], 28f))
                {
                    selectedLevel = i;
                    SetLevel(i);
                    logger.LogInfo($"Выбран уровень: {levelSceneNames[i]}");
                }
            }
            GUILayout.EndHorizontal();
            string currentLevel = GetCurrentLevelName();
            GUILayout.Label($"Current: {currentLevel}", UITheme.Label);
            GUILayout.EndVertical();

            UITheme.Divider(5f);

            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("DIVING BELL");
            GUILayout.Space(2);

            GUILayout.BeginHorizontal();
            GUILayout.Label(DivingBellController.GetBellStatus(), UITheme.Label);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"Door: {DivingBellController.GetDoorStatus()}", UITheme.Label);
            GUILayout.EndHorizontal();

            GUILayout.Space(3);
            GUILayout.BeginHorizontal();

            if (UITheme.DrawButton("Press Button", 28f))
            {
                DivingBellController.PressButton();
                if (!isMaster) Notification.Info("Insightware", "You must be the lobby host.", NotificationDuration.med);
            }

            if (UITheme.DrawButton("📍 Teleport", 28f))
            {
                TeleportSelfToDome();
                if (!isMaster) Notification.Info("Insightware", "You must be the lobby host.", NotificationDuration.med);
            }

            if (DivingBellController.IsDoorOpen())
            {
                if (UITheme.DrawButton("🚪 Close", 28f)) DivingBellController.CloseDoor();
            }
            else
            {
                if (UITheme.DrawButton("🚪 Open", 28f)) DivingBellController.OpenDoor();
            }

            if (DivingBellController.IsDoorLocked())
            {
                if (UITheme.DrawButton("🔓 Unlock", 28f)) DivingBellController.UnlockDoor();
            }
            else
            {
                if (UITheme.DrawButton("🔒 Lock", 28f)) DivingBellController.LockDoor();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        // ============================================================
        //  DANGER ZONE — деструктивные/необратимые действия, отделены от
        //  всего остального и требуют повторного подтверждения для Crash.
        // ============================================================
        private void DrawDangerTab()
        {
            GUILayout.BeginVertical("box");
            UITheme.SectionLabel("TASK VIEWS");
            GUILayout.Space(2);
            if (UITheme.DrawButton("✅ Complete Quest", 28f))
            {
                ViewsController.CompleteQuest();
            }
            GUILayout.EndVertical();

            UITheme.Divider(5f);

            UITheme.SectionLabel("Quota Manager");

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Current Quota: {SurfaceNetworkHandler.RoomStats?.CurrentQuota ?? 0}", UITheme.Label);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"Target: {SurfaceNetworkHandler.RoomStats?.QuotaToReach ?? 0}", UITheme.Label);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("-100", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newQuota = Mathf.Max(0, SurfaceNetworkHandler.RoomStats.CurrentQuota - 100);
                    SetQuotaValue(newQuota);
                    logger.LogInfo($"Квота уменьшена до: {newQuota}");
                }
            }
            if (UITheme.DrawButton("+100", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newQuota = SurfaceNetworkHandler.RoomStats.CurrentQuota + 100;
                    SetQuotaValue(newQuota);
                    logger.LogInfo($"Квота увеличена до: {newQuota}");
                }
            }
            if (UITheme.DrawButton("+500", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newQuota = SurfaceNetworkHandler.RoomStats.CurrentQuota + 500;
                    SetQuotaValue(newQuota);
                    logger.LogInfo($"Квота увеличена до: {newQuota}");
                }
            }
            if (UITheme.DrawButton("+1000", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newQuota = SurfaceNetworkHandler.RoomStats.CurrentQuota + 1000;
                    SetQuotaValue(newQuota);
                    logger.LogInfo($"Квота увеличена до: {newQuota}");
                }
            }
            if (UITheme.DrawButton("Reset", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    SetQuotaValue(0);
                    logger.LogInfo("Квота сброшена до 0");
                }
            }
            GUILayout.EndHorizontal();

            UITheme.Divider(10f);

            UITheme.SectionLabel("Target Quota");

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("-100", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newTarget = Mathf.Max(0, SurfaceNetworkHandler.RoomStats.QuotaToReach - 100);
                    SetTargetQuotaValue(newTarget);
                    logger.LogInfo($"Целевая квота уменьшена до: {newTarget}");
                }
            }
            if (UITheme.DrawButton("+100", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newTarget = SurfaceNetworkHandler.RoomStats.QuotaToReach + 100;
                    SetTargetQuotaValue(newTarget);
                    logger.LogInfo($"Целевая квота увеличена до: {newTarget}");
                }
            }
            if (UITheme.DrawButton("+500", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newTarget = SurfaceNetworkHandler.RoomStats.QuotaToReach + 500;
                    SetTargetQuotaValue(newTarget);
                    logger.LogInfo($"Целевая квота увеличена до: {newTarget}");
                }
            }
            if (UITheme.DrawButton("+1000", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    int newTarget = SurfaceNetworkHandler.RoomStats.QuotaToReach + 1000;
                    SetTargetQuotaValue(newTarget);
                    logger.LogInfo($"Целевая квота увеличена до: {newTarget}");
                }
            }
            if (UITheme.DrawButton("Reset", 28f))
            {
                if (SurfaceNetworkHandler.RoomStats != null)
                {
                    SurfaceNetworkHandler.RoomStats.CalculateNewQuota(true);
                    ForceUpdateStats();
                    logger.LogInfo("Целевая квота сброшена");
                }
            }
            GUILayout.EndHorizontal();
        }

        private void DrawRoomTab(bool IsMaster)
        {
            UITheme.SectionLabel("Room Settings");

            if (PhotonNetwork.IsMasterClient)
            {
                GUILayout.BeginHorizontal();
                if (UITheme.DrawButton("🔒 Lock Room", 28f))
                {
                    PhotonNetwork.CurrentRoom.IsOpen = false;
                    PhotonNetwork.CurrentRoom.IsVisible = false;
                    Notification.Info("Room", "Room locked!", NotificationDuration.ssh);
                }
                if (UITheme.DrawButton("🔓 Unlock Room", 28f))
                {
                    PhotonNetwork.CurrentRoom.IsOpen = true;
                    PhotonNetwork.CurrentRoom.IsVisible = true;
                    Notification.Info("Room", "Room unlocked!", NotificationDuration.ssh);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (UITheme.DrawButton("👥 Max Players 1", 28f))
                {
                    PhotonNetwork.CurrentRoom.MaxPlayers = 1;
                    Notification.Info("Room", "Max players set to 1!", NotificationDuration.ssh);
                }
                if (UITheme.DrawButton("👥 Max Players 20", 28f))
                {
                    PhotonNetwork.CurrentRoom.MaxPlayers = 20;
                    Notification.Info("Room", "Max players set to 20!", NotificationDuration.ssh);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (UITheme.DrawButton("📛 Change Room Name", 28f))
                {
                    if (PhotonNetwork.CurrentRoom != null)
                    {
                        string newName = "CRASHED_" + UnityEngine.Random.Range(0, 99999).ToString();
                        LobbyController.ChangeRoomName(newName);
                    }
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUI.color = Color.gray;
                GUILayout.Label("⚠️ You must be the HOST for these actions!", UITheme.Label);
                GUI.color = Color.white;
            }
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
            ShowAggroMenu = false;
            ShowTrollMenu = false;
            ShowRaycastMenu = false;
            ShowCrashMenu = false;

            GUI.FocusControl(null);

            logger.LogInfo("🔒 Все меню принудительно закрыты");
        }

        private void SetQuotaValue(int value)
        {
            try
            {
                var stats = SurfaceNetworkHandler.RoomStats;
                if (stats == null) return;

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

        private void SetTargetQuotaValue(int value)
        {
            try
            {
                var stats = SurfaceNetworkHandler.RoomStats;
                if (stats == null) return;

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

        private void ForceUpdateStats()
        {
            try
            {
                var stats = SurfaceNetworkHandler.RoomStats;
                if (stats == null) return;

                MethodInfo updateMethod = typeof(RoomStatsHolder).GetMethod("OnStatsUpdated",
                    BindingFlags.NonPublic | BindingFlags.Instance);

                if (updateMethod != null)
                {
                    updateMethod.Invoke(stats, null);
                }
                else
                {
                    stats.AddMoney(0);
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка обновления статистики: {ex.Message}");
            }
        }

        private bool noAggroEnabled = false;
        private Coroutine noAggroCoroutine;

        private void SetNoAggroSelf(bool enabled)
        {
            noAggroEnabled = enabled;

            if (enabled)
            {
                if (noAggroCoroutine == null)
                    noAggroCoroutine = StartCoroutine(NoAggroLoop());
                logger.LogInfo("🛡️ Агрессия на себя ОТКЛЮЧЕНА");
            }
            else
            {
                if (noAggroCoroutine != null)
                {
                    StopCoroutine(noAggroCoroutine);
                    noAggroCoroutine = null;
                }
                logger.LogInfo("🛡️ Агрессия на себя ВКЛЮЧЕНА");
            }
        }

        private IEnumerator NoAggroLoop()
        {
            var wait = new WaitForSeconds(0.1f); // достаточно часто, чтобы бот не успевал "прицепиться"

            while (noAggroEnabled)
            {
                try
                {
                    int localPlayerId = Player.localPlayer?.refs?.view?.ViewID ?? -1;

                    Player[] monsters = UnityEngine.Object.FindObjectsOfType<Player>()
                        .Where(p => p != null && p.ai)
                        .ToArray();

                    foreach (Player monster in monsters)
                    {
                        MonsterSyncer syncer = monster.GetComponent<MonsterSyncer>();
                        if (syncer == null) continue;

                        FieldInfo botField = typeof(MonsterSyncer).GetField("bot",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        Bot bot = botField?.GetValue(syncer) as Bot;
                        if (bot == null) continue;

                        FieldInfo aggroField = typeof(Bot).GetField("aggro",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        aggroField?.SetValue(bot, false);

                        FieldInfo syncDataField = typeof(Bot).GetField("syncData",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        object syncData = syncDataField?.GetValue(bot);
                        if (syncData != null)
                        {
                            FieldInfo targetPlayerIdField = syncData.GetType().GetField("targetPlayerId",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            if (targetPlayerIdField != null)
                            {
                                int currentTargetId = (int)targetPlayerIdField.GetValue(syncData);
                                if (currentTargetId == localPlayerId)
                                    targetPlayerIdField.SetValue(syncData, -1);
                            }
                        }

                        FieldInfo targetPosField = typeof(MonsterSyncer).GetField("targetPos",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        targetPosField?.SetValue(syncer, Vector3.zero);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning($"NoAggroLoop error: {ex.Message}");
                }

                yield return wait;
            }
        }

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
                                    FieldInfo aggroField = typeof(Bot).GetField("aggro",
                                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                    if (aggroField != null)
                                    {
                                        aggroField.SetValue(bot, !enabled);
                                    }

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

                                            FieldInfo targetPosFieldSync = syncData.GetType().GetField("targetPos",
                                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                            if (targetPosFieldSync != null && targetPosFieldSync.FieldType == typeof(Vector3))
                                            {
                                                targetPosFieldSync.SetValue(syncData, Vector3.zero);
                                            }
                                        }
                                    }

                                    FieldInfo targetPosField = typeof(MonsterSyncer).GetField("targetPos",
                                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                    if (targetPosField != null)
                                    {
                                        targetPosField.SetValue(syncer, Vector3.zero);
                                    }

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

        private void DisableAllAggression()
        {
            noAggroAll = true;
            noAggroSelf = false;
            SetNoAggroAll(true);
        }

        private void EnableAllAggression()
        {
            noAggroAll = false;
            noAggroSelf = false;
            SetNoAggroAll(false);
        }

        private void SlowAllMonsters(bool slow)
        {
            try
            {
                Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
                int count = 0;

                foreach (Player player in players)
                {
                    if (player != null && player.ai)
                    {
                        try
                        {
                            if (slow)
                            {
                                player.refs.view.RPC("RPCA_SlowFor", RpcTarget.All, new object[] { 0.3f, 999f });
                            }
                            else
                            {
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

        private void FreezeAllMonsters(bool freeze)
        {
            try
            {
                Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
                int count = 0;

                foreach (Player player in players)
                {
                    if (player != null && player.ai)
                    {
                        try
                        {
                            if (freeze)
                            {
                                player.refs.view.RPC("RPCA_SlowFor", RpcTarget.All, new object[] { 0.001f, 999f });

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
                                player.refs.view.RPC("RPCA_SlowFor", RpcTarget.All, new object[] { 1f, 0f });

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
                                        bot.SetTargetPlayer(targetPlayer);
                                        logger.LogInfo($"SetTargetPlayer вызван для {monster.name}");

                                        FieldInfo aggroField = typeof(Bot).GetField("aggro",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                                        if (aggroField != null)
                                        {
                                            aggroField.SetValue(bot, true);
                                            logger.LogInfo($"aggro = true для {monster.name}");
                                        }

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

                                        FieldInfo targetPosField = typeof(MonsterSyncer).GetField("targetPos",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                        if (targetPosField != null)
                                        {
                                            targetPosField.SetValue(syncer, targetPlayer.transform.position);
                                        }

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

                try
                {
                    FieldInfo startedField = typeof(SurfaceNetworkHandler).GetField("m_Started",
                        BindingFlags.NonPublic | BindingFlags.Static);

                    if (startedField != null)
                    {
                        startedField.SetValue(null, true);
                        logger.LogInfo("✅ m_Started установлен в true");
                    }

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

                FieldInfo startedField = typeof(SurfaceNetworkHandler).GetField("m_Started",
                    BindingFlags.NonPublic | BindingFlags.Static);

                if (startedField != null)
                {
                    startedField.SetValue(null, false);
                    logger.LogInfo("✅ m_Started установлен в false");
                }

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

        private void SetTimeOfDay(string time)
        {
            try
            {
                logger.LogInfo($"🌅 Попытка смены времени на: {time}");

                EveningToggler[] togglers = UnityEngine.Object.FindObjectsOfType<EveningToggler>();

                if (togglers == null || togglers.Length == 0)
                {
                    logger.LogError("❌ EveningToggler не найден в сцене!");
                    return;
                }

                logger.LogInfo($"Найдено EveningToggler: {togglers.Length}");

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

        private void AddMoneyToPlayer(int money)
        {
            SurfaceNetworkHandler.RoomStats.AddMoney(money);

            string moneyText = money >= 0 ? $"+{money}$" : $"{money}$";
            UserInterface.ShowMoneyNotification("Insightware", moneyText, MoneyCellUI.MoneyCellType.Revenue);
        }

        private void AddMetaCoins(int amount)
        {
            try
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
                        string moneyText = newCoins >= 0 ? $"+{newCoins}$" : $"{newCoins}$";
                        Notification.Info("MC", $"+{amount}  mc", NotificationDuration.sh);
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

        public static void AddMetaCoinsToPlayer(Player player, int amount)
        {
            if (player == null)
            {
                logger.LogError("❌ Игрок не найден!");
                return;
            }

            try
            {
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

                logger.LogWarning($"⚠️ Добавление MC для {GetPlayerName(player)} работает только для локального игрока");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка добавления MC: {ex.Message}");
            }
        }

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

        private string GetHostName()
        {
            try
            {
                if (PhotonNetwork.CurrentRoom == null)
                    return "Не в лобби";

                Photon.Realtime.Player masterClient = PhotonNetwork.CurrentRoom.GetPlayer(PhotonNetwork.CurrentRoom.MasterClientId);

                if (masterClient == null)
                    return "Не найден";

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

                            var isMasterField = typeof(PhotonNetwork).GetField("m_IsMasterClient",
                                BindingFlags.NonPublic | BindingFlags.Static);

                            if (isMasterField != null)
                            {
                                isMasterField.SetValue(null, true);
                            }

                            var playersField = room.GetType().GetField("players",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                            if (playersField != null)
                            {
                                var players = playersField.GetValue(room) as Dictionary<int, Player>;
                                if (players != null)
                                {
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

                MainController.logger.LogError("НЕ УДАЛОСЬ СТАТЬ ХОСТОМ НИ ОДНИМ СПОСОБОМ!");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"КРИТИЧЕСКАЯ ОШИБКА: {ex.Message}");
                MainController.logger.LogError(ex.StackTrace);
            }
        }

        public void ToggleRainbowForPlayer(Player player)
        {
            if (player == null) return;

            bool currentState = RainbowFace.IsPlayerRainbowEnabled(player);
            VisorController.SetRainbowForPlayer(player, !currentState, rainbowSpeed);
        }

        public void UpdateRainbowSpeed(float newSpeed)
        {
            rainbowSpeed = Mathf.Clamp(newSpeed, 0.01f, 1f);
            RainbowFace.Speed = rainbowSpeed;
            logger.LogInfo($"🌈 Скорость радуги: {rainbowSpeed:F2}");
        }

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
                DivingBell divingBell = UnityEngine.Object.FindObjectOfType<DivingBell>();
                if (divingBell != null)
                {
                    Vector3 domePos = divingBell.transform.position;
                    domePos.y += 2f;
                    player.transform.position = domePos;
                    logger.LogInfo($"Teleported {GetPlayerName(player)} to dome");
                    return;
                }

                UseDivingBellButton button = UnityEngine.Object.FindObjectOfType<UseDivingBellButton>();
                if (button != null)
                {
                    Vector3 buttonPos = button.transform.position;
                    buttonPos.y += 2f;
                    player.transform.position = buttonPos;
                    logger.LogInfo($"Teleported {GetPlayerName(player)} to dome button");
                    return;
                }

                GameObject dome = GameObject.FindGameObjectWithTag("DivingBell");
                if (dome != null)
                {
                    Vector3 domePos = dome.transform.position;
                    domePos.y += 2f;
                    player.transform.position = domePos;
                    logger.LogInfo($"Teleported {GetPlayerName(player)} to dome (by tag)");
                    return;
                }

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

        private void ForceAllSleep()
        {
            try
            {
                Bed[] beds = UnityEngine.Object.FindObjectsOfType<Bed>();

                if (beds == null || beds.Length == 0)
                {
                    logger.LogError("❌ Кровати не найдены в сцене!");
                    return;
                }

                Player[] players = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();

                if (players == null || players.Length == 0)
                {
                    logger.LogError("❌ Игроки не найдены!");
                    return;
                }

                logger.LogInfo($"Найдено кроватей: {beds.Length}, игроков: {players.Length}");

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

        private void DamagePlayer(Player player, float damage)
        {
            if (player == null || player.data == null) return;

            try
            {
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
                    if (frozenHealth.ContainsKey(player))
                    {
                        frozenHealth.Remove(player);
                    }
                    logger.LogInfo($"Godmode OFF for {GetPlayerName(player)}");
                }
                else
                {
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

        private void SpawnMonster(string monsterName)
        {
            try
            {
                Type spawnerType = typeof(MonsterSpawner);
                if (spawnerType != null)
                {
                    MethodInfo spawnMethod = spawnerType.GetMethod("SpawnMonster",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                        null, new Type[] { typeof(string) }, null);

                    if (spawnMethod != null)
                    {
                        spawnMethod.Invoke(null, new object[] { monsterName });
                        logger.LogInfo($"Spawned monster: {monsterName} (in front of camera)");
                        return;
                    }

                    MethodInfo spawnMethodWithPos = spawnerType.GetMethod("SpawnMonster",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                        null, new Type[] { typeof(string), typeof(Vector3) }, null);

                    if (spawnMethodWithPos != null)
                    {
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

                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 spawnPos = cam.transform.position + cam.transform.forward * 5f;
                    spawnPos.y += 1f;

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

                Item foundItem = null;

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

        public static List<string> GetAllItemNamesFromDatabase()
        {
            List<string> itemNames = new List<string>();

            try
            {
                var database = ItemDatabase.Instance;
                if (database == null)
                {
                    logger.LogError("❌ ItemDatabase не инициализирован!");
                    return itemNames;
                }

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

        public void SpawnItemByName(string itemName)
        {
            try
            {
                if (Player.localPlayer == null)
                {
                    logger.LogError("LocalPlayer is null");
                    return;
                }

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

                var spawnMethod = typeof(Item).GetMethod("SpawnItem",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

                if (spawnMethod != null)
                {
                    spawnMethod.Invoke(null, new object[] { foundItem });
                    logger.LogInfo($"✅ Предмет '{itemName}' заспавнен!");
                    return;
                }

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

        public static List<string> GetAllMonstersFromGame()
        {
            List<string> monsterNames = new List<string>();

            try
            {
                var spawnerType = Type.GetType("MonsterSpawner, Assembly-CSharp");
                if (spawnerType != null)
                {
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

                if (monsterNames.Count == 0)
                {
                    GameObject[] allPrefabs = Resources.LoadAll<GameObject>("");
                    foreach (GameObject prefab in allPrefabs)
                    {
                        if (prefab != null)
                        {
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

                if (monsterNames.Count == 0)
                {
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

                PhotonView view = shop.GetComponent<PhotonView>();
                if (view == null)
                {
                    logger.LogError("PhotonView не найден на HatShop!");
                    return;
                }

                int newSeed = DateTime.Today.Date.GetHashCode() + UnityEngine.Random.Range(0, 999);

                view.RPC("RPCA_StockShop", RpcTarget.All, new object[] { newSeed });

                logger.LogInfo($"Магазин шляп обновлён через RPC (seed: {newSeed})");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка RPC рестока: {ex.Message}");
            }
        }

        public static string GetHatInfo(Hat hat)
        {
            if (hat == null) return "❌ Шляпа не найдена";

            string name = hat.GetName();
            string rarity = hat.rarity.ToString();
            int price = hat.GetBasePrice();

            return $"{name} | Редкость: {rarity} | Цена: {price} MC";
        }

        private int GetHatIndexByName(string hatName)
        {
            try
            {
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

                Hat[] allHats = Resources.FindObjectsOfTypeAll<Hat>();
                foreach (Hat hat in allHats)
                {
                    if (hat != null)
                    {
                        string name = hat.GetName();
                        if (name == hatName || hat.displayName == hatName)
                        {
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

        private void GiveHatToPlayer(string hatName, Player player)
        {
            if (player == null) return;

            try
            {
                logger.LogInfo($"👒 Попытка выдать шляпу '{hatName}' игроку {GetPlayerName(player)}");

                int hatIndex = GetHatIndexByName(hatName);
                if (hatIndex < 0)
                {
                    logger.LogError($"❌ Шляпа '{hatName}' не найдена в базе!");
                    return;
                }

                logger.LogInfo($"Найден индекс шляпы: {hatIndex}");

                MetaProgressionHandler.UnlockHat(hatIndex);
                logger.LogInfo($"✅ Шляпа '{hatName}' разблокирована (индекс: {hatIndex})");

                player.Call_EquipHat(hatIndex);
                logger.LogInfo($"✅ Шляпа '{hatName}' надета на {GetPlayerName(player)}");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка выдачи шляпы: {ex.Message}");
            }
        }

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

                MetaProgressionHandler.UnlockHat(hatIndex);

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

        private void RemoveHatFromPlayer(Player player)
        {
            if (player == null) return;

            try
            {
                logger.LogInfo($"🗑️ Попытка снять шляпу с игрока {GetPlayerName(player)}");

                player.Call_RemoveHat();
                logger.LogInfo($"✅ Шляпа снята с игрока {GetPlayerName(player)}");
            }
            catch (Exception ex)
            {
                logger.LogError($"❌ Ошибка снятия шляпы: {ex.Message}");
            }
        }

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
                                        FieldInfo targetPosField = typeof(MonsterSyncer).GetField("targetPos",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                        if (targetPosField != null)
                                        {
                                            targetPosField.SetValue(syncer, targetPlayer.transform.position);
                                        }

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

                                        FieldInfo targetPositionField = typeof(Bot).GetField("targetPosition",
                                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                                        if (targetPositionField != null && targetPositionField.FieldType == typeof(Vector3))
                                        {
                                            targetPositionField.SetValue(bot, targetPlayer.transform.position);
                                        }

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
                        }
                    }
                }
            }
            catch { }
        }

        private bool savedCrashState;






        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Insert))
            {
                if (MenuOpen)
                {
                    // Сохраняем состояния всех меню
                    savedEspState = ShowEspMenu;
                    savedSelfState = ShowSelfMenu;
                    savedPlayersState = ShowPlayersMenu;
                    savedVisorState = ShowVisorMenu;
                    savedSpawnState = ShowSpawnMenu;
                    savedRoomState = ShowRoomMenu;
                    savedGameState = ShowGameMenu;
                    savedTrollState = ShowTrollMenu;
                    savedAggroState = ShowAggroMenu;
                    savedRaycastState = ShowRaycastMenu;
                    savedCrashState = ShowCrashMenu;

                    CloseAllMenusForce();
                }
                else
                {
                    // Восстанавливаем состояния всех меню
                    MenuOpen = true;
                    ShowEspMenu = savedEspState;
                    ShowSelfMenu = savedSelfState;
                    ShowPlayersMenu = savedPlayersState;
                    ShowVisorMenu = savedVisorState;
                    ShowSpawnMenu = savedSpawnState;
                    ShowRoomMenu = savedRoomState;
                    ShowTrollMenu = savedTrollState;
                    ShowGameMenu = savedGameState;
                    ShowAggroMenu = savedAggroState;
                    ShowRaycastMenu = savedRaycastState;
                    ShowCrashMenu = savedCrashState;

                    logger.LogInfo($"🔓 Меню открыты. GameMenu: {ShowGameMenu}, CrashMenu: {ShowCrashMenu}");
                }
            }




            if (rayDuplicateEnabled)
            {
                DuplicateController.Update();
            }

            if (rainbowFaceAll || allPlayers?.Any(p => RainbowFace.IsPlayerRainbowEnabled(p)) == true)
            {
                RainbowFace.Update();
            }

            if (noClipEnabled)
            {
                NoClipController.Update();
            }

            if (Input.GetKeyDown(KeyCode.F2))
            {
                ToggleNoClip();
            }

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
                if (!kvp.Value) continue;

                if (player.data == null) continue;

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
                    frozenHealth[player] = player.data.health;
                }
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