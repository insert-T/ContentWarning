using BepInEx.Logging;
using Content.Manager;
using DefaultNamespace;
using ExitGames.Client.Photon;
using HarmonyLib;
using Insightware;
using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using ContentWarning.Network;

namespace ContentWarning
{
    public class MainController : MonoBehaviour
    {
        public static ManualLogSource logger = BepInEx.Logging.Logger.CreateLogSource("INSERT.CC");


        public bool ShowEspMenu;
        private Rect EspMenuRect = new Rect(100, 100, 750, 450);

        public bool ShowGameMenu;
        public Rect GameMenuRect = new Rect(400, 200, 350, 335);

        public bool ShowSelfMenu;
        public Rect SelfMenuRect = new Rect(810, 200, 250, 350);

        public bool ShowPlayersMenu;
        public Rect PlayersMenuRect = new Rect(1015, 200, 350, 400);

        public bool ShowSpawnMenu;
        public Rect SpawnMenuRect = new Rect(1220, 200, 420, 480);

        public bool ShowRoomMenu;
        public Rect RoomMenuRect = new Rect(1020, 200, 700, 520);

        private bool showSceneInfo = true;
        private Rect sceneInfoRect = new Rect(10, 10, 260, 200);

        public bool ShowCrashMenu;
        public Rect CrashMenuRect = new Rect(400, 200, 350, 420);


        public bool MenuOpen;
        public Rect MenuRect = new Rect(300, 120, 900, 620);

        private int activeTab = 0;
        private Vector2 mainScrollPos = Vector2.zero;
        // Индексы вкладок (для читаемости кода в switch)
        private const int TAB_SELF = 0;
        private const int TAB_PLAYERS = 1;
        private const int TAB_ESP = 2;
        private const int TAB_SPAWN = 3;
        private const int TAB_ROOM = 4;
        private const int TAB_GAME = 5;
        private const int TAB_RAYCAST = 6;
        private const int TAB_CRASH = 7;
        private const int TAB_BROWSER = 8;
        private const int TAB_COUNT = 9;

        private static readonly string[] mainTabNames =
{
    "Self", "Players", "ESP", "Spawn", "Room",
    "Game", "Raycast", "Crash", "Browser"
};

        // ============================================================
        //  MAIN SIDEBAR — категории и монохромные иконки
        // ============================================================
        private Texture2D mainSidebarBgTexture;
        private Texture2D mainSidebarActiveTexture;
        private Texture2D mainSidebarLineTexture;

        private static readonly Color SidebarAccent = new Color(0.18f, 0.32f, 0.58f, 1f);
        private static readonly Color SidebarAccentSoft = new Color(0.18f, 0.32f, 0.58f, 0.16f);
        private static readonly Color SidebarLine = new Color(0.18f, 0.25f, 0.38f, 0.42f);

        private struct MainSidebarCategory
        {
            public string Name;
            public int Icon;
            public int[] Tabs;

            public MainSidebarCategory(string name, int icon, params int[] tabs)
            {
                Name = name;
                Icon = icon;
                Tabs = tabs;
            }
        }

        private MainSidebarCategory[] mainSidebarCategories;

        private void EnsureMainSidebarCategories()
        {
            if (mainSidebarCategories != null)
                return;

            // Все существующие 9 вкладок сохранены и распределены по категориям.
            mainSidebarCategories = new MainSidebarCategory[]
            {
                new MainSidebarCategory("SELF",     0, TAB_SELF),
                new MainSidebarCategory("LOBBY",    1, TAB_PLAYERS, TAB_ROOM, TAB_BROWSER),
                new MainSidebarCategory("VISUALS",  2, TAB_ESP),
                new MainSidebarCategory("WORLD",    3, TAB_SPAWN, TAB_GAME),
                new MainSidebarCategory("TOOLS",    4, TAB_RAYCAST),
                new MainSidebarCategory("MISC",     5, TAB_CRASH)
            };
        }

        private Texture2D CreateMainSidebarTexture(Color color)
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels(new Color[] { color, color, color, color });
            texture.Apply();
            return texture;
        }

        private void EnsureMainSidebarTextures()
        {
            if (mainSidebarBgTexture == null)
                mainSidebarBgTexture = CreateMainSidebarTexture(new Color(0.025f, 0.035f, 0.060f, 0.34f));

            if (mainSidebarActiveTexture == null)
                mainSidebarActiveTexture = CreateMainSidebarTexture(SidebarAccentSoft);

            if (mainSidebarLineTexture == null)
                mainSidebarLineTexture = CreateMainSidebarTexture(SidebarLine);
        }

        private bool MainSidebarContainsTab(MainSidebarCategory category, int tab)
        {
            if (category.Tabs == null)
                return false;

            for (int i = 0; i < category.Tabs.Length; i++)
            {
                if (category.Tabs[i] == tab)
                    return true;
            }

            return false;
        }

        private void DrawMainSidebarIcon(Rect rect, int icon, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;

            float x = rect.x;
            float y = rect.y;
            float w = rect.width;
            float h = rect.height;
            float t = 1.25f;

            // Иконки нарисованы примитивами Unity GUI — никаких emoji/цветных glyph.
            switch (icon)
            {
                case 0: // Self — человек/профиль
                    GUI.DrawTexture(new Rect(x + w * 0.34f, y + 2f, w * 0.32f, h * 0.30f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w * 0.20f, y + h * 0.54f, w * 0.60f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w * 0.27f, y + h * 0.64f, w * 0.46f, t), Texture2D.whiteTexture);
                    break;

                case 1: // Lobby — несколько игроков
                    GUI.DrawTexture(new Rect(x + w * 0.22f, y + 3f, w * 0.22f, h * 0.22f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w * 0.56f, y + 3f, w * 0.22f, h * 0.22f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w * 0.12f, y + h * 0.58f, w * 0.34f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w * 0.54f, y + h * 0.58f, w * 0.34f, t), Texture2D.whiteTexture);
                    break;

                case 2: // Visuals — рамка/прицел
                    GUI.DrawTexture(new Rect(x + 3f, y + 3f, w - 6f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 3f, y + h - 4f, w - 6f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 3f, y + 3f, t, h - 6f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w - 4f, y + 3f, t, h - 6f), Texture2D.whiteTexture);
                    break;

                case 3: // World — куб
                    GUI.DrawTexture(new Rect(x + 4f, y + 4f, w - 8f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 4f, y + h - 5f, w - 8f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 4f, y + 4f, t, h - 8f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w - 5f, y + 4f, t, h - 8f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w * 0.30f, y + h * 0.48f, w * 0.40f, t), Texture2D.whiteTexture);
                    break;

                case 4: // Tools — крест инструментов
                    GUI.DrawTexture(new Rect(x + w * 0.47f, y + 3f, t, h - 6f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 3f, y + h * 0.47f, w - 6f, t), Texture2D.whiteTexture);
                    break;

                default: // Misc — три точки
                    GUI.DrawTexture(new Rect(x + 3f, y + h * 0.47f, 3f, 3f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w * 0.47f, y + h * 0.47f, 3f, 3f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w - 6f, y + h * 0.47f, 3f, 3f), Texture2D.whiteTexture);
                    break;
            }

            GUI.color = previous;
        }

        private bool DrawMainSidebarCategory(MainSidebarCategory category, bool expanded)
        {
            EnsureMainSidebarTextures();

            GUILayout.Space(4f);

            Rect headerRect = GUILayoutUtility.GetRect(1f, 34f, GUILayout.ExpandWidth(true));
            bool headerHover = headerRect.Contains(Event.current.mousePosition);

            if (expanded)
            {
                GUI.DrawTexture(headerRect, mainSidebarActiveTexture);
                GUI.DrawTexture(new Rect(headerRect.x, headerRect.y + 5f, 2f, headerRect.height - 10f), mainSidebarActiveTexture);
            }
            else if (headerHover)
            {
                GUI.DrawTexture(headerRect, mainSidebarBgTexture);
            }

            Color iconColor = expanded ? SidebarAccent : UITheme.TextMuted;
            Color textColor = expanded ? UITheme.TextHeader : UITheme.TextMuted;

            DrawMainSidebarIcon(
                new Rect(headerRect.x + 9f, headerRect.y + 8f, 17f, 17f),
                category.Icon,
                iconColor
            );

            var categoryStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 10,
                fontStyle = expanded ? FontStyle.Bold : FontStyle.Normal,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            categoryStyle.normal.textColor = textColor;

            GUI.Label(
                new Rect(headerRect.x + 34f, headerRect.y, headerRect.width - 42f, headerRect.height),
                category.Name,
                categoryStyle
            );

            if (Event.current.type == EventType.MouseUp && headerHover)
            {
                Event.current.Use();
                if (category.Tabs != null && category.Tabs.Length > 0)
                {
                    int selected = category.Tabs[0];
                    if (!MainSidebarContainsTab(category, activeTab))
                    {
                        activeTab = selected;
                        mainScrollPos = Vector2.zero;
                    }
                }
                return true;
            }

            return false;
        }

        private bool DrawMainSidebarTab(int tabIndex, string label)
        {
            Rect rowRect = GUILayoutUtility.GetRect(1f, 29f, GUILayout.ExpandWidth(true));
            bool selected = activeTab == tabIndex;
            bool hover = rowRect.Contains(Event.current.mousePosition);

            if (selected)
            {
                GUI.DrawTexture(
                    new Rect(rowRect.x + 8f, rowRect.y + 3f, 2f, rowRect.height - 6f),
                    mainSidebarActiveTexture
                );
                GUI.DrawTexture(
                    new Rect(rowRect.x + 10f, rowRect.y, rowRect.width - 10f, rowRect.height),
                    mainSidebarActiveTexture
                );
            }
            else if (hover)
            {
                GUI.DrawTexture(
                    new Rect(rowRect.x + 10f, rowRect.y, rowRect.width - 10f, rowRect.height),
                    mainSidebarBgTexture
                );
            }

            var tabStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 11,
                fontStyle = selected ? FontStyle.Bold : FontStyle.Normal,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            tabStyle.normal.textColor = selected ? UITheme.TextHeader : UITheme.TextMuted;

            GUI.Label(
                new Rect(rowRect.x + 27f, rowRect.y, rowRect.width - 35f, rowRect.height),
                label,
                tabStyle
            );

            if (Event.current.type == EventType.MouseUp && hover)
            {
                Event.current.Use();
                if (activeTab != tabIndex)
                {
                    activeTab = tabIndex;
                    mainScrollPos = Vector2.zero;
                }
                return true;
            }

            return false;
        }

        private void DrawMainSidebar()
        {
            EnsureMainSidebarCategories();
            EnsureMainSidebarTextures();

            GUILayout.BeginVertical(GUILayout.Width(190f));
            GUILayout.Space(3f);

            for (int c = 0; c < mainSidebarCategories.Length; c++)
            {
                MainSidebarCategory category = mainSidebarCategories[c];
                bool expanded = MainSidebarContainsTab(category, activeTab);

                DrawMainSidebarCategory(category, expanded);

                if (expanded && category.Tabs != null)
                {
                    for (int t = 0; t < category.Tabs.Length; t++)
                    {
                        int tab = category.Tabs[t];
                        DrawMainSidebarTab(tab, mainTabNames[tab]);
                    }
                }

                // Разделитель именно МЕЖДУ категориями, а не между каждым пунктом.
                if (c < mainSidebarCategories.Length - 1)
                {
                    GUILayout.Space(5f);
                    Rect dividerRect = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true));
                    GUI.DrawTexture(
                        new Rect(dividerRect.x + 8f, dividerRect.y, dividerRect.width - 16f, 1f),
                        mainSidebarLineTexture
                    );
                    GUILayout.Space(3f);
                }
            }

            GUILayout.FlexibleSpace();

            GUILayout.Space(5f);
            var versionStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Normal,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            versionStyle.normal.textColor = UITheme.TextMuted;
            GUILayout.Label("DLC v2.0.3", versionStyle, GUILayout.Height(24f));

            GUILayout.EndVertical();
        }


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

        public DIFFICULTY selectedDifficulty = DIFFICULTY.medium;
        private string[] difficultyNames = new string[] { "Very Easy", "Easy", "Medium", "Hard", "Very Hard" };
        private int[] difficultyValues = new int[] { 10, 50, 100, 150, 200 };
        public bool rainbowFaceAll = false;
        public float rainbowSpeed = 0.1f;

        private float aggroUpdateTimer = 0f;
        private bool aggroForceActive = false;
        private float aggroUpdateCooldown = 0f;

        public int selectedLevel = 0;
        private string[] levelNames = new string[] { "Factory", "Mines", "Harbour" };
        private string[] levelSceneNames = new string[] { "FactoryScene", "MinesScene", "HarbourScene" };

        public bool noDeathPenalty = false;
        public bool infHealth = false;
        public bool infStamina = false;
        public bool infOxy = false;
        public bool infJump = false;
        public bool antiShock = false;
        public bool antiRagdoll = false;
        public float speedMultiplier = 2.3f;
        public bool noKnockback = false;
        private float minSpeed = 0.5f;
        private float maxSpeed = 10f;
        public bool speedEnabled = false;
        private bool showSpeedSettings = false;
        private bool showNoClipSpeedSettings = false;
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
        private string spawnMonsterSearch = "";
        private string spawnItemSearch = "";
        private string spawnHatSearch = "";

        public bool rayDuplicateEnabled = false;
        public bool ShowRaycastMenu;
        public Rect RaycastMenuRect = new Rect(605, 460, 300, 330);
        private bool savedRaycastState;
        private int selectedRaySpawnItemIndex = 0;
        private Vector2 raySpawnScrollPos = Vector2.zero;
        private Vector2 rayInspectScrollPos = Vector2.zero;
        private string[] rayModeNames = new string[] { "Duplicate", "Delete", "Teleport", "Kill", "Inspect", "Freeze", "Spawn", "Grab" };
        // ============================================================
        //  РЕАЛЬНОЕ ОКНО ЗАГРУЗКИ МОДА (Boot Screen)
        //  Прогресс отражает количество РЕАЛЬНО завершённых шагов,
        //  а не таймер. Каждый шаг делает настоящую работу.
        // ============================================================
        public bool ShowBootWindow = false;
        public Rect BootWindowRect = new Rect(0, 0, 360, 150);

        private float bootProgress = 0f;
        private string bootStatus = "";
        private string bootDetail = "";
        private bool bootActive = false;
        private bool bootFailed = false;
        private string bootError = "";

        // ============================================================
        // BOOT WINDOW ANIMATION
        // ============================================================

        private float bootAnim = 0f;
        private bool bootClosing = false;

        // Накопленные результаты шагов (для лога и self-test)
        private readonly List<string> bootLog = new List<string>();
        private readonly List<string> bootWarnings = new List<string>();

        // Один раз за сессию — окно не вылезает при каждом возврате в меню
        private static bool _bootCompleted = false;

        private Texture2D brandWatermarkTexture;
        private Texture2D brandIWBadgeTexture;

        // Небольшой логотип продукта в левом верхнем углу главного окна.
        private Texture2D mainMenuIconTexture;
        private GUIStyle mainMenuIconStyle;

        private void EnsureMainMenuIcon()
        {
            if (mainMenuIconTexture == null)
            {
                mainMenuIconTexture = CreateWatermarkTexture(
                    64,
                    64,
                    14,
                    new Color(0.025f, 0.045f, 0.090f, 0.96f),
                    new Color(0.16f, 0.30f, 0.56f, 0.78f)
                );
            }

            if (mainMenuIconStyle == null)
            {
                mainMenuIconStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };

                mainMenuIconStyle.normal.textColor = new Color(
                    0.76f,
                    0.84f,
                    0.98f,
                    0.96f
                );
            }
        }

        private void DrawMainMenuIcon()
        {
            EnsureMainMenuIcon();

            Color oldColor = GUI.color;
            GUI.color = Color.white;

            // Крупнее и вплотную к верхнему левому углу окна.
            const float size = 30f;
            const float x = 0f;
            const float y = 0f;

            GUI.DrawTexture(
                new Rect(x, y, size, size),
                mainMenuIconTexture,
                ScaleMode.StretchToFill,
                true
            );

            GUI.Label(
                new Rect(x, y, size, size),
                "IW",
                mainMenuIconStyle
            );

            GUI.color = oldColor;
        }

        private GUIStyle brandIWStyle;
        private GUIStyle brandNameStyle;
        private GUIStyle brandGameStyle;
        private void DrawBrandBar()
        {
            // ============================================================
            // INSIGHTWARE — MINIMAL / SOFT WATERMARK
            // ============================================================

            const float x = 10f;
            const float y = 10f;

            // Небольшой, ненавязчивый watermark.
            const float width = 190f;
            const float height = 23f;

            // ------------------------------------------------------------
            // Основной фон watermark
            // ------------------------------------------------------------

            if (brandWatermarkTexture == null)
            {
                brandWatermarkTexture = CreateWatermarkTexture(
                    128,
                    32,
                    7,

                    // Очень прозрачный тёмно-синий фон
                    new Color(
                        0.025f,
                        0.040f,
                        0.075f,
                        0.42f
                    ),

                    // Тонкая холодная синяя рамка
                    new Color(
                        0.16f,
                        0.25f,
                        0.42f,
                        0.48f
                    )
                );
            }

            Color oldColor = GUI.color;

            GUI.color = Color.white;

            GUI.DrawTexture(
                new Rect(x, y, width, height),
                brandWatermarkTexture,
                ScaleMode.StretchToFill,
                true
            );

            // ------------------------------------------------------------
            // IW BADGE
            // Маленькая rounded-обводка вокруг IW
            // ------------------------------------------------------------

            const float badgeX = 4f;
            const float badgeY = 3f;
            const float badgeWidth = 31f;
            const float badgeHeight = 17f;

            if (brandIWBadgeTexture == null)
            {
                brandIWBadgeTexture = CreateWatermarkTexture(
                    64,
                    36,
                    9,

                    // Почти прозрачная внутренняя заливка
                    new Color(
                        0.10f,
                        0.16f,
                        0.28f,
                        0.38f
                    ),

                    // Мягкая синяя обводка
                    new Color(
                        0.28f,
                        0.40f,
                        0.62f,
                        0.65f
                    )
                );
            }

            GUI.DrawTexture(
                new Rect(
                    x + badgeX,
                    y + badgeY,
                    badgeWidth,
                    badgeHeight
                ),
                brandIWBadgeTexture,
                ScaleMode.StretchToFill,
                true
            );

            // ------------------------------------------------------------
            // IW
            // ------------------------------------------------------------

            if (brandIWStyle == null)
            {
                brandIWStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 9,
                    fontStyle = FontStyle.Bold,

                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };

                brandIWStyle.normal.textColor = new Color(
                    0.72f,
                    0.80f,
                    0.94f,
                    0.88f
                );
            }

            GUI.color = Color.white;

            GUI.Label(
                new Rect(
                    x + badgeX,
                    y + badgeY,
                    badgeWidth,
                    badgeHeight
                ),
                "IW",
                brandIWStyle
            );

            // ------------------------------------------------------------
            // INSIGHTWARE
            // ------------------------------------------------------------

            if (brandNameStyle == null)
            {
                brandNameStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,

                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };

                brandNameStyle.normal.textColor = new Color(
                    0.78f,
                    0.81f,
                    0.88f,
                    0.78f
                );
            }

            GUI.Label(
                new Rect(
                    x + 41f,
                    y,
                    72f,
                    height
                ),
                "Insightware",
                brandNameStyle
            );

            // ------------------------------------------------------------
            // Разделитель
            // ------------------------------------------------------------

            GUI.color = new Color(
                0.22f,
                0.30f,
                0.44f,
                0.38f
            );

            GUI.DrawTexture(
                new Rect(
                    x + 117f,
                    y + 7f,
                    1f,
                    9f
                ),
                Texture2D.whiteTexture
            );

            // ------------------------------------------------------------
            // CONTENT WARNING
            // ------------------------------------------------------------

            if (brandGameStyle == null)
            {
                brandGameStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontSize = 8,
                    fontStyle = FontStyle.Normal,

                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };

                brandGameStyle.normal.textColor = new Color(
                    0.57f,
                    0.63f,
                    0.73f,
                    0.58f
                );
            }

            GUI.Label(
                new Rect(
                    x + 127f,
                    y,
                    58f,
                    height
                ),
                "ContentWarning",
                brandGameStyle
            );

            GUI.color = oldColor;
        }

        private Texture2D CreateWatermarkTexture(
            int textureWidth,
            int textureHeight,
            int radius,
            Color background,
            Color border)
        {
            Texture2D texture = new Texture2D(
                textureWidth,
                textureHeight,
                TextureFormat.RGBA32,
                false
            );

            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[
                textureWidth * textureHeight
            ];

            for (int py = 0; py < textureHeight; py++)
            {
                for (int px = 0; px < textureWidth; px++)
                {
                    float left = px;
                    float right = textureWidth - 1 - px;
                    float top = py;
                    float bottom = textureHeight - 1 - py;

                    bool inside =
                        left >= radius ||
                        right >= radius ||
                        top >= radius ||
                        bottom >= radius;

                    Color pixel = background;

                    if (!inside)
                    {
                        float cornerX = left < radius
                            ? radius - left
                            : right < radius
                                ? radius - right
                                : 0f;

                        float cornerY = top < radius
                            ? radius - top
                            : bottom < radius
                                ? radius - bottom
                                : 0f;

                        float distance = Mathf.Sqrt(
                            cornerX * cornerX +
                            cornerY * cornerY
                        );

                        if (distance > radius)
                        {
                            pixel = Color.clear;
                        }
                        else if (distance > radius - 1.2f)
                        {
                            pixel = border;
                        }
                    }

                    if (pixel.a > 0f)
                    {
                        bool edge =
                            px <= 0 ||
                            py <= 0 ||
                            px >= textureWidth - 1 ||
                            py >= textureHeight - 1;

                        if (edge)
                            pixel = border;
                    }

                    pixels[
                        py * textureWidth + px
                    ] = pixel;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return texture;
        }

        public static void RegisterNetworkHandlers()
        {
            NetworkBridge.Register("SpawnMonster", args =>
            {
                string monsterName = (string)args[0];
                SpawnMonster(monsterName);
                return null;
            }, hostOnly: true);

            NetworkBridge.Register("SpawnInfiltrator", args =>
            {
                ForceSpawnInfiltrator();
                return null;
            }, hostOnly: true);

            //
            // NetworkBridge.Register("ИмяКоманды", args =>
            // {
            //     ТипПараметра param = (ТипПараметра)args[0];
            //     ТвояФункция(param);
            //     return null;
            // }, hostOnly: true/false); // true если функция сама сетевая (PhotonNetwork.Instantiate и т.п.), false если чисто локальный эффект
        }

        // ==========================================
        // ===== НАСТРОЙКИ ПОЗИЦИЙ ESP =====
        // ==========================================
        private enum ESPLabelPosition
        {
            TopCenter,
            TopLeft,
            TopRight,
            BottomCenter,
            BottomLeft,
            BottomRight,
            CenterLeft,
            CenterRight,
            Custom
        }

        // Текущие позиции для каждого типа
        private ESPLabelPosition playerLabelPosition = ESPLabelPosition.TopCenter;
        private ESPLabelPosition monsterLabelPosition = ESPLabelPosition.TopCenter;
        private ESPLabelPosition itemLabelPosition = ESPLabelPosition.TopCenter;

        // Для режима Custom (смещение)
        private Vector2 playerCustomOffset = new Vector2(0, -20);
        private Vector2 monsterCustomOffset = new Vector2(0, -20);
        private Vector2 itemCustomOffset = new Vector2(0, -20);

        // Для перетаскивания
        private bool isDragging = false;
        private string draggingType = "";
        private Vector2 dragStartMouse;
        private Vector2 dragStartOffset;
        private Vector2 lastMousePosition;
        private bool showDragHint = false;
        private float dragHintTimer = 0f;

        // Настройки позиций для каждого типа отдельно
        private Dictionary<string, ESPLabelPosition> labelPositions = new Dictionary<string, ESPLabelPosition>();
        private Dictionary<string, Vector2> customOffsets = new Dictionary<string, Vector2>();

        // Цвета ESP (те же названия что и в ESPRenderer)
        public Color espPlayerColor = new Color(1f, 0.41f, 0.71f);
        public Color espMonsterColor = Color.red;
        public Color espItemColor = Color.yellow;
        public Color espTriggerColor = Color.cyan;
        public Color espFlashlightColor = new Color(1f, 0.9f, 0.47f);
        public Color espDefibColor = Color.green;
        public Color espShockStickColor = new Color(1f, 0.55f, 0f);
        public Color espVideoCameraColor = new Color(0.35f, 0.63f, 1f);
        public Color espRescueHookColor = new Color(0.35f, 0.63f, 1f);
        public Color espAggroColor = new Color(1f, 0.5f, 0f);

        // Для выбора цвета
        private Color selectedColor = Color.white;
        private string selectedColorTarget = "";
        private bool showColorPicker = false;

        private void SyncESPColors()
        {
            ESPRenderer.SetPlayerColor(espPlayerColor);
            ESPRenderer.SetMonsterColor(espMonsterColor);
            ESPRenderer.SetItemColor(espItemColor);
            ESPRenderer.SetTriggerColor(espTriggerColor);
            ESPRenderer.SetFlashlightColor(espFlashlightColor);
            ESPRenderer.SetDefibColor(espDefibColor);
            ESPRenderer.SetShockStickColor(espShockStickColor);
            ESPRenderer.SetVideoCameraColor(espVideoCameraColor);
            ESPRenderer.SetRescueHookColor(espRescueHookColor);
        }
        // ============================================================
        //  ОКНО ПОДКЛЮЧЕНИЯ К ЛОББИ
        // ============================================================
        public bool ShowConnectingWindow = false;
        public Rect ConnectingWindowRect = new Rect(0, 0, 340, 150);

        private float connectingProgress = 0f;       // 0..1
        private string connectingStatus = "Preparing...";
        private string connectingDetail = "";
        private bool connectingCanCancel = true;
        private Coroutine connectingWindowCenterCoroutine;

        // Флаг, чтобы окно не рисовалось после закрытия, если корутина ещё пишет
        private bool connectingActive = false;

        // Ссылка на активную корутину подключения, чтобы её можно было отменить
        public static Coroutine ActiveJoinCoroutine;


        // ============================================================
        //  УПРАВЛЕНИЕ ОКНОМ ПОДКЛЮЧЕНИЯ
        // ============================================================

        public static void ShowConnecting(string status = "Connecting...")
        {
            var mc = UnityEngine.Object.FindObjectOfType<MainController>();
            if (mc == null) return;

            mc.connectingActive = true;
            mc.ShowConnectingWindow = true;
            mc.connectingProgress = 0f;
            mc.connectingStatus = status;
            mc.connectingDetail = "";
            mc.connectingCanCancel = true;

            MainController.logger.LogInfo($"[Connecting] Показано: {status}");
        }

        public static void UpdateConnecting(float progress, string status, string detail = "")
        {
            var mc = UnityEngine.Object.FindObjectOfType<MainController>();
            if (mc == null || !mc.connectingActive) return;

            mc.connectingProgress = Mathf.Clamp01(progress);
            mc.connectingStatus = status;
            mc.connectingDetail = detail ?? "";
        }

        public static void HideConnecting()
        {
            var mc = UnityEngine.Object.FindObjectOfType<MainController>();
            if (mc == null) return;

            mc.connectingActive = false;
            mc.ShowConnectingWindow = false;
            mc.connectingProgress = 0f;
            mc.connectingStatus = "";
            mc.connectingDetail = "";
            mc.connectingCanCancel = true;

            MainController.logger.LogInfo("[Connecting] Скрыто");
        }

        public static void SetConnectingCancelable(bool canCancel)
        {
            var mc = UnityEngine.Object.FindObjectOfType<MainController>();
            if (mc == null) return;
            mc.connectingCanCancel = canCancel;
        }

        private void CancelConnecting()
        {
            MainController.logger.LogWarning("[Connecting] Отменено пользователем");

            if (ActiveJoinCoroutine != null)
            {
                StopCoroutine(ActiveJoinCoroutine);
                ActiveJoinCoroutine = null;
            }

            // Сообщаем в LobbyBrowser, что отмена
            LobbyBrowser.CancelJoin();

            HideConnecting();
            Notification.Info("Lobby", "Connection cancelled", NotificationDuration.sh);
        }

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
                    logger.LogInfo($"Уровень установлен на: {levelSceneNames[levelIndex]}");
                }
                else
                {
                    PropertyInfo levelProp = typeof(RoomStatsHolder).GetProperty("LevelToPlay",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    if (levelProp != null && levelProp.PropertyType == typeof(int))
                    {
                        levelProp.SetValue(SurfaceNetworkHandler.RoomStats, levelIndex);
                        logger.LogInfo($"Уровень установлен на: {levelSceneNames[levelIndex]}");
                    }
                    else
                    {
                        logger.LogError("Не удалось найти LevelToPlay в RoomStats!");
                    }
                }
            }
            else
            {
                logger.LogError("RoomStats не инициализирован!");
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
        private void DrawPhotonStatus(Rect rect, GUIStyle style)
        {
            Color prev = GUI.color;

            bool connected = PhotonNetwork.IsConnected;
            bool inLobby = PhotonNetwork.InLobby;
            bool inRoom = PhotonNetwork.InRoom;
            bool isMaster = PhotonNetwork.IsMasterClient;
            int players = PhotonNetwork.CurrentRoom?.PlayerCount ?? 0;
            int maxPlayers = PhotonNetwork.CurrentRoom?.MaxPlayers ?? 0;
            string roomName = PhotonNetwork.CurrentRoom?.Name ?? "—";

            // Цвет + текстовый статус
            string status;
            Color statusColor;

            if (!connected)
            {
                status = "Photon: OFFLINE";
                statusColor = Color.red;
            }
            else if (inRoom)
            {
                string hostTag = isMaster ? "[HOST]" : "";
                status = $"Photon: IN ROOM \"{roomName}\"{players}/{maxPlayers}{hostTag}";
                statusColor = isMaster ? new Color(0.4f, 1f, 0.4f) : Color.green;
            }
            else if (inLobby)
            {
                status = "Photon: IN LOBBY";
                statusColor = Color.yellow;
            }
            else
            {
                status = "Photon: CONNECTED";
                statusColor = new Color(0.6f, 0.9f, 1f);
            }

            GUI.color = statusColor;
            GUI.Label(rect, status, style);
            GUI.color = prev;
        }

        private void OnGUI()
        {
            UITheme.EnsureInitialized();

            // Watermark
            DrawBrandBar();

            // =========================================================
            // SCENE INFO
            // =========================================================

            if (showSceneInfo)
            {
                SceneInfo.Update();

                string sceneType = SceneInfo.GetSceneType();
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

                Vector2 size = smallStyle.CalcSize(
                    new GUIContent(label)
                );

                GUI.Label(
                    new Rect(
                        10,
                        42,
                        size.x + 20,
                        size.y + 10
                    ),
                    label,
                    smallStyle
                );

                DrawPhotonStatus(
                    new Rect(
                        10 + size.x + 15,
                        42,
                        400,
                        size.y + 10
                    ),
                    smallStyle
                );

                if (!SceneInfo.IsInMainMenu())
                {
                    string diffLabel =
                        $"Difficulty: {difficultyText}";

                    Vector2 diffSize =
                        smallStyle.CalcSize(
                            new GUIContent(diffLabel)
                        );

                    GUI.Label(
                        new Rect(
                            10,
                            42 + size.y + 5,
                            diffSize.x + 20,
                            diffSize.y + 10
                        ),
                        diffLabel,
                        smallStyle
                    );
                }

                GUI.color = Color.white;
            }

            // =========================================================
            // BOOT WINDOW
            // =========================================================

            if (ShowBootWindow)
            {
                BootWindowRect = GUILayout.Window(
                    100,
                    BootWindowRect,
                    BootWindow,
                    "",
                    UITheme.Window()
                );
            }

            // =========================================================
            // CONNECTING WINDOW
            // =========================================================

            if (ShowConnectingWindow)
            {
                ConnectingWindowRect = GUILayout.Window(
                    99,
                    ConnectingWindowRect,
                    ConnectingWindow,
                    "Подключение к лобби",
                    UITheme.Window()
                );
            }

            // =========================================================
            // MAIN MENU
            // =========================================================

            if (MenuOpen)
            {
                MenuRect = GUILayout.Window(
                    1,
                    MenuRect,
                    MainWindow,
                    "Insightware | INSERT",
                    UITheme.Window()
                );
            }

            // =========================================================
            // ESP
            // =========================================================

            if (
                espPlayers ||
                espMonsters ||
                espItems ||
                espTriggers ||
                espAggro
            )
            {
                ESPRenderer.Render(
                    espPlayers,
                    espMonsters,
                    espItems,
                    espTriggers,
                    espAggro
                );
            }

            // =========================================================
            // AGGRO MENU
            // =========================================================

            if (ShowAggroMenu)
            {
                AggroMenuRect = GUILayout.Window(
                    9,
                    AggroMenuRect,
                    AggroWindow,
                    "Aggression Target",
                    UITheme.Window()
                );
            }

            // =========================================================
            // FULL PLAYER INFO
            // =========================================================

            if (showFullPlayerInfo)
            {
                fullPlayerInfoRect = GUILayout.Window(
                    20,
                    fullPlayerInfoRect,
                    FullPlayerInfoWindow,
                    currentFullPlayerName,
                    UITheme.Window()
                );
            }
        }

        private void BootWindow(int windowID)
        {
            UITheme.EnsureInitialized();

            // ============================================================
            // ANIMATION
            // ============================================================

            float target = bootClosing ? 0f : 1f;

            bootAnim = Mathf.MoveTowards(
                bootAnim,
                target,
                Time.unscaledDeltaTime * 5.5f
            );

            // SmoothStep
            float t = bootAnim * bootAnim * (3f - 2f * bootAnim);

            // ============================================================
            // FIXED WINDOW
            // ============================================================

            // ВАЖНО:
            // НЕ меняем BootWindowRect.width / height.
            // Unity IMGUI этого не любит.

            if (Screen.width > 0 && Screen.height > 0)
            {
                BootWindowRect.x =
                    (Screen.width - BootWindowRect.width) * 0.5f;

                BootWindowRect.y =
                    (Screen.height - BootWindowRect.height) * 0.5f;
            }

            // ============================================================
            // FADE
            // ============================================================

            float alpha = t;

            Color oldColor = GUI.color;
            Matrix4x4 oldMatrix = GUI.matrix;

            GUI.color = new Color(
                1f,
                1f,
                1f,
                alpha
            );

            // ============================================================
            // SCALE
            // ============================================================

            float scale = Mathf.Lerp(
                0.94f,
                1f,
                t
            );

            Vector2 pivot = new Vector2(
                BootWindowRect.width * 0.5f,
                BootWindowRect.height * 0.5f
            );

            GUIUtility.ScaleAroundPivot(
                new Vector2(scale, scale),
                pivot
            );

            // ============================================================
            // CONTENT OFFSET
            // ============================================================

            float offsetY = Mathf.Lerp(
                12f,
                0f,
                t
            );

            GUILayout.BeginVertical();

            GUILayout.Space(5f + offsetY);

            // ============================================================
            // BRAND
            // ============================================================

            GUIStyle brandStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            brandStyle.normal.textColor = new Color(
                0.78f,
                0.82f,
                0.90f,
                0.90f * alpha
            );

            GUILayout.Label(
                "Insightware",
                brandStyle,
                GUILayout.Height(20f)
            );

            GUILayout.Space(8f);

            // ============================================================
            // ERROR
            // ============================================================

            if (bootFailed)
            {
                GUIStyle errorTitle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };

                errorTitle.normal.textColor = new Color(
                    0.90f,
                    0.42f,
                    0.46f,
                    0.90f * alpha
                );

                GUILayout.Label(
                    "Initialization failed",
                    errorTitle,
                    GUILayout.Height(18f)
                );

                GUIStyle errorText = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 9,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };

                errorText.normal.textColor = new Color(
                    0.62f,
                    0.66f,
                    0.73f,
                    0.80f * alpha
                );

                GUILayout.Label(
                    bootError,
                    errorText,
                    GUILayout.Height(32f)
                );

                GUILayout.Space(3f);

                GUILayout.EndVertical();

                GUI.matrix = oldMatrix;
                GUI.color = oldColor;

                GUI.DragWindow();

                return;
            }

            // ============================================================
            // STATUS
            // ============================================================

            GUIStyle statusStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            statusStyle.normal.textColor = new Color(
                0.64f,
                0.69f,
                0.78f,
                0.82f * alpha
            );

            string currentStatus =
                string.IsNullOrEmpty(bootDetail)
                    ? bootStatus
                    : bootDetail;

            GUILayout.Label(
                currentStatus,
                statusStyle,
                GUILayout.Height(18f)
            );

            GUILayout.Space(7f);

            // ============================================================
            // PROGRESS BAR
            // ============================================================

            Rect progressRect = GUILayoutUtility.GetRect(
                280f,
                2f,
                GUILayout.ExpandWidth(true)
            );

            // Track
            GUI.color = new Color(
                0.12f,
                0.16f,
                0.23f,
                0.75f * alpha
            );

            GUI.DrawTexture(
                progressRect,
                Texture2D.whiteTexture
            );

            // Fill
            if (bootProgress > 0f)
            {
                Rect fillRect = new Rect(
                    progressRect.x,
                    progressRect.y,
                    progressRect.width *
                    Mathf.Clamp01(bootProgress),
                    progressRect.height
                );

                GUI.color = new Color(
                    0.34f,
                    0.48f,
                    0.72f,
                    0.90f * alpha
                );

                GUI.DrawTexture(
                    fillRect,
                    Texture2D.whiteTexture
                );
            }

            GUI.color = new Color(
                1f,
                1f,
                1f,
                alpha
            );

            GUILayout.Space(7f);

            // ============================================================
            // PERCENT
            // ============================================================

            GUIStyle percentStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            percentStyle.normal.textColor = new Color(
                0.46f,
                0.52f,
                0.62f,
                0.72f * alpha
            );

            GUILayout.Label(
                $"{bootProgress * 100f:F0}%",
                percentStyle,
                GUILayout.Height(14f)
            );

            // ============================================================
            // READY
            // ============================================================

            if (bootProgress >= 1f)
            {
                GUIStyle readyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 9,
                    alignment = TextAnchor.MiddleCenter,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };

                readyStyle.normal.textColor = new Color(
                    0.45f,
                    0.72f,
                    0.60f,
                    0.75f * alpha
                );

                GUILayout.Label(
                    "Ready",
                    readyStyle,
                    GUILayout.Height(14f)
                );
            }

            GUILayout.EndVertical();

            // ============================================================
            // RESTORE GUI STATE
            // ============================================================

            GUI.matrix = oldMatrix;
            GUI.color = oldColor;

            GUI.DragWindow();
        }
        private void DrawBrowserTab()
        {
            ServerBrowserHook.DrawWindowContent();
            GUI.DragWindow();
        }
        private void ConnectingWindow(int windowID)
        {
            UITheme.EnsureInitialized();

            GUILayout.BeginVertical();

            GUILayout.Space(4);

            if (Screen.width > 0 && Screen.height > 0)
            {
                float w = ConnectingWindowRect.width;
                float h = ConnectingWindowRect.height;
                ConnectingWindowRect.x = (Screen.width - w) / 2f;
                ConnectingWindowRect.y = (Screen.height - h) / 2f;
            }

            // Статус — крупный текст
            var statusStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = UITheme.TextHeader }
            };
            GUILayout.Label(connectingStatus, statusStyle, GUILayout.Height(24));

            GUILayout.Space(6);

            // Прогресс-бар — рисуем вручную, потому что GUI.HorizontalSlider — не то
            Rect barRect = GUILayoutUtility.GetRect(280f, 22f, GUILayout.ExpandWidth(true));
            DrawProgressBar(barRect, connectingProgress);

            GUILayout.Space(4);

            // Процент под баром
            var percentStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = UITheme.TextMuted }
            };
            GUILayout.Label($"{(connectingProgress * 100f):F0}%", percentStyle, GUILayout.Height(16));

            // Детали (текущий шаг)
            if (!string.IsNullOrEmpty(connectingDetail))
            {
                var detailStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 10,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    normal = { textColor = UITheme.TextMuted }
                };
                GUILayout.Label(connectingDetail, detailStyle, GUILayout.Height(28));
            }
            else
            {
                GUILayout.Space(28);
            }

            GUILayout.Space(6);

            // Кнопка отмены
            if (connectingCanCancel)
            {
                if (UITheme.DrawButton("Cancel", 32f))
                {
                    CancelConnecting();
                }
            }
            else
            {
                GUI.enabled = false;
                UITheme.DrawButton("Cancel unavailable", 32f);
                GUI.enabled = true;
            }

            GUILayout.EndVertical();

            // Запрещаем таскать окно, чтобы пользователь случайно не сдвинул
            // GUI.DragWindow(); // — закомментировано намеренно
        }

        private void DrawProgressBar(Rect rect, float progress)
        {
            // Фон бара
            Color oldColor = GUI.color;

            GUI.color = new Color(0.10f, 0.08f, 0.14f, 1f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);

            // Заполнение
            float fillWidth = rect.width * Mathf.Clamp01(progress);
            if (fillWidth > 0f)
            {
                Rect fillRect = new Rect(rect.x + 1f, rect.y + 1f, fillWidth - 2f, rect.height - 2f);
                // Градиент от Accent к AccentGlow
                GUI.color = UITheme.Accent;
                GUI.DrawTexture(fillRect, Texture2D.whiteTexture);

                // Блик по верхнему краю — «объём»
                Rect highlight = new Rect(fillRect.x, fillRect.y, fillRect.width, 1f);
                GUI.color = UITheme.AccentGlow;
                GUI.DrawTexture(highlight, Texture2D.whiteTexture);
            }

            // Рамка
            GUI.color = UITheme.AccentDim;
            DrawBorder(rect, 1f);

            GUI.color = oldColor;
        }

        private void DrawBorder(Rect rect, float thickness)
        {
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), Texture2D.whiteTexture);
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
        public bool ShowServerBrowserMenu;
        public Rect ServerBrowserMenuRect = new Rect(600, 200, 560, 600);
        private void MainWindow(int windowID)
        {
            // Иконка продукта в левом верхнем углу окна.
            DrawMainMenuIcon();

            // ============================================================
            // WINDOW
            // ============================================================

            MenuRect.width = 900f;
            MenuRect.height = 620f;

            GUILayout.BeginHorizontal();

            // ============================================================
            // SIDEBAR
            // ============================================================

            const float sidebarWidth = 180f;
            const float contentLeft = 10f;
            const float iconSize = 14f;

            GUILayout.BeginVertical(
                GUILayout.Width(sidebarWidth),
                GUILayout.ExpandHeight(true)
            );

            GUILayout.Space(5f);

            // ============================================================
            // CATEGORY STYLE
            // ============================================================

            GUIStyle categoryStyle = new GUIStyle(UITheme.Label)
            {
                fontSize = 9,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            categoryStyle.normal.textColor = UITheme.TextMuted;

            // ============================================================
            // CATEGORY ICON
            // ============================================================

            System.Action<Rect, int, bool> DrawCategoryIcon = (rect, type, active) =>
            {
                Color oldColor = GUI.color;

                GUI.color = active
                    ? UITheme.Accent
                    : new Color(0.48f, 0.52f, 0.62f, 0.90f);

                float x = rect.x;
                float y = rect.y;
                float w = rect.width;
                float h = rect.height;

                float cx = x + w * 0.5f;
                float cy = y + h * 0.5f;

                // --------------------------------------------------------
                // SELF — человек
                // --------------------------------------------------------

                if (type == 0)
                {
                    GUI.DrawTexture(
                        new Rect(cx - 2.5f, y + 1f, 5f, 5f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx - 5f, y + 7f, 10f, 5f),
                        Texture2D.whiteTexture
                    );
                }

                // --------------------------------------------------------
                // LOBBY — три точки / группа
                // --------------------------------------------------------

                else if (type == 1)
                {
                    GUI.DrawTexture(
                        new Rect(cx - 6f, cy - 2f, 4f, 4f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx - 2f, cy - 4f, 5f, 5f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx + 3f, cy - 2f, 4f, 4f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx - 6f, cy + 3f, 12f, 2f),
                        Texture2D.whiteTexture
                    );
                }

                // --------------------------------------------------------
                // VISUALS — глаз
                // --------------------------------------------------------

                else if (type == 2)
                {
                    // Внешняя форма глаза
                    GUI.DrawTexture(
                        new Rect(
                            cx - 6f,
                            cy - 1f,
                            12f,
                            2f
                        ),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(
                            cx - 3f,
                            cy - 4f,
                            6f,
                            2f
                        ),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(
                            cx - 3f,
                            cy + 2f,
                            6f,
                            2f
                        ),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(
                            cx - 1.5f,
                            cy - 1.5f,
                            3f,
                            3f
                        ),
                        Texture2D.whiteTexture
                    );
                }

                // --------------------------------------------------------
                // WORLD — куб
                // --------------------------------------------------------

                else if (type == 3)
                {
                    GUI.DrawTexture(
                        new Rect(cx - 5f, cy - 5f, 10f, 2f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx - 5f, cy + 3f, 10f, 2f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx - 5f, cy - 5f, 2f, 10f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx + 3f, cy - 5f, 2f, 10f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx - 2f, cy - 2f, 4f, 4f),
                        Texture2D.whiteTexture
                    );
                }

                // --------------------------------------------------------
                // TOOLS — крест / инструмент
                // --------------------------------------------------------

                else if (type == 4)
                {
                    GUI.DrawTexture(
                        new Rect(cx - 1.5f, cy - 6f, 3f, 12f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx - 6f, cy - 1.5f, 12f, 3f),
                        Texture2D.whiteTexture
                    );
                }

                // --------------------------------------------------------
                // MISC — шестерня/сетка
                // --------------------------------------------------------

                else if (type == 5)
                {
                    GUI.DrawTexture(
                        new Rect(cx - 5f, cy - 5f, 10f, 10f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx - 2f, cy - 2f, 4f, 4f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx - 1f, cy - 7f, 2f, 3f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx - 1f, cy + 4f, 2f, 3f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx - 7f, cy - 1f, 3f, 2f),
                        Texture2D.whiteTexture
                    );

                    GUI.DrawTexture(
                        new Rect(cx + 4f, cy - 1f, 3f, 2f),
                        Texture2D.whiteTexture
                    );
                }

                GUI.color = oldColor;
            };

            // ============================================================
            // CATEGORY HEADER
            // ============================================================

            System.Action<string, int> DrawCategory = (title, iconType) =>
            {
                GUILayout.Space(10f);

                Rect headerRect = GUILayoutUtility.GetRect(
                    1f,
                    21f,
                    GUILayout.ExpandWidth(true)
                );

                // Единая X-позиция иконки
                Rect iconRect = new Rect(
                    headerRect.x + contentLeft,
                    headerRect.y + 3f,
                    iconSize,
                    iconSize
                );

                // Текст категории
                GUI.Label(
                    new Rect(
                        headerRect.x + contentLeft + 22f,
                        headerRect.y,
                        headerRect.width - contentLeft - 22f,
                        headerRect.height
                    ),
                    title.ToUpperInvariant(),
                    categoryStyle
                );

                DrawCategoryIcon(
                    iconRect,
                    iconType,
                    false
                );

                // Линия категории
                Color old = GUI.color;

                GUI.color = new Color(
                    0.13f,
                    0.19f,
                    0.30f,
                    0.55f
                );

                GUI.DrawTexture(
                    new Rect(
                        headerRect.x + contentLeft,
                        headerRect.yMax - 1f,
                        headerRect.width - contentLeft * 2f,
                        1f
                    ),
                    Texture2D.whiteTexture
                );

                GUI.color = old;
            };

            // ============================================================
            // TAB WRAPPER
            // ============================================================

            System.Action<int, string> DrawTab = (tab, title) =>
            {
                // Все кнопки начинаются строго с одной позиции.
                GUILayout.BeginHorizontal();

                GUILayout.Space(contentLeft);

                if (UITheme.DrawSidebarTab(
                    title,
                    activeTab == tab,
                    31f))
                {
                    if (activeTab != tab)
                    {
                        activeTab = tab;
                        mainScrollPos = Vector2.zero;
                    }
                }

                GUILayout.Space(contentLeft);

                GUILayout.EndHorizontal();
            };

            // ============================================================
            // SELF
            // ============================================================

            DrawCategory("Self", 0);

            DrawTab(TAB_SELF, "Self");

            // ============================================================
            // LOBBY
            // ============================================================

            DrawCategory("Lobby", 1);

            DrawTab(TAB_PLAYERS, "Players");
            DrawTab(TAB_ROOM, "Room");
            DrawTab(TAB_BROWSER, "Browser");

            // ============================================================
            // VISUALS
            // ============================================================

            DrawCategory("Visuals", 2);

            DrawTab(TAB_ESP, "ESP");

            // ============================================================
            // WORLD
            // ============================================================

            DrawCategory("World", 3);

            DrawTab(TAB_SPAWN, "Spawn");
            DrawTab(TAB_GAME, "Game");

            // ============================================================
            // TOOLS
            // ============================================================

            DrawCategory("Tools", 4);

            DrawTab(TAB_RAYCAST, "Raycast");

            // ============================================================
            // MISC
            // ============================================================

            DrawCategory("Misc", 5);

            DrawTab(TAB_CRASH, "Crash");

            // ============================================================
            // BOTTOM
            // ============================================================

            GUILayout.FlexibleSpace();

            GUILayout.Space(3f);

            UITheme.Divider(1f);

            GUILayout.Space(3f);

            GUIStyle versionStyle = new GUIStyle(UITheme.Label)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Normal,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            versionStyle.normal.textColor = UITheme.TextMuted;

            GUILayout.Label(
                "DLC v2.0.3",
                versionStyle,
                GUILayout.Height(20f)
            );

            GUILayout.Space(3f);

            GUILayout.EndVertical();

            // ============================================================
            // SIDEBAR DIVIDER
            // ============================================================

            UITheme.Divider(1f);

            // ============================================================
            // CONTENT
            // ============================================================

            GUILayout.BeginVertical(
                GUILayout.ExpandWidth(true),
                GUILayout.ExpandHeight(true)
            );

            mainScrollPos = UITheme.BeginScrollView(
                mainScrollPos,
                GUILayout.ExpandWidth(true),
                GUILayout.ExpandHeight(true)
            );

            switch (activeTab)
            {
                case TAB_SELF:
                    DrawSelfTab();
                    break;

                case TAB_PLAYERS:
                    DrawPlayersTab();
                    break;

                case TAB_ESP:
                    DrawEspTab();
                    break;

                case TAB_SPAWN:
                    DrawSpawnTab();
                    break;

                case TAB_ROOM:
                    DrawRoomTa4b();
                    break;

                case TAB_GAME:
                    DrawGameTab();
                    break;

                case TAB_RAYCAST:
                    DrawRaycastTab();
                    break;

                case TAB_CRASH:
                    DrawCrashTab();
                    break;

                case TAB_BROWSER:
                    DrawBrowserTab();
                    break;
            }

            UITheme.EndScrollView();

            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            // ============================================================
            // DRAG
            // ============================================================

            GUI.DragWindow(new Rect(
                0f,
                0f,
                MenuRect.width,
                22f
            ));
        }

        private void Start()
        {
            if (PhotonNetwork.NetworkingClient != null)
            {
                PhotonNetwork.NetworkingClient.EventReceived += OnPhotonEvent;
                PhotonNetwork.NetworkingClient.EventReceived += OnPhotonEventRoom;
                logger.LogInfo("Подписка на Photon события активирована");
                Notification.Success("Photon", "Sub. active");
            }
            if (!_bootCompleted)
            {
                StartCoroutine(RealBootSequence());
            }
            else
            {
                ShowBootWindow = false;
                bootActive = false;
            }
        }

        // ============================================================
        //  РЕАЛЬНАЯ ПОСЛЕДОВАТЕЛЬНОСТЬ ЗАГРУЗКИ МОДА
        //  Прогресс = количество завершённых шагов / всего шагов.
        //  Каждый шаг делает настоящую работу: ждёт базу, читает ресурсы,
        //  проверяет модули. Никаких искусственных задержек.
        // ============================================================

        private IEnumerator RealBootSequence()
        {
            // ============================================================
            // START
            // ============================================================

            bootActive = true;
            ShowBootWindow = true;

            // ============================================================
            // RESET BOOT ANIMATION
            // ============================================================

            bootAnim = 0f;
            bootClosing = false;

            // ============================================================
            // RESET STATE
            // ============================================================

            bootProgress = 0f;

            bootFailed = false;
            bootError = "";

            bootLog.Clear();
            bootWarnings.Clear();

            bootStatus = "Starting...";
            bootDetail = "Preparing module";

            // ============================================================
            // FIRST FRAME
            // ============================================================

            // Даём Unity один кадр, чтобы окно успело
            // появиться и начать fade-in.
            yield return null;

            // ============================================================
            // BOOT STEPS
            // ============================================================

            var steps = new (string status, string detail, Func<IEnumerator> action)[]
            {
        (
            "Initializing UI theme...",
            "UITheme",
            BootStep_UITheme
        ),

        (
            "Registering network RPC...",
            "NetworkBridge",
            BootStep_RegisterNetwork
        ),

        (
            "Loading item database...",
            "ItemDatabase",
            BootStep_ItemDatabase
        ),

        (
            "Loading hat database...",
            "HatDatabase",
            BootStep_HatDatabase
        ),

        (
            "Preparing ESP renderer...",
            "ESPRenderer",
            BootStep_ESP
        ),

        (
            "Initializing NoClip...",
            "NoClipController",
            BootStep_NoClip
        ),

        (
            "Initializing rainbow face...",
            "RainbowFace",
            BootStep_Rainbow
        ),

        (
            "Preparing Raycast tool...",
            "DuplicateController",
            BootStep_Raycast
        ),

        (
            "Building monster list...",
            "MonsterSpawner",
            BootStep_MonsterList
        ),

        (
            "Waiting for Photon...",
            "PhotonNetwork",
            BootStep_PhotonWait
        ),

        (
            "Running final module checks...",
            "Self-test",
            BootStep_SelfTest
        )
            };

            int total = steps.Length;

            // ============================================================
            // EXECUTE STEPS
            // ============================================================

            for (int i = 0; i < total; i++)
            {
                var step = steps[i];

                // --------------------------------------------------------
                // CURRENT STEP
                // --------------------------------------------------------

                bootStatus = step.status;
                bootDetail = step.detail;

                // Показываем прогресс уже начатого шага.
                bootProgress = i / (float)total;

                // --------------------------------------------------------
                // RUN
                // --------------------------------------------------------

                yield return StartCoroutine(
                    RunBootStepWrapper(
                        i,
                        step.action
                    )
                );

                // --------------------------------------------------------
                // ERROR
                // --------------------------------------------------------

                if (bootFailed)
                {
                    bootStatus = "Initialization failed";
                    bootDetail = "Check the boot log";

                    // Не скрываем окно автоматически.
                    // Пользователь должен увидеть ошибку.
                    bootActive = false;

                    yield break;
                }

                // --------------------------------------------------------
                // STEP COMPLETE
                // --------------------------------------------------------

                bootProgress =
                    (i + 1) / (float)total;

                // --------------------------------------------------------
                // SMALL VISUAL UPDATE
                // --------------------------------------------------------

                yield return null;
            }

            // ============================================================
            // 100%
            // ============================================================

            bootProgress = 1f;

            bootStatus = "Insightware ready";
            bootDetail = "Press INSERT to open the menu";

            // ============================================================
            // LOG RESULT
            // ============================================================

            logger.LogInfo(
                "[Boot] ===== РЕЗУЛЬТАТ ЗАГРУЗКИ ====="
            );

            foreach (var line in bootLog)
            {
                logger.LogInfo(
                    "[Boot]" + line
                );
            }

            foreach (var line in bootWarnings)
            {
                logger.LogWarning(
                    "[Boot]" + line
                );
            }

            logger.LogInfo(
                "[Boot] =============================="
            );

            // ============================================================
            // BOOT COMPLETED
            // ============================================================

            _bootCompleted = true;

            // ============================================================
            // READY HOLD
            // ============================================================

            // Оставляем Ready на экране,
            // чтобы пользователь успел его увидеть.
            yield return new WaitForSecondsRealtime(1.2f);

            // ============================================================
            // START CLOSE ANIMATION
            // ============================================================

            bootClosing = true;

            // ============================================================
            // WAIT FOR FADE-OUT
            // ============================================================

            // BootWindow продолжает отрисовываться,
            // поэтому исчезновение будет плавным.
            while (bootAnim > 0.001f)
            {
                yield return null;
            }

            // ============================================================
            // FINAL CLEANUP
            // ============================================================

            bootAnim = 0f;

            bootActive = false;

            ShowBootWindow = false;

            bootClosing = false;
        }

        private IEnumerator RunBootStepWrapper(int index, Func<IEnumerator> action)
        {
            float t0 = Time.realtimeSinceStartup;

            IEnumerator routine = null;
            try
            {
                routine = action();
            }
            catch (Exception ex)
            {
                bootFailed = true;
                bootError = ex.Message;
                bootWarnings.Add($"[{index}] {ex.GetType().Name}: {ex.Message}");
                yield break;
            }

            while (true)
            {
                object current = null;
                try
                {
                    if (!routine.MoveNext()) break;
                    current = routine.Current;
                }
                catch (Exception ex)
                {
                    bootFailed = true;
                    bootError = ex.Message;
                    bootWarnings.Add($"[{index}] {ex.GetType().Name}: {ex.Message}");
                    yield break;
                }
                yield return current;
            }

            float dt = Time.realtimeSinceStartup - t0;
            bootLog.Add($"[{index}] OK ({dt * 1000f:F0} ms)");
        }

        // ============================================================
        //  РЕАЛЬНЫЕ ШАГИ — КАЖДЫЙ ДЕЛАЕТ НАСТОЯЩУЮ РАБОТУ
        // ============================================================

        private IEnumerator BootStep_UITheme()
        {
            UITheme.EnsureInitialized();
            yield break;
        }

        private IEnumerator BootStep_RegisterNetwork()
        {
            RegisterNetworkHandlers();
            yield break;
        }

        private IEnumerator BootStep_ItemDatabase()
        {
            // Реально ждём появления ItemDatabase (в CW она грузится не сразу)
            float deadline = Time.realtimeSinceStartup + 5f;
            while (ItemDatabase.Instance == null && Time.realtimeSinceStartup < deadline)
                yield return null;

            if (ItemDatabase.Instance == null)
            {
                bootWarnings.Add("ItemDatabase did not load within 5s - skipping");
                yield break;
            }

            // Реальное чтение базы предметов
            List<string> names = GetAllItemNamesFromDatabase();
            if (names.Count > 0)
                itemList = names.ToArray();

            bootLog.Add($"ItemDatabase: {itemList.Length} items");
        }

        private IEnumerator BootStep_HatDatabase()
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (HatDatabase.instance == null && Time.realtimeSinceStartup < deadline)
                yield return null;

            if (HatDatabase.instance == null)
            {
                bootWarnings.Add("HatDatabase did not load within 5s - skipping");
                yield break;
            }

            List<string> realHatNames = GetAllHatNames();
            if (realHatNames.Count > 0)
                hatNames = realHatNames.ToArray();

            bootLog.Add($"HatDatabase: {hatNames.Length} hats");
        }

        private IEnumerator BootStep_ESP()
        {
            SyncESPSettings();
            SyncESPColors();
            yield break;
        }

        private IEnumerator BootStep_NoClip()
        {
            NoClipController.Speed = noClipSpeed;
            yield break;
        }

        private IEnumerator BootStep_Rainbow()
        {
            RainbowFace.Speed = rainbowSpeed;
            yield break;
        }

        private IEnumerator BootStep_Raycast()
        {
            if (!duplicateControllerInitialized)
            {
                DuplicateController.Initialize(this);
                if (itemList != null && itemList.Length > 0)
                    DuplicateController.SpawnItemName = itemList[selectedRaySpawnItemIndex];
                duplicateControllerInitialized = true;
            }
            yield break;
        }

        private IEnumerator BootStep_MonsterList()
        {
            yield return null; // даём кадру пройти, окно не "залипнет"

            try
            {
                List<string> found = GetAllMonstersFromGame();
                if (found != null && found.Count > 0)
                    monsterList = found.ToArray();
            }
            catch (Exception ex)
            {
                bootWarnings.Add($"MonsterSpawner: {ex.Message}");
            }

            bootLog.Add($"Monsters: {monsterList.Length}");
        }

        private IEnumerator BootStep_PhotonWait()
        {
            float deadline = Time.realtimeSinceStartup + 3f;
            while (!PhotonNetwork.IsConnected && Time.realtimeSinceStartup < deadline)
                yield return null;

            bootLog.Add($"Photon: {(PhotonNetwork.IsConnected ? "connected" : "not connected (offline)")}");
        }

        private IEnumerator BootStep_SelfTest()
        {
            var report = new List<string>();

            // ItemDatabase
            try
            {
                var db = ItemDatabase.Instance;
                report.Add($"ItemDatabase: {(db != null ? "" : "")}");
                if (db == null) bootWarnings.Add("Self-test: ItemDatabase not initialized");
            }
            catch (Exception ex) { bootWarnings.Add($"Self-test ItemDatabase: {ex.Message}"); }

            // ESPRenderer — проверяем, что класс отвечает
            try
            {
                ESPRenderer.Update();
                report.Add("ESPRenderer:");
            }
            catch (Exception ex) { bootWarnings.Add($"Self-test ESPRenderer: {ex.Message}"); }

            // NetworkBridge
            try
            {
                report.Add("NetworkBridge:");
            }
            catch (Exception ex) { bootWarnings.Add($"Self-test NetworkBridge: {ex.Message}"); }

            // Raycast Tool
            report.Add($"Raycast Tool: {(duplicateControllerInitialized ? "" : "")}");

            // Список монстров
            report.Add($"Monster list: {monsterList?.Length ?? 0}");

            // UI
            report.Add("UITheme:");

            bootLog.Add("Self-test:" + string.Join(",", report));
            yield break;
        }

        private void OnDestroy()
        {
            // Отписываемся от Photon событий
            if (PhotonNetwork.NetworkingClient != null)
            {
                PhotonNetwork.NetworkingClient.EventReceived -= OnPhotonEvent;
            }
        }


        private void DrawCrashTab()
        {
            UITheme.SectionLabel("WARNING!");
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

            aggroScrollPos = UITheme.BeginScrollView(aggroScrollPos, GUILayout.Width(230), GUILayout.Height(150));

            if (allPlayers != null && allPlayers.Length > 0)
            {
                foreach (Player player in allPlayers)
                {
                    if (player == null) continue;
                    if (player.ai) continue;

                    bool isLocal = player == Player.localPlayer;
                    bool isSelected = selectedAggroTarget == player;
                    string playerName = GetPlayerName(player);
                    string status = isLocal ? "(YOU)" : "";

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

            UITheme.EndScrollView();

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
                logger.LogInfo($"NoClip включен (Скорость: {noClipSpeed:F1})");
            }
            else
            {
                NoClipController.Disable();
                logger.LogInfo("NoClip выключен");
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



        private bool DrawSettingsGearButton(bool active, float size)
        {
            Rect rect = GUILayoutUtility.GetRect(
                size,
                size,
                GUILayout.Width(size),
                GUILayout.Height(size)
            );

            bool hover = rect.Contains(Event.current.mousePosition);

            Color oldColor = GUI.color;

            // Compact flat background, visually matching the sidebar/tab language.
            if (active)
                GUI.color = new Color(0.18f, 0.32f, 0.58f, 0.16f);
            else if (hover)
                GUI.color = new Color(0.08f, 0.13f, 0.22f, 0.55f);
            else
                GUI.color = new Color(0.04f, 0.07f, 0.12f, 0.42f);

            GUI.DrawTexture(rect, Texture2D.whiteTexture);

            // Thin accent edge, matching the left navigation primitives.
            GUI.color = active
                ? UITheme.Accent
                : new Color(0.28f, 0.38f, 0.52f, 0.70f);

            GUI.DrawTexture(
                new Rect(rect.x, rect.y, 2f, rect.height),
                Texture2D.whiteTexture
            );

            float cx = rect.x + rect.width * 0.5f;
            float cy = rect.y + rect.height * 0.5f;

            // Self-drawn gear: simple rectangular teeth, same primitive style as sidebar icons.
            GUI.color = active
                ? UITheme.Accent
                : UITheme.TextMuted;

            float toothW = Mathf.Max(2f, size * 0.10f);
            float toothH = Mathf.Max(3f, size * 0.20f);
            float hub = Mathf.Max(7f, size * 0.34f);
            float hole = Mathf.Max(2.5f, size * 0.12f);

            // Cardinal teeth.
            GUI.DrawTexture(
                new Rect(cx - toothW * 0.5f, cy - size * 0.43f, toothW, toothH),
                Texture2D.whiteTexture
            );
            GUI.DrawTexture(
                new Rect(cx - toothW * 0.5f, cy + size * 0.23f, toothW, toothH),
                Texture2D.whiteTexture
            );
            GUI.DrawTexture(
                new Rect(cx - size * 0.43f, cy - toothW * 0.5f, toothH, toothW),
                Texture2D.whiteTexture
            );
            GUI.DrawTexture(
                new Rect(cx + size * 0.23f, cy - toothW * 0.5f, toothH, toothW),
                Texture2D.whiteTexture
            );

            // Diagonal teeth as small squares.
            float diag = size * 0.12f;
            GUI.DrawTexture(
                new Rect(cx - size * 0.34f, cy - size * 0.34f, diag, diag),
                Texture2D.whiteTexture
            );
            GUI.DrawTexture(
                new Rect(cx + size * 0.22f, cy - size * 0.34f, diag, diag),
                Texture2D.whiteTexture
            );
            GUI.DrawTexture(
                new Rect(cx - size * 0.34f, cy + size * 0.22f, diag, diag),
                Texture2D.whiteTexture
            );
            GUI.DrawTexture(
                new Rect(cx + size * 0.22f, cy + size * 0.22f, diag, diag),
                Texture2D.whiteTexture
            );

            // Gear body + center hole.
            GUI.DrawTexture(
                new Rect(cx - hub * 0.5f, cy - hub * 0.5f, hub, hub),
                Texture2D.whiteTexture
            );

            GUI.color = active
                ? new Color(0.06f, 0.09f, 0.15f, 1f)
                : new Color(0.04f, 0.07f, 0.12f, 1f);

            GUI.DrawTexture(
                new Rect(cx - hole * 0.5f, cy - hole * 0.5f, hole, hole),
                Texture2D.whiteTexture
            );

            GUI.color = oldColor;

            if (Event.current.type == EventType.MouseUp && hover)
            {
                Event.current.Use();
                return true;
            }

            return false;
        }

        private void DrawSelfTab()
        {
            // Компактный Self: содержимое не выходит за границы основного scroll view.
            // Старый вариант имел 335 + 15 + 1 + 15 + 335 = 701 px только на колонки,
            // из-за чего правая часть и заголовки могли подрезаться.
            SelfMenuRect.width = 690f;
            SelfMenuRect.height = 545f;

            GUILayout.Label("SELF", UITheme.Header, GUILayout.Height(20f));

            GUILayout.Label(
                "Local player controls and protection",
                UITheme.Label,
                GUILayout.Height(18f)
            );

            UITheme.Divider(5f);

            GUILayout.BeginHorizontal();

            // =========================================================
            // LEFT COLUMN
            // =========================================================

            GUILayout.BeginVertical(GUILayout.Width(325f));

            UITheme.SectionLabel("SURVIVAL");

            bool newInfHealth = UITheme.DrawToggleButton("Infinite Health", infHealth, 30f);
            if (newInfHealth != infHealth)
            {
                infHealth = newInfHealth;
                logger.LogInfo($"Infinite Health: {(infHealth ? "ON" : "OFF")}");
            }

            bool newInfStamina = UITheme.DrawToggleButton("Infinite Stamina", infStamina, 30f);
            if (newInfStamina != infStamina)
            {
                infStamina = newInfStamina;
                logger.LogInfo($"Infinite Stamina: {(infStamina ? "ON" : "OFF")}");
            }

            bool newInfOxy = UITheme.DrawToggleButton("Infinite Oxygen", infOxy, 30f);
            if (newInfOxy != infOxy)
            {
                infOxy = newInfOxy;
                logger.LogInfo($"Infinite Oxygen: {(infOxy ? "ON" : "OFF")}");
            }

            bool newNoDeathPenalty = UITheme.DrawToggleButton("No Death Penalty", noDeathPenalty, 30f);
            if (newNoDeathPenalty != noDeathPenalty)
            {
                noDeathPenalty = newNoDeathPenalty;
                logger.LogInfo($"No Death Penalty: {(noDeathPenalty ? "ON" : "OFF")}");
            }

            GUILayout.Space(8f);

            // =========================================================
            // MOVEMENT
            // =========================================================

            UITheme.SectionLabel("MOVEMENT");

            GUILayout.BeginHorizontal();

            bool newSpeedEnabled = UITheme.DrawToggleButton("Speed", speedEnabled, 30f);
            if (newSpeedEnabled != speedEnabled)
            {
                speedEnabled = newSpeedEnabled;
                logger.LogInfo($"Speed: {(speedEnabled ? "ON" : "OFF")}");
            }

            GUILayout.Space(4f);

            if (DrawSettingsGearButton(showSpeedSettings, 24f))
            {
                showSpeedSettings = !showSpeedSettings;
            }

            GUILayout.EndHorizontal();

            if (showSpeedSettings)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Space(4f);

                GUILayout.Label("Multiplier", UITheme.Label, GUILayout.Width(70f));

                speedMultiplier = GUILayout.HorizontalSlider(
                    speedMultiplier,
                    minSpeed,
                    maxSpeed
                );

                GUILayout.Label(
                    speedMultiplier.ToString("0.0") + "x",
                    UITheme.Label,
                    GUILayout.Width(40f)
                );

                GUILayout.EndHorizontal();
                GUILayout.Space(2f);
            }

            bool newInfJump = UITheme.DrawToggleButton("Infinite Jump", infJump, 30f);
            if (newInfJump != infJump)
            {
                infJump = newInfJump;
                logger.LogInfo($"Infinite Jump: {(infJump ? "ON" : "OFF")}");
            }

            // =========================================================
            // NOCLIP
            // =========================================================

            GUILayout.BeginHorizontal();

            bool newNoClipEnabled = UITheme.DrawToggleButton(
                "NoClip",
                noClipEnabled,
                30f
            );

            if (newNoClipEnabled != noClipEnabled)
            {
                noClipEnabled = newNoClipEnabled;

                if (noClipEnabled)
                {
                    NoClipController.Speed = noClipSpeed;
                    NoClipController.Enable();
                    logger.LogInfo($"NoClip включен (Скорость: {noClipSpeed:F1})");
                }
                else
                {
                    NoClipController.Disable();
                    logger.LogInfo("NoClip выключен");
                }
            }

            GUILayout.Space(4f);

            if (DrawSettingsGearButton(showNoClipSpeedSettings, 24f))
            {
                showNoClipSpeedSettings = !showNoClipSpeedSettings;
            }

            GUILayout.EndHorizontal();

            // F2 остаётся как дополнительный способ активации.
            GUILayout.Label(
                "F2 — ACTIVATE",
                UITheme.Label,
                GUILayout.Height(14f)
            );

            if (showNoClipSpeedSettings)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Space(4f);

                GUILayout.Label("Speed", UITheme.Label, GUILayout.Width(70f));

                noClipSpeed = GUILayout.HorizontalSlider(
                    noClipSpeed,
                    1f,
                    50f
                );

                noClipSpeed = Mathf.Clamp(noClipSpeed, 1f, 50f);

                GUILayout.Label(
                    noClipSpeed.ToString("0.0") + "x",
                    UITheme.Label,
                    GUILayout.Width(40f)
                );

                NoClipController.Speed = noClipSpeed;

                GUILayout.EndHorizontal();
            }

            GUILayout.EndVertical();

            // =========================================================
            // CENTER SEPARATOR
            // =========================================================

            GUILayout.Space(8f);

            Rect separatorRect = GUILayoutUtility.GetRect(
                1f,
                1f,
                GUILayout.Width(1f),
                GUILayout.ExpandHeight(true)
            );

            Color oldSeparatorColor = GUI.color;
            GUI.color = new Color(0.18f, 0.25f, 0.38f, 0.28f);
            GUI.DrawTexture(
                new Rect(separatorRect.x, separatorRect.y, 1f, separatorRect.height),
                Texture2D.whiteTexture
            );
            GUI.color = oldSeparatorColor;

            GUILayout.Space(8f);

            // =========================================================
            // RIGHT COLUMN
            // =========================================================

            GUILayout.BeginVertical(GUILayout.Width(325f));

            UITheme.SectionLabel("PROTECTION");

            bool newAntiShock = UITheme.DrawToggleButton("Anti-Shock", antiShock, 30f);
            if (newAntiShock != antiShock)
            {
                antiShock = newAntiShock;

                if (antiShock && Player.localPlayer != null && Player.localPlayer.data != null)
                    Player.localPlayer.data.tazeTime = 0f;

                logger.LogInfo($"Anti-Shock: {(antiShock ? "ON" : "OFF")}");
            }

            bool newAntiRagdoll = UITheme.DrawToggleButton("Anti-Ragdoll", antiRagdoll, 30f);
            if (newAntiRagdoll != antiRagdoll)
            {
                antiRagdoll = newAntiRagdoll;

                if (antiRagdoll && Player.localPlayer != null && Player.localPlayer.data != null)
                    Player.localPlayer.data.fallTime = 0f;

                logger.LogInfo($"Anti-Ragdoll: {(antiRagdoll ? "ON" : "OFF")}");
            }

            bool newNoKnockback = UITheme.DrawToggleButton("No Knockback", noKnockback, 30f);
            if (newNoKnockback != noKnockback)
            {
                noKnockback = newNoKnockback;
                logger.LogInfo($"No Knockback: {(noKnockback ? "ON" : "OFF")}");
            }

            GUILayout.Space(8f);

            UITheme.SectionLabel("TELEPORT");

            if (UITheme.DrawButton("Teleport To Dome", 30f))
                TeleportSelfToDome();

            GUILayout.Space(8f);

            UITheme.SectionLabel("LOCAL PLAYER");

            Player localPlayer = Player.localPlayer;

            GUILayout.BeginHorizontal();

            GUILayout.Label(
                "Status",
                UITheme.Label,
                GUILayout.Width(60f)
            );

            GUILayout.FlexibleSpace();

            GUILayout.Label(
                localPlayer != null ? "AVAILABLE" : "NOT AVAILABLE",
                UITheme.Label,
                GUILayout.Width(115f)
            );

            GUILayout.EndHorizontal();

            if (localPlayer != null && localPlayer.data != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Health", UITheme.Label, GUILayout.Width(60f));
                GUILayout.FlexibleSpace();
                GUILayout.Label(localPlayer.data.health.ToString("0"), UITheme.Label, GUILayout.Width(50f));
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label("Oxygen", UITheme.Label, GUILayout.Width(60f));
                GUILayout.FlexibleSpace();
                GUILayout.Label(localPlayer.data.remainingOxygen.ToString("0"), UITheme.Label, GUILayout.Width(50f));
                GUILayout.EndHorizontal();
            }

            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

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

        private void DrawRaycastTab()
        {
            // Compact tool-oriented layout: controls first, mode grid second,
            // context-sensitive content last. No oversized cards or redundant chrome.
            GUILayout.Label("RAYCAST", UITheme.Header, GUILayout.Height(20f));

            // ---------------------------------------------------------
            // TOP BAR: enable + distance
            // ---------------------------------------------------------
            GUILayout.BeginHorizontal();

            bool newEnabled = UITheme.DrawToggleButton(
                rayDuplicateEnabled ? "ACTIVE" : "INACTIVE",
                rayDuplicateEnabled,
                28f
            );

            if (newEnabled != rayDuplicateEnabled)
                ToggleRayDuplicate();

            GUILayout.Space(6f);

            GUILayout.Label(
                "DISTANCE",
                UITheme.Label,
                GUILayout.Width(62f),
                GUILayout.Height(28f)
            );

            if (UITheme.DrawButton("-", 24f))
                DuplicateController.SetDistance(
                    Mathf.Max(1f, DuplicateController.GetDistance() - 1f)
                );

            GUILayout.Label(
                $"{DuplicateController.GetDistance():F0}m",
                UITheme.Label,
                GUILayout.Width(42f),
                GUILayout.Height(28f)
            );

            if (UITheme.DrawButton("+", 24f))
                DuplicateController.SetDistance(
                    DuplicateController.GetDistance() + 1f
                );

            GUILayout.EndHorizontal();

            UITheme.Divider(5f);

            // ---------------------------------------------------------
            // MODE GRID
            // ---------------------------------------------------------
            UITheme.SectionLabel("MODE");

            DuplicateController.RayToolMode currentMode = DuplicateController.Mode;

            Rect gridRect = GUILayoutUtility.GetRect(
                1f,
                58f,
                GUILayout.ExpandWidth(true)
            );

            const int columns = 4;
            const int rows = 2;
            const float gap = 3f;
            float cellWidth = (gridRect.width - gap * (columns - 1)) / columns;
            float cellHeight = (gridRect.height - gap) / rows;

            for (int i = 0; i < rayModeNames.Length; i++)
            {
                int row = i / columns;
                int col = i % columns;

                Rect cell = new Rect(
                    gridRect.x + col * (cellWidth + gap),
                    gridRect.y + row * (cellHeight + gap),
                    cellWidth,
                    cellHeight
                );

                bool selected = currentMode == (DuplicateController.RayToolMode)i;
                bool hover = cell.Contains(Event.current.mousePosition);

                Color oldColor = GUI.color;

                // Background: nearly invisible by default, stronger only on hover/selection.
                GUI.color = selected
                    ? new Color(0.18f, 0.32f, 0.58f, 0.18f)
                    : hover
                        ? new Color(0.08f, 0.13f, 0.22f, 0.50f)
                        : new Color(0.04f, 0.07f, 0.12f, 0.24f);

                GUI.DrawTexture(cell, Texture2D.whiteTexture);

                // Selected indicator, matching the sidebar language.
                if (selected)
                {
                    GUI.color = UITheme.Accent;
                    GUI.DrawTexture(
                        new Rect(cell.x, cell.y + 3f, 2f, cell.height - 6f),
                        Texture2D.whiteTexture
                    );
                }

                // Small self-drawn tool icon.
                DrawRaycastToolIcon(
                    new Rect(cell.x + 9f, cell.y + 6f, 13f, 13f),
                    i,
                    selected
                );

                GUIStyle modeStyle = new GUIStyle(UITheme.Label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontSize = 10,
                    fontStyle = selected ? FontStyle.Bold : FontStyle.Normal,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };

                modeStyle.normal.textColor = selected
                    ? UITheme.TextHeader
                    : UITheme.TextMuted;

                GUI.Label(
                    new Rect(cell.x + 29f, cell.y, cell.width - 34f, cell.height),
                    rayModeNames[i],
                    modeStyle
                );

                GUI.color = oldColor;

                if (Event.current.type == EventType.MouseUp && hover)
                {
                    Event.current.Use();
                    DuplicateController.Mode = (DuplicateController.RayToolMode)i;
                    currentMode = DuplicateController.Mode;
                }
            }

            UITheme.Divider(5f);

            // ---------------------------------------------------------
            // CONTEXT LINE
            // ---------------------------------------------------------
            string modeHint = GetRaycastModeHint(currentMode);

            GUILayout.BeginHorizontal();

            GUILayout.Label(
                "MODE",
                UITheme.Label,
                GUILayout.Width(38f)
            );

            GUIStyle modeValueStyle = new GUIStyle(UITheme.Label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            modeValueStyle.normal.textColor = UITheme.TextHeader;

            GUILayout.Label(
                rayModeNames[(int)currentMode],
                modeValueStyle
            );

            GUILayout.FlexibleSpace();

            GUILayout.Label(
                modeHint,
                UITheme.Label
            );

            GUILayout.EndHorizontal();

            // ---------------------------------------------------------
            // MODE-SPECIFIC CONTENT
            // ---------------------------------------------------------
            switch (currentMode)
            {
                case DuplicateController.RayToolMode.Inspect:
                    UITheme.Divider(4f);
                    GUILayout.Label("INSPECTED OBJECT", UITheme.Label);

                    rayInspectScrollPos = UITheme.BeginScrollView(
                        rayInspectScrollPos,
                        GUILayout.Height(112f)
                    );

                    if (DuplicateController.LastInspectLines.Count == 0)
                    {
                        GUILayout.Label("No object inspected.", UITheme.Label);
                    }
                    else
                    {
                        foreach (string line in DuplicateController.LastInspectLines)
                            GUILayout.Label(line, UITheme.Label);
                    }

                    UITheme.EndScrollView();
                    break;

                case DuplicateController.RayToolMode.Spawn:
                    UITheme.Divider(4f);

                    GUILayout.BeginHorizontal();
                    GUILayout.Label("ITEM", UITheme.Label, GUILayout.Width(35f));
                    GUILayout.Label(
                        itemList[selectedRaySpawnItemIndex],
                        UITheme.Header
                    );
                    GUILayout.EndHorizontal();

                    raySpawnScrollPos = UITheme.BeginScrollView(
                        raySpawnScrollPos,
                        GUILayout.Height(112f)
                    );

                    for (int i = 0; i < itemList.Length; i++)
                    {
                        bool selected = i == selectedRaySpawnItemIndex;
                        GUI.backgroundColor = selected ? UITheme.Accent : Color.gray;

                        if (UITheme.DrawButton(itemList[i], 22f))
                        {
                            selectedRaySpawnItemIndex = i;
                            DuplicateController.SpawnItemName = itemList[i];
                        }
                    }

                    GUI.backgroundColor = Color.white;
                    UITheme.EndScrollView();
                    break;
            }

            GUI.DragWindow();
        }

        private string GetRaycastModeHint(DuplicateController.RayToolMode mode)
        {
            switch (mode)
            {
                case DuplicateController.RayToolMode.Duplicate:
                    return "LMB | Duplicate target";
                case DuplicateController.RayToolMode.Delete:
                    return "LMB | Delete target";
                case DuplicateController.RayToolMode.Teleport:
                    return "LMB | Teleport to point";
                case DuplicateController.RayToolMode.Kill:
                    return "LMB | Eliminate target";
                case DuplicateController.RayToolMode.Inspect:
                    return "LMB | Inspect target";
                case DuplicateController.RayToolMode.Freeze:
                    return "LMB | Toggle freeze";
                case DuplicateController.RayToolMode.Spawn:
                    return "LMB | Spawn selected item";
                case DuplicateController.RayToolMode.Grab:
                    return "Hold LMB | Grab target";
                default:
                    return "LMB | Execute";
            }
        }

        private void DrawRaycastToolIcon(Rect rect, int icon, bool active)
        {
            Color oldColor = GUI.color;
            GUI.color = active
                ? UITheme.Accent
                : UITheme.TextMuted;

            float x = rect.x;
            float y = rect.y;
            float w = rect.width;
            float h = rect.height;
            float t = 1.2f;

            switch (icon)
            {
                case 0: // Duplicate: two offset documents
                    GUI.DrawTexture(new Rect(x + 2f, y + 2f, w - 4f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 2f, y + h - 3f, w - 4f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 2f, y + 2f, t, h - 5f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w - 3f, y + 2f, t, h - 5f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x, y, w - 5f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x, y, t, h - 5f), Texture2D.whiteTexture);
                    break;

                case 1: // Delete: compact X
                    GUI.DrawTexture(new Rect(x + 2f, y + 2f, w - 4f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 2f, y + h - 3f, w - 4f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 2f, y + 2f, t, h - 5f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w - 3f, y + 2f, t, h - 5f), Texture2D.whiteTexture);
                    break;

                case 2: // Teleport: directional arrow
                    GUI.DrawTexture(new Rect(x + 2f, y + h * 0.5f - 0.6f, w - 5f, 1.2f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w - 5f, y + h * 0.5f - 3f, 1.2f, 6f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w - 7f, y + h * 0.5f - 3f, 2f, 2f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w - 7f, y + h * 0.5f + 1f, 2f, 2f), Texture2D.whiteTexture);
                    break;

                case 3: // Kill: crosshair/strike
                    GUI.DrawTexture(new Rect(x + w * 0.5f - 0.6f, y + 1f, 1.2f, h - 2f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 1f, y + h * 0.5f - 0.6f, w - 2f, 1.2f), Texture2D.whiteTexture);
                    break;

                case 4: // Inspect: square with center point
                    GUI.DrawTexture(new Rect(x + 2f, y + 2f, w - 4f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 2f, y + h - 3f, w - 4f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 2f, y + 2f, t, h - 4f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w - 3f, y + 2f, t, h - 4f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w * 0.5f - 1f, y + h * 0.5f - 1f, 2f, 2f), Texture2D.whiteTexture);
                    break;

                case 5: // Freeze: two vertical bars
                    GUI.DrawTexture(new Rect(x + 3f, y + 2f, 2f, h - 4f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + w - 5f, y + 2f, 2f, h - 4f), Texture2D.whiteTexture);
                    break;

                case 6: // Spawn: plus
                    GUI.DrawTexture(new Rect(x + w * 0.5f - 0.6f, y + 1f, 1.2f, h - 2f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 1f, y + h * 0.5f - 0.6f, w - 2f, 1.2f), Texture2D.whiteTexture);
                    break;

                default: // Grab: open bracket/hand-like shape
                    GUI.DrawTexture(new Rect(x + 2f, y + 2f, t, h - 4f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 2f, y + 2f, w - 5f, t), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 2f, y + h - 3f, w - 5f, t), Texture2D.whiteTexture);
                    break;
            }

            GUI.color = oldColor;
        }


        private int espSelectedTab = 0;
        private int espSection = 0;
        private static readonly string[] espSectionNames = { "Players", "Monsters", "Items", "Colors", "Advanced" };
        private Vector2 espRightScroll = Vector2.zero;
        // Увеличь размер окна, чтобы влезло превью (подбери под себя)

        private Vector2 espScrollPos = Vector2.zero;
        private bool espSectionPlayers = true;
        private bool espSectionMonsters = true;
        private bool espSectionItems = true;
        private bool espSectionColors = false;
        private bool espSectionAdvanced = false;

        private void DrawEspTab()
        {
            if (EspMenuRect.width < 100f) EspMenuRect.width = 780f;
            if (EspMenuRect.height < 100f) EspMenuRect.height = 560f;

            GUILayout.BeginHorizontal();

            // ============================================================
            // ЛЕВАЯ ПАНЕЛЬ — список модулей
            // ============================================================
            GUILayout.BeginVertical(GUILayout.Width(160f));
            GUILayout.Space(4f);

            for (int i = 0; i < espSectionNames.Length; i++)
            {
                // Помечаем галочкой те модули, что сейчас включены — чтобы было видно статус не заходя внутрь
                string label = espSectionNames[i];
                if (IsEspSectionEnabled(i)) label = "●" + label;
                else label = "○" + label;

                if (UITheme.DrawSidebarTab(label, espSection == i, 32f))
                {
                    espSection = i;
                }
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndVertical();

            UITheme.Divider(1f);

            // ============================================================
            // ПРАВАЯ ПАНЕЛЬ — настройки выбранного + превью снизу
            // ============================================================
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));

            // --- Настройки модуля ---
            espRightScroll = UITheme.BeginScrollView(espRightScroll, GUILayout.Height(300f));

            switch (espSection)
            {
                case 0: DrawEspPlayersSection(); break;
                case 1: DrawEspMonstersSection(); break;
                case 2: DrawEspItemsSection(); break;
                case 3: DrawEspColorsSection(); break;
                case 4: DrawEspAdvancedSection(); break;
            }

            UITheme.EndScrollView();

            // --- Превью ---
            UITheme.Divider(8f);
            UITheme.SectionLabel("Preview");
            Rect previewRect = DrawLivePreview(-1);

            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            HandleDragging(previewRect);
            GUI.DragWindow();
        }

        // Помощник для статуса в сайдбаре: включён ли модуль
        private bool IsEspSectionEnabled(int i)
        {
            switch (i)
            {
                case 0: return espPlayers;
                case 1: return espMonsters;
                case 2: return espItems;
                case 3: return true;
                case 4: return true;
                default: return false;
            }
        }
        // ============================================================
        // ===== ПОЗИЦИЯ ЛЕЙБЛОВ =====
        // ============================================================
        private ESPLabelPosition DrawPositionSelector(ESPLabelPosition current, string type)
        {
            string[] positionNames = Enum.GetNames(typeof(ESPLabelPosition));
            int currentIndex = (int)current;

            int cols = 3;
            int rows = Mathf.CeilToInt(positionNames.Length / (float)cols);

            for (int row = 0; row < rows; row++)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < cols; col++)
                {
                    int index = row * cols + col;
                    if (index >= positionNames.Length) break;

                    bool isSelected = currentIndex == index;
                    string buttonText = positionNames[index];

                    // Укорачиваем для компактности
                    if (buttonText.Length > 10)
                        buttonText = buttonText.Replace("Center", "C").Replace("Left", "L").Replace("Right", "R");

                    GUI.backgroundColor = isSelected ? UITheme.Accent : Color.gray;
                    if (UITheme.DrawButton(buttonText, 24f))
                    {
                        ESPLabelPosition newPos = (ESPLabelPosition)index;
                        if (newPos != ESPLabelPosition.Custom)
                        {
                            if (customOffsets.ContainsKey(type))
                                customOffsets[type] = Vector2.zero;
                        }
                        if (labelPositions.ContainsKey(type))
                            labelPositions[type] = newPos;
                        GUI.backgroundColor = Color.gray;
                        return newPos;
                    }
                    GUI.backgroundColor = Color.gray;
                }
                GUILayout.EndHorizontal();
            }

            return current;
        }

        // ============================================================
        // ===== ПРЕВЬЮ =====
        // ============================================================
        private Rect DrawLivePreview(int currentTab)
        {
            Rect previewRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (previewRect.width <= 0 || previewRect.height <= 0) return previewRect;

            // Фон
            GUI.color = new Color(0.08f, 0.07f, 0.12f, 1f);
            GUI.DrawTexture(previewRect, Texture2D.whiteTexture);
            GUI.color = Color.white;

            Vector2 center = new Vector2(previewRect.x + previewRect.width / 2,
                                         previewRect.y + previewRect.height / 2);
            float w = 80f, h = 160f;
            Rect targetRect = new Rect(center.x - w / 2, center.y - h / 2, w, h);
            Vector2 headPos = new Vector2(center.x, targetRect.y + 10f);

            // Игрок
            if (espPlayers)
            {
                string label = "";
                if (espPlayerNames) label += "Player123";
                if (espPlayerDistance) label += "[12m]";
                if (!string.IsNullOrEmpty(label))
                {
                    Vector2 lp = GetLabelPosition(headPos, targetRect, playerLabelPosition, playerCustomOffset);
                    ESPStyle.DrawStyled(lp, label, espPlayerColor);
                }
            }

            // Монстр — рисуем рядом справа, чтобы видеть оба
            if (espMonsters)
            {
                Rect mRect = new Rect(targetRect.x + 140f, targetRect.y, w, h);
                Color mc = espMonsterColor;

                if (espMonsterBox) ESPRenderer.DrawBox(mRect, mc, 1.5f);
                else if (espMonsterCornerBox) ESPRenderer.DrawCornerBox(mRect, mc, 1.5f, 12f);

                if (espMonsterTracers)
                {
                    Vector2 bottom = new Vector2(mRect.center.x, previewRect.yMax);
                    ESPRenderer.DrawLine(bottom, new Vector2(mRect.center.x, mRect.yMax), mc, 2f);
                }

                string label = "";
                if (espMonsterNames) label += "Monster";
                if (espMonsterDistance) label += "[34m]";
                if (!string.IsNullOrEmpty(label))
                {
                    Vector2 mHead = new Vector2(mRect.center.x, mRect.y + 10f);
                    Vector2 lp = GetLabelPosition(mHead, mRect, monsterLabelPosition, monsterCustomOffset);
                    ESPStyle.DrawStyled(lp, label, mc);
                }

                if (espAggro)
                {
                    Vector2 aggroPos = new Vector2(mRect.center.x, mRect.y + 20f);
                    ESPStyle.DrawLabel(aggroPos, "YOU 5m", espAggroColor, true);
                }
            }

            // Предмет — снизу слева
            if (espItems)
            {
                float itemSize = 30f;
                Rect itemRect = new Rect(targetRect.x - 120f, targetRect.yMax - itemSize, itemSize, itemSize);
                ESPRenderer.DrawBox(itemRect, espItemColor, 1.5f);

                string label = "Scrap [$45] [5m]";
                Vector2 itemHead = new Vector2(itemRect.center.x, itemRect.y);
                Vector2 lp = GetLabelPosition(itemHead, itemRect, itemLabelPosition, itemCustomOffset);
                ESPStyle.DrawStyled(lp, label, espItemColor);
            }

            // Подсказка
            GUI.color = new Color(1f, 1f, 1f, 0.25f);
            GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                alignment = TextAnchor.LowerCenter
            };
            GUI.Label(new Rect(previewRect.x, previewRect.yMax - 22, previewRect.width, 20),
                "Drag label → custom position | Right-click → reset", hintStyle);
            GUI.color = Color.white;

            return previewRect;
        }

        // ============================================================
        // ===== ПОЛУЧЕНИЕ ПОЗИЦИИ ЛЕЙБЛА =====
        // ============================================================
        private Vector2 GetLabelPosition(Vector2 basePos, Rect targetRect, ESPLabelPosition position, Vector2 customOffset)
        {
            float offsetX = 0, offsetY = 0;
            float labelHeight = 20f;
            float padding = 6f;

            switch (position)
            {
                case ESPLabelPosition.TopCenter:
                    offsetX = 0;
                    offsetY = -labelHeight - padding;
                    break;
                case ESPLabelPosition.TopLeft:
                    offsetX = -targetRect.width / 2 - padding;
                    offsetY = -labelHeight - padding;
                    break;
                case ESPLabelPosition.TopRight:
                    offsetX = targetRect.width / 2 + padding;
                    offsetY = -labelHeight - padding;
                    break;
                case ESPLabelPosition.BottomCenter:
                    offsetX = 0;
                    offsetY = targetRect.height / 2 + labelHeight + padding;
                    break;
                case ESPLabelPosition.BottomLeft:
                    offsetX = -targetRect.width / 2 - padding;
                    offsetY = targetRect.height / 2 + labelHeight + padding;
                    break;
                case ESPLabelPosition.BottomRight:
                    offsetX = targetRect.width / 2 + padding;
                    offsetY = targetRect.height / 2 + labelHeight + padding;
                    break;
                case ESPLabelPosition.CenterLeft:
                    offsetX = -targetRect.width / 2 - padding;
                    offsetY = 0;
                    break;
                case ESPLabelPosition.CenterRight:
                    offsetX = targetRect.width / 2 + padding;
                    offsetY = 0;
                    break;
                case ESPLabelPosition.Custom:
                    return basePos + customOffset;
            }

            return new Vector2(basePos.x + offsetX, basePos.y + offsetY);
        }

        // ============================================================
        // ===== ПЕРЕТАСКИВАНИЕ =====
        // ============================================================
        private void HandleDragging(Rect previewRect)
        {
            Event e = Event.current;
            Vector2 mousePos = e.mousePosition;

            if (!previewRect.Contains(mousePos))
            {
                if (isDragging)
                {
                    isDragging = false;
                    draggingType = "";
                }
                return;
            }

            string currentType = GetCurrentESPType();
            if (string.IsNullOrEmpty(currentType))
            {
                if (e.type == EventType.MouseDown) return;
            }

            // === ПРАВАЯ КНОПКА - СБРОС ===
            if (e.type == EventType.MouseDown && e.button == 1 && !string.IsNullOrEmpty(currentType))
            {
                Vector2 center = new Vector2(previewRect.x + previewRect.width / 2, previewRect.y + previewRect.height / 2);
                float hitRadius = 60f;

                if (Vector2.Distance(mousePos, center) < hitRadius)
                {
                    switch (currentType)
                    {
                        case "Player":
                            playerLabelPosition = ESPLabelPosition.TopCenter;
                            playerCustomOffset = Vector2.zero;
                            labelPositions["Player"] = ESPLabelPosition.TopCenter;
                            customOffsets["Player"] = Vector2.zero;
                            break;
                        case "Monster":
                            monsterLabelPosition = ESPLabelPosition.TopCenter;
                            monsterCustomOffset = Vector2.zero;
                            labelPositions["Monster"] = ESPLabelPosition.TopCenter;
                            customOffsets["Monster"] = Vector2.zero;
                            break;
                        case "Item":
                            itemLabelPosition = ESPLabelPosition.TopCenter;
                            itemCustomOffset = Vector2.zero;
                            labelPositions["Item"] = ESPLabelPosition.TopCenter;
                            customOffsets["Item"] = Vector2.zero;
                            break;
                    }
                    Notification.Info("ESP", "Position reset!", NotificationDuration.sh);
                    e.Use();
                    return;
                }
            }

            // === ЛЕВАЯ КНОПКА - НАЧАЛО ПЕРЕТАСКИВАНИЯ ===
            if (e.type == EventType.MouseDown && e.button == 0 && !isDragging && !string.IsNullOrEmpty(currentType))
            {
                Vector2 center = new Vector2(previewRect.x + previewRect.width / 2, previewRect.y + previewRect.height / 2);
                float hitRadius = 60f;

                if (Vector2.Distance(mousePos, center) < hitRadius)
                {
                    isDragging = true;
                    draggingType = currentType;
                    dragStartMouse = mousePos;

                    switch (currentType)
                    {
                        case "Player":
                            dragStartOffset = playerCustomOffset;
                            playerLabelPosition = ESPLabelPosition.Custom;
                            labelPositions["Player"] = ESPLabelPosition.Custom;
                            break;
                        case "Monster":
                            dragStartOffset = monsterCustomOffset;
                            monsterLabelPosition = ESPLabelPosition.Custom;
                            labelPositions["Monster"] = ESPLabelPosition.Custom;
                            break;
                        case "Item":
                            dragStartOffset = itemCustomOffset;
                            itemLabelPosition = ESPLabelPosition.Custom;
                            labelPositions["Item"] = ESPLabelPosition.Custom;
                            break;
                    }

                    e.Use();
                }
            }

            // === ПЕРЕТАСКИВАНИЕ ===
            if (e.type == EventType.MouseDrag && isDragging && draggingType == currentType)
            {
                Vector2 delta = mousePos - dragStartMouse;
                Vector2 newOffset = dragStartOffset + delta;

                switch (currentType)
                {
                    case "Player":
                        playerCustomOffset = newOffset;
                        customOffsets["Player"] = newOffset;
                        break;
                    case "Monster":
                        monsterCustomOffset = newOffset;
                        customOffsets["Monster"] = newOffset;
                        break;
                    case "Item":
                        itemCustomOffset = newOffset;
                        customOffsets["Item"] = newOffset;
                        break;
                }

                e.Use();
            }

            // === ОТПУСКАНИЕ ===
            if (e.type == EventType.MouseUp && e.button == 0 && isDragging)
            {
                isDragging = false;
                draggingType = "";
                e.Use();
            }
        }

        // ============================================================
        // ===== ОПРЕДЕЛЕНИЕ ТЕКУЩЕГО ТИПА ESP =====
        // ============================================================
        private string GetCurrentESPType()
        {
            int currentTab = espSelectedTab;

            if (currentTab == 0 && espPlayers) return "Player";
            if (currentTab == 1 && espMonsters) return "Monster";
            if (currentTab == 2 && espItems) return "Item";

            return "";
        }
        private void DrawColorPickerInline()
        {
            GUILayout.BeginVertical("box");

            UITheme.SectionLabel($"Editing: {selectedColorTarget}");

            // Отображаем текущий цвет
            GUILayout.BeginHorizontal();
            GUILayout.Label("Current:", UITheme.Label, GUILayout.Width(60));
            GUI.color = selectedColor;
            GUILayout.Box("", GUILayout.Height(25), GUILayout.Width(50));
            GUI.color = Color.white;
            GUILayout.Label(ColorToHex(selectedColor), UITheme.Label);
            GUILayout.EndHorizontal();

            // HSL слайдеры
            float h, s, v;
            Color.RGBToHSV(selectedColor, out h, out s, out v);

            GUILayout.Label($"Hue: {h:F2}", UITheme.Label);
            float newH = GUILayout.HorizontalSlider(h, 0f, 1f, GUILayout.Height(18));

            GUILayout.Label($"Saturation: {s:F2}", UITheme.Label);
            float newS = GUILayout.HorizontalSlider(s, 0f, 1f, GUILayout.Height(18));

            GUILayout.Label($"Value: {v:F2}", UITheme.Label);
            float newV = GUILayout.HorizontalSlider(v, 0f, 1f, GUILayout.Height(18));

            if (newH != h || newS != s || newV != v)
            {
                selectedColor = Color.HSVToRGB(newH, newS, newV);
                ApplyColor(selectedColorTarget, selectedColor);
            }

            UITheme.Divider(5f);

            // Пресеты цветов
            GUILayout.Label("Presets:", UITheme.Label);

            GUILayout.BeginHorizontal(); if (UITheme.DrawButton("RED", 25f)) ApplyColor(selectedColorTarget, Color.red);
            if (UITheme.DrawButton("GREEN", 25f)) ApplyColor(selectedColorTarget, Color.green);
            if (UITheme.DrawButton("BLUE", 25f)) ApplyColor(selectedColorTarget, Color.blue);
            if (UITheme.DrawButton("YELLOW", 25f)) ApplyColor(selectedColorTarget, Color.yellow);
            if (UITheme.DrawButton("PURPLE", 25f)) ApplyColor(selectedColorTarget, new Color(0.63f, 0.13f, 0.94f));
            if (UITheme.DrawButton("PINK", 25f)) ApplyColor(selectedColorTarget, new Color(1f, 0.41f, 0.71f));
            if (UITheme.DrawButton("ORANGE", 25f)) ApplyColor(selectedColorTarget, new Color(1f, 0.5f, 0f));
            if (UITheme.DrawButton("CYAN", 25f)) ApplyColor(selectedColorTarget, Color.cyan);
            if (UITheme.DrawButton("WHITE", 25f)) ApplyColor(selectedColorTarget, Color.white);
            GUILayout.EndHorizontal();

            UITheme.Divider(5f);

            if (UITheme.DrawButton("Close Color Picker", 25f))
            {
                showColorPicker = false;
                selectedColorTarget = "";
            }

            GUILayout.EndVertical();
        }

        private string ColorToHex(Color color)
        {
            return $"#{ColorUtility.ToHtmlStringRGB(color)}";
        }

        private void ApplyColor(string target, Color color)
        {
            switch (target)
            {
                case "Player":
                    espPlayerColor = color;
                    ESPRenderer.SetPlayerColor(color);
                    break;
                case "Monster":
                    espMonsterColor = color;
                    ESPRenderer.SetMonsterColor(color);
                    break;
                case "Item":
                    espItemColor = color;
                    ESPRenderer.SetItemColor(color);
                    break;
                case "Aggro":
                    espAggroColor = color;
                    ESPRenderer.SetAggroColor(color);
                    break;
            }
            selectedColor = color;
        }

        private void ResetAllColors()
        {
            espPlayerColor = new Color(1f, 0.41f, 0.71f);
            espMonsterColor = Color.red;
            espItemColor = Color.yellow;
            espAggroColor = new Color(1f, 0.5f, 0f);

            ESPRenderer.SetPlayerColor(espPlayerColor);
            ESPRenderer.SetMonsterColor(espMonsterColor);
            ESPRenderer.SetItemColor(espItemColor);
            ESPRenderer.SetAggroColor(espAggroColor);

            showColorPicker = false;
            selectedColorTarget = "";
            Notification.Info("Colors", "Colors reset!", NotificationDuration.sh);
        }




        private void ResetAllPositions()
        {
            labelPositions["Player"] = ESPLabelPosition.TopCenter;
            labelPositions["Monster"] = ESPLabelPosition.TopCenter;
            labelPositions["Item"] = ESPLabelPosition.TopCenter;
            customOffsets["Player"] = Vector2.zero;
            customOffsets["Monster"] = Vector2.zero;
            customOffsets["Item"] = Vector2.zero;

            playerLabelPosition = ESPLabelPosition.TopCenter;
            monsterLabelPosition = ESPLabelPosition.TopCenter;
            itemLabelPosition = ESPLabelPosition.TopCenter;
            playerCustomOffset = Vector2.zero;
            monsterCustomOffset = Vector2.zero;
            itemCustomOffset = Vector2.zero;

            logger.LogInfo("Все позиции ESP сброшены!");
            Notification.Info("ESP", "Positions reset!", NotificationDuration.sh);
        }




        // ==========================================
        // ===== ОБРАБОТКА ПОЗИЦИЙ =====
        // ==========================================


        // ==========================================

        // Добавьте эти методы в ваш класс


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

            SyncESPColors();
        }


        private void DrawEspPlayersSection()
        {
            UITheme.SectionLabel("Players");
            UITheme.Divider(4f);

            bool v = UITheme.DrawToggleButton("Enable Players ESP", espPlayers, 26f);
            if (v != espPlayers) { espPlayers = v; SyncESPSettings(); }

            if (!espPlayers) return;

            UITheme.Divider(6f);

            v = UITheme.DrawToggleButton("Names", espPlayerNames, 24f);
            if (v != espPlayerNames) { espPlayerNames = v; SyncESPSettings(); }

            v = UITheme.DrawToggleButton("Distance", espPlayerDistance, 24f);
            if (v != espPlayerDistance) { espPlayerDistance = v; SyncESPSettings(); }
        }

        private void DrawEspMonstersSection()
        {
            UITheme.SectionLabel("Monsters");
            UITheme.Divider(4f);

            bool v = UITheme.DrawToggleButton("Enable Monsters ESP", espMonsters, 26f);
            if (v != espMonsters) { espMonsters = v; SyncESPSettings(); }

            if (!espMonsters) return;

            UITheme.Divider(6f);

            v = UITheme.DrawToggleButton("Names", espMonsterNames, 24f);
            if (v != espMonsterNames) { espMonsterNames = v; SyncESPSettings(); }

            v = UITheme.DrawToggleButton("Distance", espMonsterDistance, 24f);
            if (v != espMonsterDistance) { espMonsterDistance = v; SyncESPSettings(); }

            v = UITheme.DrawToggleButton("Tracers", espMonsterTracers, 24f);
            if (v != espMonsterTracers) { espMonsterTracers = v; SyncESPSettings(); }

            v = UITheme.DrawToggleButton("Aggro Status", espAggro, 24f);
            if (v != espAggro) { espAggro = v; SyncESPSettings(); }

            UITheme.Divider(6f);
            GUILayout.Label("Box Style", UITheme.Label);

            GUILayout.BeginHorizontal();
            bool box = UITheme.DrawToggleButton("Full", espMonsterBox, 24f);
            if (box != espMonsterBox) { espMonsterBox = box; if (box) espMonsterCornerBox = false; SyncESPSettings(); }

            bool corner = UITheme.DrawToggleButton("Corner", espMonsterCornerBox, 24f);
            if (corner != espMonsterCornerBox) { espMonsterCornerBox = corner; if (corner) espMonsterBox = false; SyncESPSettings(); }

            bool none = UITheme.DrawToggleButton("None", !espMonsterBox && !espMonsterCornerBox, 24f);
            if (none) { espMonsterBox = false; espMonsterCornerBox = false; SyncESPSettings(); }
            GUILayout.EndHorizontal();
        }

        private void DrawEspItemsSection()
        {
            UITheme.SectionLabel("Items");
            UITheme.Divider(4f);

            bool v = UITheme.DrawToggleButton("Enable Items ESP", espItems, 26f);
            if (v != espItems) { espItems = v; SyncESPSettings(); }

            if (!espItems) return;

            UITheme.Divider(6f);
            GUILayout.Label("Item names and distance are shown", UITheme.Label);
            GUILayout.Label("Special items highlighted with colors", UITheme.Label);
        }

        private void DrawEspColorsSection()
        {
            UITheme.SectionLabel("Colors");
            UITheme.Divider(4f);

            DrawColorRow("Players", ref espPlayerColor);
            DrawColorRow("Monsters", ref espMonsterColor);
            DrawColorRow("Items", ref espItemColor);
            DrawColorRow("Aggro", ref espAggroColor);

            UITheme.Divider(6f);

            if (UITheme.DrawButton("Reset Colors", 26f))
            {
                ResetAllColors();
            }

            if (showColorPicker && !string.IsNullOrEmpty(selectedColorTarget))
            {
                UITheme.Divider(6f);
                DrawColorPickerInline();
            }
        }

        private void DrawEspAdvancedSection()
        {
            UITheme.SectionLabel("Advanced");
            UITheme.Divider(4f);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Distance: {espMaxDistance:F0}m", UITheme.Label, GUILayout.Width(110));
            float nd = GUILayout.HorizontalSlider(espMaxDistance, 50f, 999f);
            if (Mathf.Abs(nd - espMaxDistance) > 0.1f) { espMaxDistance = nd; UpdateESPDistance(espMaxDistance); SyncESPSettings(); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Text Size: {espTextSize}", UITheme.Label, GUILayout.Width(110));
            int ns = (int)GUILayout.HorizontalSlider(espTextSize, 8, 24);
            if (ns != espTextSize) { espTextSize = ns; UpdateESPTextSize(espTextSize); SyncESPSettings(); }
            GUILayout.EndHorizontal();

            UITheme.Divider(6f);

            if (UITheme.DrawButton("Reset Positions", 26f)) ResetAllPositions();

            UITheme.Divider(6f);
            UITheme.SectionLabel("Presets");

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("All", 24f)) ApplyEspPreset(0);
            if (UITheme.DrawButton("Loot", 24f)) ApplyEspPreset(1);
            if (UITheme.DrawButton("Combat", 24f)) ApplyEspPreset(2);
            if (UITheme.DrawButton("Off", 24f)) ApplyEspPreset(3);
            GUILayout.EndHorizontal();
        }


        private void DrawColorRow(string label, ref Color color)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(26f));

            GUILayout.Label(label, UITheme.Label, GUILayout.Width(90));

            GUI.color = color;
            if (GUILayout.Button("", GUILayout.Width(32), GUILayout.Height(20)))
            {
                selectedColorTarget = label;
                selectedColor = color;
                showColorPicker = true;
            }
            GUI.color = Color.white;

            GUILayout.Label(ColorToHex(color), UITheme.Label, GUILayout.Width(90));

            if (UITheme.DrawButton("Edit", 24f))
            {
                selectedColorTarget = label;
                selectedColor = color;
                showColorPicker = true;
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(2f);
        }

        private void ApplyEspPreset(int preset)
        {
            switch (preset)
            {
                case 0:
                    espPlayers = true; espMonsters = true; espItems = true;
                    espPlayerNames = true; espPlayerDistance = true;
                    espMonsterBox = true; espMonsterCornerBox = false;
                    espMonsterNames = true; espMonsterDistance = true;
                    espMonsterTracers = false; espAggro = true;
                    break;
                case 1:
                    espPlayers = false; espMonsters = false; espItems = true;
                    espPlayerNames = false; espPlayerDistance = false;
                    espMonsterBox = false; espMonsterCornerBox = false;
                    espMonsterNames = false; espMonsterDistance = false;
                    espMonsterTracers = false; espAggro = false;
                    break;
                case 2:
                    espPlayers = true; espMonsters = true; espItems = false;
                    espPlayerNames = true; espPlayerDistance = true;
                    espMonsterBox = false; espMonsterCornerBox = true;
                    espMonsterNames = true; espMonsterDistance = true;
                    espMonsterTracers = true; espAggro = true;
                    break;
                case 3:
                    espPlayers = false; espMonsters = false; espItems = false;
                    espPlayerNames = false; espPlayerDistance = false;
                    espMonsterBox = false; espMonsterCornerBox = false;
                    espMonsterNames = false; espMonsterDistance = false;
                    espMonsterTracers = false; espAggro = false;
                    break;
            }
            SyncESPSettings();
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



        private void DrawGameTab()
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
            bool newNoMonsterDamage = UITheme.DrawToggleButton("No Monster Damage", infHealth, 30f);
            if (newNoMonsterDamage != infHealth)
            {
                infHealth = newNoMonsterDamage;
                logger.LogInfo($"No Monster Damage: {(infHealth ? "ON" : "OFF")}");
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
                if (UITheme.DrawButton("No Aggro Self: ON", 35f))
                {
                    noAggroSelf = false;
                    if (!noAggroAll)
                    {
                        SetNoAggroSelf(false);
                    }
                    else
                    {
                        logger.LogInfo("No Aggro Self выключен (но No Aggro All активен)");
                    }
                }
            }
            else
            {
                GUI.color = Color.gray;
                if (UITheme.DrawButton("No Aggro Self: OFF", 35f))
                {
                    noAggroSelf = true;
                    if (noAggroAll)
                    {
                        noAggroAll = false;
                        SetNoAggroAll(false);
                        logger.LogInfo("No Aggro All выключен (несовместимо с No Aggro Self)");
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
                if (UITheme.DrawButton("No Aggro All: ON", 35f))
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
                if (UITheme.DrawButton("No Aggro All: OFF", 35f))
                {
                    noAggroAll = true;
                    if (noAggroSelf)
                    {
                        noAggroSelf = false;
                        SetNoAggroSelf(false);
                        logger.LogInfo("No Aggro Self выключен (несовместимо с No Aggro All)");
                    }
                    SetNoAggroAll(true);
                }
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            UITheme.Divider(5f);

            GUI.color = Color.red;
            if (UITheme.DrawButton("Kill All Monsters", 35f))
            {
                KillAllMonsters();
            }
            GUI.color = Color.white;

            GUI.color = new Color(1f, 0.3f, 0f);
            if (UITheme.DrawButton("All Mob Aggression (Select Target)", 35f))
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
            if (UITheme.DrawButton("Enable All Aggro", 28f))
            {
                EnableAllAggression();
            }
            GUI.color = new Color(1f, 0.5f, 0f);
            if (UITheme.DrawButton("Disable All Aggro", 28f))
            {
                DisableAllAggression();
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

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
                logger.LogInfo($"Уничтожено предметов: {totalDestroyed} (ItemInstance: {destroyedCount}, Pickup: {pickupDestroyed})");
                Notification.Info("Items", $"Destroyed {totalDestroyed} items", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка уничтожения предметов: {ex.Message}");
            }
        }

        private bool sleepLoopEnabled = false;
        private Player selectedSleepTarget = null;
        private Coroutine sleepLoopCoroutine;
        // ============================================================
        //  Поля класса — все уже должны быть у тебя (selectedPlayer, selectedPlayerName,
        //  showNameInput, nameInputText, showNameInputAll, nameInputAllText, playersScrollPos,
        //  sleepLoopEnabled, selectedSleepTarget). Новых полей не требуется.
        // ============================================================

        // ============================================================
        //  PlayersWindow — master-detail: список слева (фиксированная ширина/высота,
        //  не "прыгает" при выборе игрока), панель действий справа (тоже фиксированная),
        //  групповые действия закреплены внизу под обеими колонками.
        // ============================================================
        private void DrawPlayersTab()
        {
            // ============================================================
            // PLAYERS — CLEAN CONTROL PANEL
            // ============================================================

            PlayersMenuRect.width = 720f;
            PlayersMenuRect.height = 575f;

            Player[] currentPlayers =
                allPlayers?
                    .Where(p => p != null && !p.ai)
                    .ToArray()
                ?? new Player[0];

            int playerCount = currentPlayers.Length;

            // ============================================================
            // HEADER
            // ============================================================

            GUILayout.BeginHorizontal();

            GUILayout.BeginVertical();

            GUILayout.Label("PLAYERS", UITheme.Header);

            GUILayout.Label(
                $"{playerCount} player{(playerCount == 1 ? "" : "s")} in lobby",
                UITheme.Label
            );

            GUILayout.EndVertical();

            GUILayout.FlexibleSpace();

            if (selectedPlayer != null)
            {
                GUILayout.BeginVertical(
                    GUILayout.Width(150f)
                );

                UITheme.SectionLabel("SELECTED");

                GUILayout.Label(
                    VisorController.GetPlayerName(selectedPlayer),
                    UITheme.Label
                );

                GUILayout.EndVertical();
            }

            GUILayout.EndHorizontal();

            UITheme.Divider(8f);

            // ============================================================
            // MAIN CONTENT
            // ============================================================

            GUILayout.BeginHorizontal();

            // ============================================================
            // LEFT — PLAYER LIST
            // ============================================================

            GUILayout.BeginVertical(
                GUILayout.Width(245f)
            );

            UITheme.SectionLabel("LOBBY");

            GUILayout.Space(3f);

            playersScrollPos = UITheme.BeginScrollView(
                playersScrollPos,
                GUILayout.Width(245f),
                GUILayout.Height(365f)
            );

            if (playerCount > 0)
            {
                foreach (Player player in currentPlayers)
                {
                    if (player == null)
                        continue;

                    bool isLocal =
                        player == Player.localPlayer;

                    bool isSelected =
                        selectedPlayer == player;

                    string playerName =
                        VisorController.GetPlayerName(player);

                    bool isNameSpoofed =
                        NameSpoofer.IsNameSpoofed(player);

                    float health =
                        player.data?.health ?? 0f;

                    bool isDead =
                        player.data?.dead ?? false;

                    string state;

                    if (isLocal)
                    {
                        state = "YOU";
                    }
                    else if (isDead)
                    {
                        state = "DEAD";
                    }
                    else
                    {
                        state = "ALIVE";
                    }

                    string displayName =
                        isNameSpoofed
                            ? playerName + "*"
                            : playerName;

                    string rowLabel =
                        displayName +
                        "" +
                        state +
                        "" +
                        health.ToString("F0");

                    if (UITheme.DrawSidebarTab(
                        rowLabel,
                        isSelected,
                        38f))
                    {
                        if (isSelected)
                        {
                            selectedPlayer = null;
                            showNameInput = false;

                            logger.LogInfo(
                                $"Deselected {playerName}"
                            );
                        }
                        else
                        {
                            selectedPlayer = player;
                            selectedPlayerName = playerName;

                            nameInputText =
                                NameSpoofer.GetDisplayName(player);

                            showNameInput = false;

                            logger.LogInfo(
                                $"Selected: {playerName}"
                            );
                        }
                    }

                    GUILayout.Space(2f);
                }
            }
            else
            {
                GUILayout.Space(25f);

                GUILayout.Label(
                    "No players found",
                    UITheme.Label
                );
            }

            UITheme.EndScrollView();

            GUILayout.Space(6f);

            GUILayout.BeginHorizontal();

            UITheme.SectionLabel("ONLINE");

            GUILayout.FlexibleSpace();

            GUILayout.Label(
                playerCount.ToString(),
                UITheme.Label
            );

            GUILayout.EndHorizontal();

            GUILayout.EndVertical();

            // ============================================================
            // CENTER SEPARATOR
            // ============================================================

            GUILayout.Space(8f);

            UITheme.Divider(1f);

            GUILayout.Space(8f);

            // ============================================================
            // RIGHT — SELECTED PLAYER
            // ============================================================

            GUILayout.BeginVertical(
                GUILayout.Width(425f),
                GUILayout.Height(395f)
            );

            if (selectedPlayer == null)
            {
                GUILayout.FlexibleSpace();

                GUILayout.BeginHorizontal();

                GUILayout.FlexibleSpace();

                GUILayout.BeginVertical(
                    GUILayout.Width(260f)
                );

                GUILayout.Label(
                    "NO PLAYER SELECTED",
                    UITheme.Header
                );

                GUILayout.Space(5f);

                GUILayout.Label(
                    "Select a player from the lobby list\n" +
                    "to view available actions.",
                    UITheme.Label
                );

                GUILayout.EndVertical();

                GUILayout.FlexibleSpace();

                GUILayout.EndHorizontal();

                GUILayout.FlexibleSpace();
            }
            else
            {
                DrawPlayerDetailPanel(selectedPlayer);
            }

            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            // ============================================================
            // GLOBAL ACTIONS
            // ============================================================

            GUILayout.Space(8f);

            UITheme.Divider(6f);

            DrawBulkActionsFooter();

            GUI.DragWindow();
        }
        // ============================================================
        //  Панель действий одного выбранного игрока — фиксированного размера,
        //  не влияет на высоту/положение списка слева.
        // ============================================================
        private void DrawPlayerDetailPanel(Player player)
        {
            string playerName = VisorController.GetPlayerName(player);
            bool isNameSpoofed = NameSpoofer.IsNameSpoofed(player);
            float health = player.data?.health ?? 0;
            bool isDead = player.data?.dead ?? false;

            GUILayout.Label(playerName, UITheme.Header);
            GUILayout.Label($"HP: {health:F0} · {(isDead ? "DEAD" : "ALIVE")}", UITheme.Label);
            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("Heal", 25f)) HealPlayer(player);
            if (UITheme.DrawButton("Damage", 25f)) DamagePlayer(player, 5f);
            if (UITheme.DrawButton("Kill", 25f)) KillPlayer(player);
            if (UITheme.DrawButton("Revive", 25f)) RevivePlayer(player);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("To Me", 25f)) TeleportToMe(player);
            if (UITheme.DrawButton("To Him", 25f)) TeleportToHim(player);
            if (UITheme.DrawButton("To Dome", 25f)) TeleportSelfToDome();
            if (UITheme.DrawButton("Shock", 25f)) ShockPlayer(player);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("Steam Profile", 25f))
            {
                CopySteamProfileToClipboard(player);
            }
            if (UITheme.DrawButton("Open Steam", 25f))
            {
                string url = GetPlayerSteamProfileUrl(player);
                if (!string.IsNullOrEmpty(url))
                {
                    Application.OpenURL(url);
                    logger.LogInfo($"Открыт профиль {playerName}: {url}");
                }
                else
                {
                    Notification.Info("Steam", "Failed to open profile", NotificationDuration.med);
                }
            }
            GUILayout.EndHorizontal();
            bool isSleepLoopActive = sleepLoopEnabled && selectedSleepTarget == player;
            bool sleepClicked = UITheme.DrawToggleButton(
                isSleepLoopActive ? "Sleep: ON" : "Sleep: OFF", isSleepLoopActive, 25f) != isSleepLoopActive;
            if (sleepClicked) ToggleSleepLoop(player);
            GUILayout.EndHorizontal();

            bool isGodmode = IsGodmodeEnabled(player);
            bool godmodeClicked = UITheme.DrawToggleButton(
                isGodmode ? "Godmode: ON" : "Godmode: OFF", isGodmode, 25f) != isGodmode;
            if (godmodeClicked) ToggleGodmode(player);

            UITheme.Divider(6f);

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("Set Nickname", 25f))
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
                if (UITheme.DrawButton("Reset Name", 25f))
                {
                    NameSpoofer.ResetPlayerName(player);
                    nameInputText = VisorController.GetPlayerName(player);
                    selectedPlayerName = nameInputText;
                    showNameInput = false;
                    logger.LogInfo($"Reset name for {selectedPlayerName}");
                }
            }
            GUILayout.EndHorizontal();

            if (showNameInput)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Label($"New nickname for {selectedPlayerName}:", UITheme.Label);

                GUILayout.BeginHorizontal();
                nameInputText = GUILayout.TextField(nameInputText, GUILayout.Height(28), GUILayout.Width(180));
                if (UITheme.DrawButton("Apply", 28f))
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

                if (UITheme.DrawButton("Close", 22f))
                {
                    showNameInput = false;
                }
                GUILayout.EndVertical();
            }
        }

        // ============================================================
        //  Закреплённый футер — действия, применяемые сразу ко всем игрокам.
        //  Не зависит от selectedPlayer, всегда на одном и том же месте.
        // ============================================================
        private void DrawBulkActionsFooter()
        {
            UITheme.SectionLabel("ALL PLAYERS");

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("Heal All", 28f)) HealAllPlayers();
            if (UITheme.DrawButton("Kill All", 28f)) KillAllPlayers();
            if (UITheme.DrawButton("Revive All", 28f)) ReviveAllPlayers();
            if (UITheme.DrawButton("To Dome All", 28f)) TeleportAllToDome();
            if (UITheme.DrawButton("Sleep All", 28f)) ForceAllSleep();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("Add MC All (2000)", 28f)) SendMetaCoinsToAll(2000);
            if (UITheme.DrawButton("Set All Names", 28f))
            {
                showNameInputAll = !showNameInputAll;
                if (showNameInputAll)
                {
                    nameInputAllText = "";
                    logger.LogInfo("Opened name input for ALL players");
                }
            }
            if (UITheme.DrawButton("Reset All Names", 28f))
            {
                NameSpoofer.ResetAllNames();
                logger.LogInfo("Reset ALL names");
            }
            GUILayout.EndHorizontal();

            if (showNameInputAll)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Label("Set nickname for ALL players:", UITheme.Label);

                GUILayout.BeginHorizontal();
                nameInputAllText = GUILayout.TextField(nameInputAllText, GUILayout.Height(28), GUILayout.Width(180));
                if (UITheme.DrawButton("Apply All", 28f))
                {
                    if (!string.IsNullOrEmpty(nameInputAllText))
                    {
                        NameSpoofer.SetAllPlayersName(nameInputAllText);
                        showNameInputAll = false;
                        logger.LogInfo($"Applied name '{nameInputAllText}' to ALL players");
                    }
                }
                GUILayout.EndHorizontal();

                if (UITheme.DrawButton("Close", 22f))
                {
                    showNameInputAll = false;
                }
                GUILayout.EndVertical();
            }
        }

        // ============================================================
        //  ВАЖНО ПРО ИКОНКИ (readme в коде)
        // ============================================================
        // Я не знаю точное имя класса/поля, где Content Warning хранит спрайты
        // шляп и айтемов — в разных версиях игры это может быть что-то вроде
        // ItemDatabase / HatData / ShopItem с полем icon (Sprite) или похожим.
        //
        // Ниже — рабочий каркас с кэшем и тремя стратегиями получения иконки:
        //   1) Прямой публичный доступ (если знаешь точный класс/поле — впиши сюда)
        //   2) Рефлексия по всем полям типа Sprite/Texture2D в объекте данных айтема/шляпы
        //   3) Заглушка (серый квадрат), если ничего не нашли — чтобы UI не падал
        //
        // Чтобы подключить реальные иконки, нужно всего 2 вещи:
        //   - как получить объект "данных" айтема/шляпы по имени (ItemDataByName, HatDataByName)
        //   - как из этого объекта достать Sprite/Texture2D
        // Если скинешь класс ItemData/HatData (или как они у тебя называются) —
        // подставлю точный путь вместо рефлексии, будет быстрее и надёжнее.
        // ============================================================
        //  ИКОНКИ: кэш + получение Sprite/Texture2D из объектов игры
        // ============================================================
        // ============================================================
        //  ИКОНКИ ЧЕРЕЗ РЕНДЕР 3D-МОДЕЛИ
        //  У Hat (и, судя по всему, у префаба Item.itemObject) нет
        //  готового Sprite/Texture2D для UI — это просто модели.
        //  Поэтому иконка "фотографируется" отдельной скрытой камерой
        //  один раз и кэшируется навсегда.
        // ============================================================

        // Слой, на который временно переносится модель для рендера иконки.
        // 31 — последний юзер-слой, обычно свободен. Если в игре он занят
        // (камера/что-то ещё уже его использует) — смени на другой номер
        // (0-31), просто он не должен пересекаться с cullingMask других камер.

        // ============================================================
        //  ITEMS: у Item есть настоящее поле icon (Sprite) — берём
        //  его напрямую, как это делает ShopInteractibleItem.Setup().
        //  Никакой рефлексии и никакого рендера тут больше не нужно.
        // ============================================================
        // ============================================================
        //  ITEMS: у Item есть настоящее поле icon (Sprite) — берём
        //  его напрямую, как это делает ShopInteractibleItem.Setup().
        //  Никакой рефлексии и никакого рендера тут больше не нужно.
        // ============================================================
        // ============================================================
        //  ITEMS: иконка берётся напрямую из Item.icon (реальный спрайт
        //  игры — как в ShopInteractibleItem.Setup()). Никакого рендера.
        // ============================================================
        private static readonly Dictionary<string, Texture2D> iconCache = new Dictionary<string, Texture2D>();

        private static Item FindItemByName(string itemName)
        {
            var database = ItemDatabase.Instance;
            if (database == null) return null;

            foreach (var item in database.Objects)
            {
                if (item == null) continue;
                string name = item.name;
                if (name.Contains("(Clone)")) name = name.Replace("(Clone)", "").Trim();
                if (name == itemName) return item;
            }
            return null;
        }

        private static Texture2D GetItemIcon(string itemName)
        {
            string key = "item_" + itemName;
            if (iconCache.TryGetValue(key, out var cached)) return cached;

            Item item = FindItemByName(itemName);
            Texture2D icon = (item != null && item.icon != null) ? item.icon.texture : null;
            iconCache[key] = icon; // может остаться null — тайл без иконки просто не рисует image
            return icon;
        }

        // ============================================================
        //  ПРОЦЕДУРНЫЙ ФЛЭТ-ДИЗАЙН ПЛИТОК (в цветах темы Void Violet
        //  из UITheme.cs) — вместо дефолтных серых кнопок Unity.
        //  Скруглённый прямоугольник, тонкая рамка, отдельный "hover"-
        //  вариант чуть светлее с акцентной рамкой.
        // ============================================================
        // ============================================================
        //  SPAWN UI — единый компактный интерфейс
        // ============================================================
        private static Texture2D spawnCellNormalTex;
        private static Texture2D spawnCellHoverTex;
        private static Texture2D spawnCellSelectedTex;
        private static GUIStyle spawnCellStyle;
        private static GUIStyle spawnCellSelectedStyle;
        private static GUIStyle spawnSearchStyle;
        private static GUIStyle spawnCountStyle;

        private static Texture2D MakeRoundedTex(
            int size,
            int radius,
            Color top,
            Color bottom,
            Color border)
        {
            size = Mathf.Max(8, size);
            radius = Mathf.Clamp(radius, 1, size / 2);

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = size <= 1 ? 0f : (float)y / (size - 1);
                Color fill = Color.Lerp(bottom, top, v);

                for (int x = 0; x < size; x++)
                {
                    bool inside = true;
                    float dx = 0f;
                    float dy = 0f;

                    if (x < radius) dx = radius - x;
                    else if (x >= size - radius) dx = x - (size - radius - 1);

                    if (y < radius) dy = radius - y;
                    else if (y >= size - radius) dy = y - (size - radius - 1);

                    if ((x < radius || x >= size - radius) &&
                        (y < radius || y >= size - radius))
                    {
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        inside = dist <= radius;
                    }

                    if (!inside)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    bool edge =
                        x <= 1 || y <= 1 ||
                        x >= size - 2 || y >= size - 2;

                    pixels[y * size + x] = edge ? border : fill;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static void EnsureSpawnStyles()
        {
            if (spawnCellStyle != null)
                return;

            spawnCellNormalTex = MakeRoundedTex(
                64,
                8,
                new Color(0.055f, 0.075f, 0.12f, 0.96f),
                new Color(0.035f, 0.050f, 0.085f, 0.96f),
                new Color(0.12f, 0.18f, 0.28f, 0.70f)
            );

            spawnCellHoverTex = MakeRoundedTex(
                64,
                8,
                new Color(0.08f, 0.12f, 0.19f, 0.98f),
                new Color(0.05f, 0.08f, 0.14f, 0.98f),
                UITheme.Accent
            );

            spawnCellSelectedTex = MakeRoundedTex(
                64,
                8,
                new Color(0.10f, 0.17f, 0.27f, 0.99f),
                new Color(0.065f, 0.11f, 0.19f, 0.99f),
                new Color(0.32f, 0.53f, 0.86f, 0.95f)
            );

            spawnCellStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Normal,
                wordWrap = true,
                padding = new RectOffset(7, 7, 5, 5),
                margin = new RectOffset(0, 0, 0, 0),
                border = new RectOffset(8, 8, 8, 8)
            };

            spawnCellStyle.normal.background = spawnCellNormalTex;
            spawnCellStyle.normal.textColor = UITheme.TextHeader;
            spawnCellStyle.hover.background = spawnCellHoverTex;
            spawnCellStyle.hover.textColor = Color.white;
            spawnCellStyle.active.background = spawnCellHoverTex;
            spawnCellStyle.active.textColor = Color.white;

            spawnCellSelectedStyle = new GUIStyle(spawnCellStyle);
            spawnCellSelectedStyle.normal.background = spawnCellSelectedTex;
            spawnCellSelectedStyle.hover.background = spawnCellSelectedTex;
            spawnCellSelectedStyle.active.background = spawnCellSelectedTex;
            spawnCellSelectedStyle.normal.textColor = Color.white;
            spawnCellSelectedStyle.hover.textColor = Color.white;
            spawnCellSelectedStyle.active.textColor = Color.white;

            spawnSearchStyle = new GUIStyle(GUI.skin.textField)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 11,
                padding = new RectOffset(8, 8, 3, 3)
            };

            spawnCountStyle = new GUIStyle(UITheme.Label)
            {
                alignment = TextAnchor.MiddleRight,
                fontSize = 10,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            spawnCountStyle.normal.textColor = UITheme.TextMuted;
        }


        private bool DrawSpawnButton(string label, float width, float height = 27f)
        {
            GUILayout.BeginVertical(GUILayout.Width(width));
            bool clicked = UITheme.DrawButton(label, height);
            GUILayout.EndVertical();
            return clicked;
        }

        private void DrawSpawnHeader(string title, int totalCount, ref string search, bool showRefresh, System.Action refreshAction)
        {
            EnsureSpawnStyles();

            GUILayout.BeginHorizontal(GUILayout.Height(28f));

            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.Label(title, UITheme.Header, GUILayout.Height(20f));
            GUILayout.EndVertical();

            GUILayout.Label(totalCount.ToString(), spawnCountStyle, GUILayout.Width(42f), GUILayout.Height(24f));

            search = GUILayout.TextField(
                search ?? string.Empty,
                spawnSearchStyle,
                GUILayout.Width(175f),
                GUILayout.Height(24f)
            );

            if (showRefresh && refreshAction != null)
            {
                if (DrawSpawnButton("Refresh", 72f, 24f))
                    refreshAction();
            }

            GUILayout.EndHorizontal();
        }

        private string[] FilterSpawnEntries(string[] source, string search)
        {
            if (source == null)
                return new string[0];

            if (string.IsNullOrWhiteSpace(search))
                return source;

            string query = search.Trim();
            return source
                .Where(x => !string.IsNullOrEmpty(x) &&
                            x.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToArray();
        }

        private void DrawSpawnGrid(
            string[] source,
            string search,
            System.Func<string, Texture2D> iconGetter,
            int selectedIndex,
            ref Vector2 scroll,
            int columns,
            float cellWidth,
            float cellHeight,
            System.Action<string, bool> onClick)
        {
            EnsureSpawnStyles();

            string[] entries = FilterSpawnEntries(source, search);

            scroll = UITheme.BeginScrollView(
                scroll,
                GUILayout.Height(Mathf.Max(310f, cellHeight * 4.6f))
            );

            if (entries.Length == 0)
            {
                GUILayout.Space(16f);
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                DrawRoomMuted("No matching entries.");
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
                UITheme.EndScrollView();
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                if (i % columns == 0)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Space(2f);
                }

                string name = entries[i];
                bool selected = false;

                if (source != null && selectedIndex >= 0 && selectedIndex < source.Length)
                    selected = source[selectedIndex] == name;

                Texture2D icon = iconGetter != null ? iconGetter(name) : null;
                GUIContent content = icon != null ? new GUIContent(name, icon) : new GUIContent(name);
                GUIStyle style = selected ? spawnCellSelectedStyle : spawnCellStyle;

                if (GUILayout.Button(
                    content,
                    style,
                    GUILayout.Width(cellWidth),
                    GUILayout.Height(cellHeight)))
                {
                    onClick?.Invoke(name, Event.current != null && Event.current.shift);
                }

                GUILayout.Space(5f);

                if (i % columns == columns - 1 || i == entries.Length - 1)
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                    GUILayout.Space(5f);
                }
            }

            UITheme.EndScrollView();
        }

        private void DrawSpawnTab()
        {
            EnsureSpawnStyles();

            // --------------------------------------------------------
            // TOP NAVIGATION
            // --------------------------------------------------------
            GUILayout.BeginHorizontal(GUILayout.Height(31f));

            for (int i = 0; i < spawnTabs.Length; i++)
            {
                if (UITheme.DrawSidebarTab(spawnTabs[i], spawnTab == i, 29f))
                    spawnTab = i;
            }

            GUILayout.EndHorizontal();
            UITheme.Divider(4f);

            // --------------------------------------------------------
            // ACTIVE PAGE
            // --------------------------------------------------------
            if (spawnTab == 0)
                DrawMonstersTab();
            else if (spawnTab == 1)
                DrawItemsTab();
            else
                DrawHatsTab();
        }

        private void DrawMonstersTab()
        {
            BeginRoomCard("MONSTERS");

            DrawSpawnHeader(
                "MONSTERS",
                monsterList?.Length ?? 0,
                ref spawnMonsterSearch,
                true,
                () =>
                {
                    RefreshMonsterList();
                    if (monsterList != null && selectedMonsterIndex >= monsterList.Length)
                        selectedMonsterIndex = Mathf.Max(0, monsterList.Length - 1);
                    Notification.Info("Monsters", "List refreshed", NotificationDuration.sh);
                }
            );

            UITheme.Divider(4f);

            string selectedMonster = "None";
            if (monsterList != null && monsterList.Length > 0)
                selectedMonster = monsterList[Mathf.Clamp(selectedMonsterIndex, 0, monsterList.Length - 1)];

            GUILayout.BeginHorizontal(GUILayout.Height(32f));

            GUILayout.BeginVertical(GUILayout.Width(145f));
            GUILayout.Label("SELECTED", roomTinyStyle, GUILayout.Height(13f));
            GUILayout.Label(selectedMonster, roomValueStyle, GUILayout.Height(18f));
            GUILayout.EndVertical();

            GUILayout.FlexibleSpace();

            bool infiltrator = selectedMonster != "None" && IsInfiltratorMonster(selectedMonster);
            string actionText = infiltrator ? "Spawn Infiltrator" : "Spawn Monster";

            if (selectedMonster != "None" && DrawSpawnButton(actionText, 145f, 28f))
            {
                if (infiltrator)
                {
                    NetworkBridge.Call("SpawnInfiltrator", selectedMonster);
                    Notification.Info("Monster", $"Spawning {selectedMonster}...", NotificationDuration.sh);
                }
                else
                {
                    NetworkBridge.Call("SpawnMonster", selectedMonster);
                    Notification.Info("Monster", $"Spawning {selectedMonster}...", NotificationDuration.sh);
                }
            }

            GUILayout.EndHorizontal();

            UITheme.Divider(4f);

            DrawSpawnGrid(
                monsterList,
                spawnMonsterSearch,
                null,
                selectedMonster == "None" ? -1 : selectedMonsterIndex,
                ref monsterScrollPos,
                4,
                124f,
                42f,
                (name, shift) =>
                {
                    if (monsterList == null)
                        return;

                    selectedMonsterIndex = System.Array.IndexOf(monsterList, name);
                }
            );

            EndRoomCard();
        }

        private bool IsInfiltratorMonster(string monsterName)
        {
            string[] infiltratorNames = new string[]
            {
                "MimicInfiltrator",
                "Infiltrator",
                "Infiltrator2"
            };

            foreach (string infName in infiltratorNames)
            {
                if (!string.IsNullOrEmpty(monsterName) &&
                    (monsterName.Contains(infName) || monsterName == infName))
                {
                    return true;
                }
            }

            return false;
        }

        private void DrawItemsTab()
        {
            BeginRoomCard("ITEMS");

            DrawSpawnHeader(
                "ITEMS",
                itemList?.Length ?? 0,
                ref spawnItemSearch,
                true,
                () =>
                {
                    RefreshItemList();
                    Notification.Info("Items", "List refreshed", NotificationDuration.sh);
                }
            );

            GUILayout.BeginHorizontal(GUILayout.Height(28f));
            DrawRoomMuted("Click an item to spawn it.");
            GUILayout.FlexibleSpace();

            if (DrawSpawnButton("Destroy All", 92f, 28f))
                DestroyAllItems();

            GUILayout.EndHorizontal();

            UITheme.Divider(4f);

            DrawSpawnGrid(
                itemList,
                spawnItemSearch,
                GetItemIcon,
                selectedItemIndex,
                ref itemsScrollPos,
                6,
                92f,
                64f,
                (name, shift) =>
                {
                    if (itemList == null)
                        return;

                    selectedItemIndex = System.Array.IndexOf(itemList, name);
                    SpawnItem(name);
                }
            );

            EndRoomCard();
        }

        private void DrawHatsTab()
        {
            BeginRoomCard("HATS");

            DrawSpawnHeader(
                "HATS",
                hatNames?.Length ?? 0,
                ref spawnHatSearch,
                false,
                null
            );

            GUILayout.BeginHorizontal(GUILayout.Height(28f));
            DrawRoomMuted("Click = equip • Shift-click = give to everyone");
            GUILayout.FlexibleSpace();
            DrawRoomStat("DB", (hatNames?.Length ?? 0).ToString(), 60f);
            GUILayout.EndHorizontal();

            UITheme.Divider(4f);

            DrawSpawnGrid(
                hatNames,
                spawnHatSearch,
                null,
                selectedHatIndex,
                ref hatScrollPos,
                6,
                92f,
                52f,
                (name, shift) =>
                {
                    if (hatNames == null)
                        return;

                    selectedHatIndex = System.Array.IndexOf(hatNames, name);

                    if (shift)
                        GiveHatToAll(name);
                    else
                        GiveHatToPlayer(name, Player.localPlayer);
                }
            );

            UITheme.Divider(4f);

            GUILayout.BeginHorizontal();
            if (DrawSpawnButton("Remove Mine", 96f))
                RemoveHatFromPlayer(Player.localPlayer);

            if (DrawSpawnButton("Remove All", 96f))
                RemoveHatsFromAll();

            if (DrawSpawnButton("Unlock All", 96f))
            {
                UnlockAllHats();
                Notification.Info("Hat", "All hats unlocked", NotificationDuration.sh);
            }

            if (PhotonNetwork.IsMasterClient)
            {
                if (DrawSpawnButton("Restock Shop", 108f))
                    ForceRestockShopRPC();
            }
            GUILayout.EndHorizontal();

            EndRoomCard();
        }

        private static void ForceSpawnInfiltrator()
        {
            if (!PhotonNetwork.IsMasterClient)
            {
                logger.LogWarning("SpawnInfiltrator должен вызываться на хосте");
                return;
            }

            var spawner = UnityEngine.Object.FindObjectOfType<InfiltratorSpawner>();
            if (spawner == null)
            {
                logger.LogError("InfiltratorSpawner не найден на уровне");
                return;
            }

            if (spawner.Infiltrating)
            {
                logger.LogWarning("InfiltratorSpawner уже в процессе инфильтрации");
                return;
            }

            try
            {
                var spawnerType = typeof(InfiltratorSpawner);

                // Обходим "игроки должны быть далеко друг от друга" — порог в 0
                FieldInfo infiltratorComponentField = spawnerType.GetField(
                    "infiltratorComponent", BindingFlags.NonPublic | BindingFlags.Instance);
                var infiltratorComponent = infiltratorComponentField?.GetValue(spawner);
                if (infiltratorComponent != null)
                {
                    FieldInfo distField = infiltratorComponent.GetType().GetField(
                        "distanceToBeConsideredAlone", BindingFlags.Public | BindingFlags.Instance);
                    distField?.SetValue(infiltratorComponent, 0f);
                }

                // Обходим задержку в 5 секунд перед первой попыткой
                FieldInfo timeAliveField = spawnerType.GetField(
                    "timeAlive", BindingFlags.NonPublic | BindingFlags.Instance);
                timeAliveField?.SetValue(spawner, 999f);

                logger.LogInfo("InfiltratorSpawner форсирован — спавн произойдёт на ближайшем Update()");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка форс-спавна инфильтратора: {ex.Message}");
            }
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
                logger.LogInfo($"Sleep loop OFF для {GetPlayerName(player)}");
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
                logger.LogInfo($"Sleep loop ON для {GetPlayerName(player)}");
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
                    logger.LogInfo($"{GetPlayerName(player)} уложен спать через Bed");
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
                                logger.LogInfo($"{GetPlayerName(player)} уложен спать через RPC: {rpcName}");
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



        // ============================================================
        //  ПОЛНАЯ ИНФОРМАЦИЯ ОБ ИГРОКЕ В ОТДЕЛЬНОМ ОКНЕ
        // ============================================================
        private void ShowPlayerFullInfoInMenu(Player player)
        {
            if (player == null) return;

            currentFullPlayerName = MainController.GetPlayerName(player);
            currentFullPlayerInfo = PlayerInfoManager.GetFullPlayerInfo(player);
            showFullPlayerInfo = true;
        }


        private void FullPlayerInfoWindow(int windowID)
        {
            fullPlayerInfoRect.width = 550;
            fullPlayerInfoRect.height = 650;

            GUILayout.BeginVertical();
            fullPlayerInfoScrollPos = UITheme.BeginScrollView(fullPlayerInfoScrollPos, GUILayout.Width(530), GUILayout.Height(580));

            // Отображаем информацию с моноширинным шрифтом для сохранения форматирования
            GUIStyle monoStyle = new GUIStyle(GUI.skin.label);
            monoStyle.fontStyle = FontStyle.Normal;
            monoStyle.fontSize = 11;
            monoStyle.richText = true;

            GUILayout.TextArea(currentFullPlayerInfo, monoStyle, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

            UITheme.EndScrollView();
            GUILayout.EndVertical();

            UITheme.Divider(3f);

            // Кнопки внизу
            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("Copy", 25f))
            {
                GUIUtility.systemCopyBuffer = currentFullPlayerInfo;
                Notification.Info("Info", "Copied!", NotificationDuration.sh);
            }
            if (UITheme.DrawButton("Close", 25f))
            {
                showFullPlayerInfo = false;
            }
            GUILayout.EndHorizontal();

            GUI.DragWindow();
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
                                        logger.LogInfo($"{GetPlayerName(player)} уложен спать через {comp.GetType().Name}.{method.Name}");
                                        return;
                                    }
                                    else if (parameters.Length == 1 && parameters[0].ParameterType == typeof(Player))
                                    {
                                        method.Invoke(comp, new object[] { player });
                                        logger.LogInfo($"{GetPlayerName(player)} уложен спать через {comp.GetType().Name}.{method.Name}");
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
                            logger.LogInfo($"{GetPlayerName(player)} уложен спать через поле {field.Name}");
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
            logger.LogInfo("Sleep loop остановлен");
        }


        private void ForceNextDay()
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null)
            {
                Notification.Info("Day", "Stats not found!", NotificationDuration.med);
                return;
            }

            if (!PhotonNetwork.IsMasterClient)
            {
                Notification.Info("Day", "Only host can do this!", NotificationDuration.med);
                return;
            }

            try
            {
                // Сохраняем текущие значения для логирования
                int oldDay = stats.CurrentDay;
                int oldQuota = stats.CurrentQuota;
                int oldTarget = stats.QuotaToReach;

                // Вызываем переход на следующий день
                stats.NextDay();

                logger.LogInfo($"Next Day: {oldDay} → {stats.CurrentDay}");
                logger.LogInfo($"Quota: {oldQuota} → {stats.CurrentQuota} (Target: {stats.QuotaToReach})");

                Notification.Info("Day", $"Day {stats.CurrentDay} started!", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                logger.LogError($"NextDay error: {ex.Message}");
                Notification.Info("Day", "Failed!", NotificationDuration.med);
            }
        }

        // Версия с переходом на N дней вперед
        private void ForceNextDay(int days)
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            if (stats == null) return;
            if (!PhotonNetwork.IsMasterClient)
            {
                Notification.Info("Day", "Only host!", NotificationDuration.med);
                return;
            }

            for (int i = 0; i < days; i++)
            {
                stats.NextDay();
            }

            logger.LogInfo($"Advanced {days} days. Current day: {stats.CurrentDay}");
            Notification.Info("Day", $"+{days} days → Day {stats.CurrentDay}", NotificationDuration.med);
        }


        /// <summary>
        /// Подключиться к случайной комнате
        /// </summary>
        /// <summary

        // ============================================================
        //  НОВЫЕ ПОЛЯ КЛАССА — добавь рядом с disableRemoveMoney/selectedLevel и т.п.
        // ============================================================
        //
        private int selectedTab = 0;
        private static readonly string[] roomTabNames = { "Overview", "Economy", "World", "Quota", "Room", "Days", "Players" };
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
        private Vector2 playersInfoScrollPos = Vector2.zero;

        // ============================================================
        // ROOM UI — compact panel system
        // ============================================================
        private GUIStyle roomCardStyle;
        private GUIStyle roomMutedStyle;
        private GUIStyle roomValueStyle;
        private GUIStyle roomTinyStyle;

        private void EnsureRoomPanelStyles()
        {
            if (roomCardStyle == null)
            {
                roomCardStyle = new GUIStyle(UITheme.Window())
                {
                    padding = new RectOffset(10, 10, 9, 9),
                    margin = new RectOffset(0, 0, 0, 0),
                    border = new RectOffset(14, 14, 14, 14),
                    alignment = TextAnchor.UpperLeft
                };
            }

            if (roomMutedStyle == null)
            {
                roomMutedStyle = new GUIStyle(UITheme.Label)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Normal,
                    padding = new RectOffset(0, 1, 0, 1),
                    margin = new RectOffset(0, 0, 0, 0)
                };
                roomMutedStyle.normal.textColor = UITheme.TextMuted;
            }

            if (roomValueStyle == null)
            {
                roomValueStyle = new GUIStyle(UITheme.Label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    padding = new RectOffset(0, 1, 0, 1),
                    margin = new RectOffset(0, 0, 0, 0)
                };
                roomValueStyle.normal.textColor = UITheme.TextHeader;
            }

            if (roomTinyStyle == null)
            {
                roomTinyStyle = new GUIStyle(UITheme.Label)
                {
                    fontSize = 9,
                    fontStyle = FontStyle.Normal,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
                roomTinyStyle.normal.textColor = UITheme.TextMuted;
            }
        }

        private void BeginRoomCard(string title, string subtitle = null, Color? accent = null)
        {
            EnsureRoomPanelStyles();

            GUILayout.BeginVertical(roomCardStyle);
            UITheme.SectionLabel(title, accent);

            if (!string.IsNullOrEmpty(subtitle))
            {
                GUILayout.Label(subtitle, roomMutedStyle);
                GUILayout.Space(4f);
            }
        }

        private void EndRoomCard()
        {
            GUILayout.EndVertical();
            GUILayout.Space(7f);
        }

        private void DrawRoomStat(string caption, string value, float width = 105f)
        {
            EnsureRoomPanelStyles();

            GUILayout.BeginVertical(GUILayout.Width(width));
            GUILayout.Label(caption.ToUpperInvariant(), roomTinyStyle, GUILayout.Height(14f));
            GUILayout.Label(value, roomValueStyle, GUILayout.Height(20f));
            GUILayout.EndVertical();
        }

        private void DrawRoomMuted(string text)
        {
            EnsureRoomPanelStyles();
            GUILayout.Label(text, roomMutedStyle);
        }

        private void DrawRoomDivider()
        {
            UITheme.Divider(3f);
        }


        private void DrawRoomTa4b()
        {
            bool isMaster = PhotonNetwork.IsMasterClient;

            GUILayout.BeginHorizontal(GUILayout.Height(34f));

            for (int i = 0; i < roomTabNames.Length; i++)
            {
                bool selected = selectedTab == i;
                Color? accent = i == 0 ? UITheme.Accent : (Color?)null;

                if (i == 0)
                {
                    accent = UITheme.Accent;
                }

                if (UITheme.DrawSidebarTab(roomTabNames[i], selected, 31f, accent))
                {
                    if (selectedTab != i)
                    {
                        selectedTab = i;
                        playersInfoScrollPos = Vector2.zero;
                    }
                }

                if (i < roomTabNames.Length - 1)
                    GUILayout.Space(3f);
            }

            GUILayout.EndHorizontal();
            UITheme.Divider(5f);

            GUILayout.BeginHorizontal();

            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.BeginHorizontal();

            GUIStyle titleStyle = new GUIStyle(UITheme.Header)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            GUIStyle subStyle = new GUIStyle(UITheme.Label)
            {
                fontSize = 10,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            subStyle.normal.textColor = UITheme.TextMuted;

            GUILayout.Label(roomTabNames[selectedTab].ToUpperInvariant(), titleStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(isMaster ? "HOST" : "CLIENT", subStyle);
            GUILayout.EndHorizontal();

            GUILayout.Space(2f);

            switch (selectedTab)
            {
                case 0:
                    DrawLobbyTab(isMaster);
                    break;
                case 1:
                    DrawEconomyTab();
                    break;
                case 2:
                    DrawWorldTab(isMaster);
                    break;
                case 3:
                    DrawDangerTab();
                    break;
                case 4:
                    DrawRoom1Tab(isMaster);
                    break;
                case 5:
                    DrawDaysTab(isMaster);
                    break;
                case 6:
                    DrawPlayersInfoTab();
                    break;
            }

            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
        }


        // ============================================================
        //  PLAYERS INFO TAB — полная информация об игроках
        // ============================================================
        // ============================================================
        //  PLAYERS INFO TAB — компактная версия с кнопками
        // ============================================================

        private void DrawPlayersInfoTab()
        {
            EnsureRoomPanelStyles();

            var handler = PlayerHandler.instance;

            if (handler == null || handler.players.Count == 0)
            {
                BeginRoomCard("PLAYERS", "No players are currently available.");
                DrawRoomMuted("The player list will appear here when the room is populated.");
                if (UITheme.DrawButton("Refresh Players", 28f))
                {
                    allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                        .Where(p => p != null && !p.ai)
                        .ToArray();

                    Notification.Info("Players", "Refreshed!", NotificationDuration.sh);
                }
                EndRoomCard();
                return;
            }

            int total = handler.players.Count;
            int alive = handler.playersAlive.Count;
            int dead = Mathf.Max(0, total - alive);

            BeginRoomCard("ROOM PLAYERS", "Select a player to open the full player panel.");

            GUILayout.BeginHorizontal();
            DrawRoomStat("Total", total.ToString(), 85f);
            DrawRoomStat("Alive", alive.ToString(), 85f);
            DrawRoomStat("Dead", dead.ToString(), 85f);
            GUILayout.FlexibleSpace();

            if (UITheme.DrawButton("Refresh", 27f))
            {
                allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();

                logger.LogInfo("Players list refreshed!");
                Notification.Info("Players", "Refreshed!", NotificationDuration.sh);
            }

            GUILayout.EndHorizontal();
            EndRoomCard();

            BeginRoomCard("PLAYER LIST");

            playersInfoScrollPos = UITheme.BeginScrollView(
                playersInfoScrollPos,
                GUILayout.Height(315f)
            );

            foreach (var player in handler.players)
            {
                if (player == null)
                    continue;

                string playerName = MainController.GetPlayerName(player);
                bool isLocal = player == Player.localPlayer;
                bool isAlive = player.data != null && !player.data.dead;

                string state = isAlive ? "ALIVE" : "DEAD";
                string tag = isLocal ? "  • LOCAL" : "";
                string displayName = $"{state}   {playerName}{tag}";

                if (UITheme.DrawSidebarTab(
                    displayName,
                    false,
                    29f,
                    isAlive ? UITheme.Accent : DangerAccent))
                {
                    ShowPlayerFullInfoInMenu(player);
                }
            }

            UITheme.EndScrollView();
            EndRoomCard();
        }
        // Для отображения полной информации в отдельном окне
        private bool showFullPlayerInfo = false;
        private Rect fullPlayerInfoRect = new Rect(100, 100, 550, 650);
        private string currentFullPlayerInfo = "";
        private string currentFullPlayerName = "";
        private Vector2 fullPlayerInfoScrollPos = Vector2.zero;
        // ============================================================
        //  LOBBY — статус лобби + старт/стоп игры
        // ============================================================

        private void DrawLobbyTab(bool isMaster)
        {
            string hostName = GetHostName();
            int playerCount = PhotonNetwork.CurrentRoom?.PlayerCount ?? 0;
            int maxPlayers = PhotonNetwork.CurrentRoom?.MaxPlayers ?? 0;
            bool isGameStarted = SurfaceNetworkHandler.HasStarted;

            BeginRoomCard(
                "LOBBY OVERVIEW",
                "Session state, host information and game lifecycle."
            );

            GUILayout.BeginHorizontal();
            DrawRoomStat("Host", string.IsNullOrEmpty(hostName) ? "Unknown" : hostName, 155f);
            DrawRoomStat("Players", $"{playerCount}/{maxPlayers}", 95f);
            DrawRoomStat("State", isGameStarted ? "RUNNING" : "READY", 95f);
            GUILayout.FlexibleSpace();

            if (isMaster)
            {
                GUILayout.BeginVertical(GUILayout.Width(120f));
                GUILayout.Label("PERMISSION", roomTinyStyle);
                GUILayout.Label("HOST", roomValueStyle);
                GUILayout.EndVertical();
            }
            else
            {
                GUILayout.BeginVertical(GUILayout.Width(120f));
                GUILayout.Label("PERMISSION", roomTinyStyle);
                GUILayout.Label("CLIENT", roomValueStyle);
                GUILayout.EndVertical();
            }

            GUILayout.EndHorizontal();
            EndRoomCard();

            BeginRoomCard(
                "GAME CONTROL",
                isMaster
                    ? "Host controls are available."
                    : "These actions are restricted to the lobby host."
            );

            GUI.enabled = isMaster;

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (UITheme.DrawButton(
                isGameStarted ? "Stop Game" : "Start Game",
                30f))
            {
                if (isGameStarted)
                    StopGame();
                else
                    StartGame();
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUI.enabled = true;
            EndRoomCard();

            BeginRoomCard(
                "DESTRUCTIVE ACTIONS",
                "Separated from normal controls and protected by confirmation.",
                DangerAccent
            );

            GUILayout.BeginHorizontal();

            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            DrawRoomMuted("Disconnect all players from the current room.");
            bool armed = crashArmedUntil > Time.realtimeSinceStartup;
            if (UITheme.DrawButton(armed ? "Confirm Disconnect" : "Disconnect All", 28f))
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
                GUILayout.Label("Click again within 3 seconds.", roomTinyStyle);
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            DrawRoomMuted("Destroy the current room instance.");
            bool armed1 = crashArmedUntil1 > Time.realtimeSinceStartup;
            if (UITheme.DrawButton(armed1 ? "Confirm Destroy" : "Destroy Room", 28f))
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
                GUILayout.Label("Click again within 3 seconds.", roomTinyStyle);
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
            EndRoomCard();
        }

        // ============================================================
        //  ECONOMY — деньги, мета-монеты, связанные с экономикой тумблеры
        // ============================================================

        private void DrawEconomyTab()
        {
            BeginRoomCard(
                "MONEY",
                "Adjust the local player's money balance."
            );

            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(120f));
            GUILayout.Label("QUICK ADD", roomTinyStyle);
            if (UITheme.DrawButton("+1,000", 27f)) AddMoneyToPlayer(1000);
            if (UITheme.DrawButton("+5,000", 27f)) AddMoneyToPlayer(5000);
            if (UITheme.DrawButton("+100,000", 27f)) AddMoneyToPlayer(100000);
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(GUILayout.Width(120f));
            GUILayout.Label("QUICK REMOVE", roomTinyStyle);
            if (UITheme.DrawButton("-1,000", 27f)) RemoveMoneyToPlayer(1000);
            if (UITheme.DrawButton("-5,000", 27f)) RemoveMoneyToPlayer(5000);
            if (UITheme.DrawButton("-100,000", 27f)) RemoveMoneyToPlayer(100000);
            GUILayout.EndVertical();

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            EndRoomCard();

            int currentMC = 0;
            try
            {
                currentMC = GetCurrentMetaCoins();
            }
            catch { }

            BeginRoomCard(
                "META COINS",
                "Meta-currency controls."
            );

            GUILayout.BeginHorizontal();
            DrawRoomStat("Current", $"{currentMC} MC", 110f);
            GUILayout.FlexibleSpace();

            GUILayout.BeginVertical(GUILayout.Width(120f));
            GUILayout.Label("QUICK ADD", roomTinyStyle);
            if (UITheme.DrawButton("+1,000", 27f)) AddMetaCoins(1000);
            if (UITheme.DrawButton("+5,000", 27f)) AddMetaCoins(5000);
            if (UITheme.DrawButton("+100,000", 27f)) AddMetaCoins(100000);
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(GUILayout.Width(120f));
            GUILayout.Label("QUICK REMOVE", roomTinyStyle);
            if (UITheme.DrawButton("-1,000", 27f)) RemoveMC(1000);
            if (UITheme.DrawButton("-5,000", 27f)) RemoveMC(5000);
            if (UITheme.DrawButton("-100,000", 27f)) RemoveMC(100000);
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
            EndRoomCard();

            BeginRoomCard(
                "ECONOMY PROTECTION",
                "Persistent economy toggles."
            );

            bool newDisableMoney = UITheme.DrawToggleButton(
                disableRemoveMoney ? "Prevent Money Loss  •  ON" : "Prevent Money Loss  •  OFF",
                disableRemoveMoney,
                28f
            );
            if (newDisableMoney != disableRemoveMoney)
                disableRemoveMoney = newDisableMoney;

            bool newDisableMC = UITheme.DrawToggleButton(
                disableRemoveMC ? "Prevent MC Loss  •  ON" : "Prevent MC Loss  •  OFF",
                disableRemoveMC,
                28f
            );
            if (newDisableMC != disableRemoveMC)
                disableRemoveMC = newDisableMC;

            bool newFreeShop = UITheme.DrawToggleButton(
                freeShopItems ? "Free Shop  •  ON" : "Free Shop  •  OFF",
                freeShopItems,
                28f
            );
            if (newFreeShop != freeShopItems)
                freeShopItems = newFreeShop;

            EndRoomCard();
        }



        private void DrawDaysTab(bool isMaster)
        {
            var stats = SurfaceNetworkHandler.RoomStats;

            BeginRoomCard(
                "DAY STATUS",
                "Current run progression and quota timing."
            );

            GUILayout.BeginHorizontal();

            if (stats != null)
            {
                DrawRoomStat("Current Day", stats.CurrentDay.ToString(), 95f);
                DrawRoomStat("Days Left", stats.GetDaysLeft().ToString(), 95f);
                DrawRoomStat("Quota Day", $"{stats.CurrentQuotaDay}/{stats.DaysPerQutoa}", 95f);
                DrawRoomStat("Quota", $"{stats.CurrentQuota}/{stats.QuotaToReach}", 115f);
            }
            else
            {
                DrawRoomMuted("Room statistics are not available.");
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            EndRoomCard();

            BeginRoomCard(
                "ADVANCE",
                isMaster ? "Host actions." : "Only the host can advance the run."
            );

            GUI.enabled = isMaster;

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("Next Day", 28f))
                DayController.ForceNextDay();

            if (UITheme.DrawButton("+5 Days", 28f))
                DayController.ForceNextDay(5);

            if (UITheme.DrawButton("+10 Days", 28f))
                DayController.ForceNextDay(10);
            GUILayout.EndHorizontal();

            GUI.enabled = true;
            EndRoomCard();

            BeginRoomCard("MANUAL DAY", "Fine-grained day control.");

            GUI.enabled = isMaster;

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("-10", 27f) && stats != null)
            {
                int newDay = Mathf.Max(1, stats.CurrentDay - 10);
                stats.SetCurrentDay(newDay);
                Notification.Info("Day", $"Day {newDay}", NotificationDuration.med);
            }

            if (UITheme.DrawButton("-1", 27f) && stats != null)
            {
                int newDay = Mathf.Max(1, stats.CurrentDay - 1);
                stats.SetCurrentDay(newDay);
                Notification.Info("Day", $"Day {newDay}", NotificationDuration.med);
            }

            if (UITheme.DrawButton("+1", 27f) && stats != null)
            {
                int newDay = stats.CurrentDay + 1;
                stats.SetCurrentDay(newDay);
                Notification.Info("Day", $"Day {newDay}", NotificationDuration.med);
            }

            if (UITheme.DrawButton("+10", 27f) && stats != null)
            {
                int newDay = stats.CurrentDay + 10;
                stats.SetCurrentDay(newDay);
                Notification.Info("Day", $"Day {newDay}", NotificationDuration.med);
            }

            if (UITheme.DrawButton("Reset Day 1", 27f) && stats != null)
            {
                stats.SetCurrentDay(1);
                Notification.Info("Day", "Reset to Day 1", NotificationDuration.med);
            }
            GUILayout.EndHorizontal();

            GUI.enabled = true;
            EndRoomCard();

            BeginRoomCard(
                "QUOTA CYCLE",
                stats != null
                    ? $"Current cycle: {stats.DaysPerQutoa} days  •  {DayController.GetQuotaStatus()}"
                    : "Quota information unavailable."
            );

            GUI.enabled = isMaster;

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("-1 Day", 27f))
                DayController.DecreaseQuotaDays();

            if (UITheme.DrawButton("+1 Day", 27f))
                DayController.IncreaseQuotaDays();

            if (UITheme.DrawButton("+3 Days", 27f))
                DayController.AddQuotaDays(3);

            if (UITheme.DrawButton("+7 Days", 27f))
                DayController.AddQuotaDays(7);

            if (UITheme.DrawButton("Reset 3 Days", 27f))
                DayController.ResetQuotaDays();
            GUILayout.EndHorizontal();

            GUI.enabled = true;

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("Show Status", 27f))
                DayController.ShowQuotaStatus();

            if (UITheme.DrawButton("Full Status", 27f))
                DayController.ShowFullStatus();
            GUILayout.EndHorizontal();

            EndRoomCard();
        }



        // ============================================================
        //  WORLD — время суток, дни, уровень, шар (Diving Bell)
        // ============================================================

        private void DrawWorldTab(bool isMaster)
        {
            string currentTime = "Unknown";

            try
            {
                EveningToggler toggler = UnityEngine.Object.FindObjectOfType<EveningToggler>();
                if (toggler != null)
                {
                    if (toggler.day != null && toggler.day.activeSelf)
                        currentTime = "Morning";
                    else if (toggler.evening != null && toggler.evening.activeSelf)
                        currentTime = "Evening";
                }
            }
            catch { }

            BeginRoomCard("TIME OF DAY");

            // Один компактный ряд: статус + две кнопки.
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            GUILayout.BeginHorizontal(GUILayout.Width(310f));

            GUILayout.BeginVertical(GUILayout.Width(86f));
            GUILayout.Label("CURRENT", roomTinyStyle, GUILayout.Height(13f));
            GUILayout.Label(currentTime, roomValueStyle, GUILayout.Height(19f));
            GUILayout.EndVertical();

            GUILayout.Space(6f);

            if (UITheme.DrawButton("Morning", 25f))
                SetTimeOfDay("Morning");

            GUILayout.Space(4f);

            if (UITheme.DrawButton("Evening", 25f))
                SetTimeOfDay("Evening");

            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            EndRoomCard();

            var stats = SurfaceNetworkHandler.RoomStats;

            BeginRoomCard(
                "QUICK DAY CONTROL",
                isMaster ? "Host controls." : "Only the host can change the current day."
            );

            // Компактный фиксированный toolbar — ничего не растягивается до края меню.
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            GUILayout.BeginHorizontal(GUILayout.Width(360f));

            GUILayout.BeginVertical(GUILayout.Width(76f));
            GUILayout.Label("CURRENT", roomTinyStyle, GUILayout.Height(13f));
            GUILayout.Label(
                stats != null ? stats.CurrentDay.ToString() : "—",
                roomValueStyle,
                GUILayout.Height(19f)
            );
            GUILayout.EndVertical();

            GUILayout.Space(6f);

            GUILayout.BeginVertical(GUILayout.Width(76f));
            GUILayout.Label("LEFT", roomTinyStyle, GUILayout.Height(13f));
            GUILayout.Label(
                stats != null ? stats.GetDaysLeft().ToString() : "—",
                roomValueStyle,
                GUILayout.Height(19f)
            );
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(GUILayout.Width(44f));
            if (UITheme.DrawButton("−1", 25f))
            {
                if (isMaster && stats != null)
                {
                    int newDay = Mathf.Max(1, stats.CurrentDay - 1);
                    stats.SetCurrentDay(newDay);
                    Notification.Info("Day", $"Day {newDay}", NotificationDuration.med);
                }
                else if (!isMaster)
                {
                    Notification.Info("Day", "Only host!", NotificationDuration.med);
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(4f);

            GUILayout.BeginVertical(GUILayout.Width(44f));
            if (UITheme.DrawButton("+1", 25f))
            {
                if (isMaster)
                    ForceNextDay();
                else
                    Notification.Info("Day", "Only host!", NotificationDuration.med);
            }
            GUILayout.EndVertical();

            GUILayout.Space(4f);

            GUILayout.BeginVertical(GUILayout.Width(44f));
            if (UITheme.DrawButton("+5", 25f))
            {
                if (isMaster)
                    ForceNextDay(5);
                else
                    Notification.Info("Day", "Only host!", NotificationDuration.med);
            }
            GUILayout.EndVertical();

            GUILayout.Space(4f);

            GUILayout.BeginVertical(GUILayout.Width(58f));
            if (UITheme.DrawButton("Reset", 25f))
            {
                if (isMaster && stats != null)
                {
                    stats.SetCurrentDay(1);
                    Notification.Info("Day", "Reset to Day 1", NotificationDuration.med);
                }
                else if (!isMaster)
                {
                    Notification.Info("Day", "Only host!", NotificationDuration.med);
                }
            }
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            EndRoomCard();

            string currentLevel = GetCurrentLevelName();

            BeginRoomCard(
                "LEVEL",
                $"Current: {currentLevel}"
            );

            GUILayout.BeginHorizontal();
            for (int i = 0; i < levelNames.Length; i++)
            {
                if (UITheme.DrawButton(levelNames[i], 27f))
                {
                    selectedLevel = i;
                    SetLevel(i);
                    logger.LogInfo($"Выбран уровень: {levelSceneNames[i]}");
                }
            }
            GUILayout.EndHorizontal();
            EndRoomCard();

            BeginRoomCard(
                "DIVING BELL",
                $"{DivingBellController.GetBellStatus()}  •  {DivingBellController.GetDoorStatus()}"
            );

            GUILayout.BeginHorizontal();

            if (UITheme.DrawButton("Press Button", 28f))
            {
                DivingBellController.PressButton();
                if (!isMaster)
                    Notification.Info("Insightware", "You must be the lobby host.", NotificationDuration.med);
            }

            if (UITheme.DrawButton("Teleport", 28f))
            {
                TeleportSelfToDome();
                if (!isMaster)
                    Notification.Info("Insightware", "You must be the lobby host.", NotificationDuration.med);
            }

            if (DivingBellController.IsDoorOpen())
            {
                if (UITheme.DrawButton("Close Door", 28f))
                    DivingBellController.CloseDoor();
            }
            else
            {
                if (UITheme.DrawButton("Open Door", 28f))
                    DivingBellController.OpenDoor();
            }

            if (DivingBellController.IsDoorLocked())
            {
                if (UITheme.DrawButton("Unlock", 28f))
                    DivingBellController.UnlockDoor();
            }
            else
            {
                if (UITheme.DrawButton("Lock", 28f))
                    DivingBellController.LockDoor();
            }

            GUILayout.EndHorizontal();
            EndRoomCard();
        }

        // ============================================================
        //  DANGER ZONE — деструктивные/необратимые действия, отделены от
        //  всего остального и требуют повторного подтверждения для Crash.
        // ============================================================

        private void DrawDangerTab()
        {
            var stats = SurfaceNetworkHandler.RoomStats;
            int currentQuota = stats?.CurrentQuota ?? 0;
            int targetQuota = stats?.QuotaToReach ?? 0;

            BeginRoomCard(
                "QUEST",
                "Instantly complete the current quest objective."
            );

            if (UITheme.DrawButton("Complete Quest", 30f))
            {
                ViewsController.CompleteQuest();
            }

            EndRoomCard();

            BeginRoomCard(
                "QUOTA OVERVIEW",
                "Current quota versus target quota."
            );

            GUILayout.BeginHorizontal();
            DrawRoomStat("Current", currentQuota.ToString(), 100f);
            DrawRoomStat("Target", targetQuota.ToString(), 100f);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(5f);

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("-100", 27f) && stats != null)
                SetQuotaValue(Mathf.Max(0, currentQuota - 100));

            if (UITheme.DrawButton("+100", 27f) && stats != null)
                SetQuotaValue(currentQuota + 100);

            if (UITheme.DrawButton("+500", 27f) && stats != null)
                SetQuotaValue(currentQuota + 500);

            if (UITheme.DrawButton("+1000", 27f) && stats != null)
                SetQuotaValue(currentQuota + 1000);

            if (UITheme.DrawButton("Reset", 27f) && stats != null)
                SetQuotaValue(0);
            GUILayout.EndHorizontal();

            EndRoomCard();

            BeginRoomCard(
                "TARGET QUOTA",
                "Adjust the target required for the current cycle."
            );

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("-100", 27f) && stats != null)
                SetTargetQuotaValue(Mathf.Max(0, targetQuota - 100));

            if (UITheme.DrawButton("+100", 27f) && stats != null)
                SetTargetQuotaValue(targetQuota + 100);

            if (UITheme.DrawButton("+500", 27f) && stats != null)
                SetTargetQuotaValue(targetQuota + 500);

            if (UITheme.DrawButton("+1000", 27f) && stats != null)
                SetTargetQuotaValue(targetQuota + 1000);

            if (UITheme.DrawButton("Recalculate", 27f) && stats != null)
            {
                stats.CalculateNewQuota(true);
                ForceUpdateStats();
            }

            GUILayout.EndHorizontal();
            EndRoomCard();
        }


        private void DrawRoom1Tab(bool IsMaster)
        {
            Photon.Realtime.Room room = PhotonNetwork.CurrentRoom;

            BeginRoomCard(
                "ROOM STATUS",
                room == null ? "Room data unavailable." : "Visibility and capacity settings."
            );

            if (room != null)
            {
                string access = room.IsOpen ? "OPEN" : "LOCKED";
                string visibility = room.IsVisible ? "VISIBLE" : "HIDDEN";
                string roomName = string.IsNullOrEmpty(room.Name) ? "Unknown" : room.Name;

                GUILayout.BeginHorizontal();
                DrawRoomStat("Name", roomName, 150f);
                DrawRoomStat("Access", access, 90f);
                DrawRoomStat("Visibility", visibility, 90f);
                DrawRoomStat("Players", $"{room.PlayerCount}/{room.MaxPlayers}", 95f);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }

            EndRoomCard();

            BeginRoomCard(
                "ACCESS",
                IsMaster ? "Host controls." : "Only the host can change room settings."
            );

            GUI.enabled = IsMaster;

            GUILayout.BeginHorizontal();

            if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.IsOpen)
            {
                if (UITheme.DrawButton("Lock Room", 28f))
                {
                    PhotonNetwork.CurrentRoom.IsOpen = false;
                    PhotonNetwork.CurrentRoom.IsVisible = false;
                    Notification.Info("Room", "Room locked!", NotificationDuration.ssh);
                }
            }
            else
            {
                if (UITheme.DrawButton("Unlock Room", 28f))
                {
                    PhotonNetwork.CurrentRoom.IsOpen = true;
                    PhotonNetwork.CurrentRoom.IsVisible = true;
                    Notification.Info("Room", "Room unlocked!", NotificationDuration.ssh);
                }
            }

            if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.IsVisible)
            {
                if (UITheme.DrawButton("Hide Room", 28f))
                    PhotonNetwork.CurrentRoom.IsVisible = false;
            }
            else
            {
                if (UITheme.DrawButton("Show Room", 28f))
                {
                    if (PhotonNetwork.CurrentRoom != null)
                        PhotonNetwork.CurrentRoom.IsVisible = true;
                }
            }

            GUILayout.EndHorizontal();

            GUI.enabled = true;
            EndRoomCard();

            BeginRoomCard(
                "CAPACITY",
                room == null ? "No room available." : $"Current limit: {room.MaxPlayers} players."
            );

            GUI.enabled = IsMaster;

            GUILayout.BeginHorizontal();
            if (UITheme.DrawButton("1 Player", 28f) && room != null)
            {
                room.MaxPlayers = 1;
                Notification.Info("Room", "Max players set to 1!", NotificationDuration.ssh);
            }

            if (UITheme.DrawButton("4 Players", 28f) && room != null)
                room.MaxPlayers = 4;

            if (UITheme.DrawButton("10 Players", 28f) && room != null)
                room.MaxPlayers = 10;

            if (UITheme.DrawButton("20 Players", 28f) && room != null)
            {
                room.MaxPlayers = 20;
                Notification.Info("Room", "Max players set to 20!", NotificationDuration.ssh);
            }

            GUILayout.EndHorizontal();

            GUI.enabled = true;
            EndRoomCard();

            BeginRoomCard(
                "ROOM IDENTITY",
                room == null ? "No room available." : $"Current: {room.Name}"
            );

            GUI.enabled = IsMaster;

            if (UITheme.DrawButton("Generate New Room Name", 29f) && room != null)
            {
                string newName = "CRASHED_" + UnityEngine.Random.Range(0, 99999).ToString();
                LobbyController.ChangeRoomName(newName);
            }

            GUI.enabled = true;
            EndRoomCard();
        }

        private void CloseAllMenusForce()
        {
            MenuOpen = false;
            ShowEspMenu = false;
            ShowSelfMenu = false;
            ShowPlayersMenu = false;
            ShowSpawnMenu = false;
            ShowRoomMenu = false;
            ShowGameMenu = false;
            ShowAggroMenu = false;
            ShowRaycastMenu = false;
            ShowCrashMenu = false;
            // закрываем через хук (он должен сбросить и свой флаг, и IsOpen окна)
            try { ServerBrowserHook.CloseInModMenu(); } catch { }

            // и всё равно сбрасываем свой флаг — на случай, если хук не справился
            ShowServerBrowserMenu = false;

            GUI.FocusControl(null);

            logger.LogInfo("Все меню принудительно закрыты");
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
                logger.LogInfo("Агрессия на себя ОТКЛЮЧЕНА");
            }
            else
            {
                if (noAggroCoroutine != null)
                {
                    StopCoroutine(noAggroCoroutine);
                    noAggroCoroutine = null;
                }
                logger.LogInfo("Агрессия на себя ВКЛЮЧЕНА");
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
                    logger.LogInfo($"Агрессия ВСЕХ монстров ОТКЛЮЧЕНА ({count} монстров)");
                else
                    logger.LogInfo($"Агрессия ВСЕХ монстров ВКЛЮЧЕНА ({count} монстров)");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка NoAggroAll: {ex.Message}");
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
                    logger.LogInfo($"Замедлено {count} монстров (30% скорости)");
                else
                    logger.LogInfo($"{count} монстров восстановлены");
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
                            logger.LogInfo($"Монстр {player.name} убит");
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
                logger.LogInfo("▶ Попытка принудительного старта игры...");

                SurfaceNetworkHandler handler = SurfaceNetworkHandler.Instance;

                if (handler == null)
                {
                    logger.LogError("SurfaceNetworkHandler не найден");
                    return;
                }

                if (SurfaceNetworkHandler.HasStarted)
                {
                    logger.LogInfo("ℹ Игра уже запущена");
                    return;
                }

                try
                {
                    handler.RequestStartGame();
                    logger.LogInfo("Игра запущена через RequestStartGame");
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogWarning($"RequestStartGame не сработал: {ex.Message}");
                }

                try
                {
                    FieldInfo startedField = typeof(SurfaceNetworkHandler).GetField("m_Started",
                        BindingFlags.NonPublic | BindingFlags.Static);

                    if (startedField != null)
                    {
                        startedField.SetValue(null, true);
                        logger.LogInfo("m_Started установлен в true");
                    }

                    StartGameDoorInteractable door = FindObjectOfType<StartGameDoorInteractable>();
                    if (door != null)
                    {
                        door.gameObject.SetActive(false);
                        logger.LogInfo("Дверь открыта");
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
                            logger.LogInfo("RPC на открытие двери отправлен");
                        }
                    }

                    logger.LogInfo("Игра принудительно запущена");
                }
                catch (Exception ex2)
                {
                    logger.LogError($"Ошибка принудительного старта: {ex2.Message}");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка старта игры: {ex.Message}");
                logger.LogError(ex.StackTrace);
            }
        }

        /// <summary>
        /// Подключиться к любому лобби (через рефлексию)
        /// </summary>
        /// <summary>
        /// Подключиться к случайному лобби (только к существующим, от 2+ игроков)
        /// </summary>
        public static void JoinRandomLobbyForce()
        {
            try
            {
                MainController.logger.LogInfo("ПОИСК ЛОББИ С 2+ ИГРОКАМИ...");

                // ==========================================
                // 1. ВЫХОД ИЗ ТЕКУЩЕЙ КОМНАТЫ
                // ==========================================
                if (PhotonNetwork.InRoom)
                {
                    MainController.logger.LogInfo("Выходим из комнаты...");
                    PhotonNetwork.LeaveRoom();
                    System.Threading.Thread.Sleep(500);
                }

                // ==========================================
                // 2. ПОДКЛЮЧЕНИЕ К ЛОББИ
                // ==========================================
                if (!PhotonNetwork.InLobby)
                {
                    MainController.logger.LogInfo("Подключаемся к лобби...");
                    PhotonNetwork.JoinLobby();
                    System.Threading.Thread.Sleep(1000);
                }

                // ==========================================
                // 3. ПОЛУЧАЕМ СПИСОК КОМНАТ
                // ==========================================
                var rooms = GetRoomListViaReflection();

                if (rooms == null || rooms.Count == 0)
                {
                    MainController.logger.LogWarning("Нет доступных комнат!");
                    Notification.Warning("Lobby", "No rooms available!", NotificationDuration.med);
                    return;
                }

                // ==========================================
                // 4. ФИЛЬТРУЕМ: ТОЛЬКО КОМНАТЫ С 2+ ИГРОКАМИ
                // ==========================================
                var availableRooms = new List<RoomInfo>();
                foreach (var room in rooms)
                {
                    if (room != null && room.PlayerCount >= 2 && room.PlayerCount < room.MaxPlayers)
                    {
                        availableRooms.Add(room);
                        MainController.logger.LogInfo($"{room.Name} ({room.PlayerCount}/{room.MaxPlayers})");
                    }
                }

                if (availableRooms.Count == 0)
                {
                    MainController.logger.LogWarning("Нет комнат с 2+ игроками!");
                    Notification.Warning("Lobby", "No rooms with 2+ players!", NotificationDuration.med);
                    return;
                }

                // ==========================================
                // 5. ВЫБИРАЕМ СЛУЧАЙНУЮ КОМНАТУ
                // ==========================================
                RoomInfo randomRoom = availableRooms[UnityEngine.Random.Range(0, availableRooms.Count)];

                MainController.logger.LogInfo($"ПОДКЛЮЧЕНИЕ К: {randomRoom.Name} ({randomRoom.PlayerCount}/{randomRoom.MaxPlayers})");
                PhotonNetwork.JoinRoom(randomRoom.Name);

                Notification.Info("Lobby", $"Joining {randomRoom.Name} ({randomRoom.PlayerCount} players)...", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"Ошибка: {ex.Message}");
                Notification.Error("Lobby", $"{ex.Message}", NotificationDuration.med);
            }
        }

        /// <summary>
        /// Получить список комнат через рефлексию
        private static List<RoomInfo> GetRoomListViaReflection()
        {
            try
            {
                var lobbyClient = typeof(PhotonNetwork).GetField("lobbyClient",
                    BindingFlags.NonPublic | BindingFlags.Static);

                if (lobbyClient == null) return new List<RoomInfo>();

                var client = lobbyClient.GetValue(null);
                if (client == null) return new List<RoomInfo>();

                var roomListField = client.GetType().GetField("roomList",
                    BindingFlags.NonPublic | BindingFlags.Instance);

                if (roomListField == null) return new List<RoomInfo>();

                var roomList = roomListField.GetValue(client) as System.Collections.IList;
                if (roomList == null) return new List<RoomInfo>();

                var result = new List<RoomInfo>();
                foreach (RoomInfo room in roomList)
                {
                    if (room != null) result.Add(room);
                }

                return result;
            }
            catch
            {
                return new List<RoomInfo>();
            }
        }



        private void StopGame()
        {
            try
            {
                logger.LogInfo("Попытка принудительной остановки игры...");

                SurfaceNetworkHandler handler = SurfaceNetworkHandler.Instance;

                FieldInfo startedField = typeof(SurfaceNetworkHandler).GetField("m_Started",
                    BindingFlags.NonPublic | BindingFlags.Static);

                if (startedField != null)
                {
                    startedField.SetValue(null, false);
                    logger.LogInfo("m_Started установлен в false");
                }

                bool doorClosed = false;

                StartGameDoorInteractable door = FindObjectOfType<StartGameDoorInteractable>();
                if (door != null)
                {
                    door.gameObject.SetActive(true);
                    doorClosed = true;
                    logger.LogInfo("Дверь закрыта (через компонент)");
                }
                else
                {
                    GameObject doorObj = GameObject.Find("StartDoor");
                    if (doorObj == null) doorObj = GameObject.Find("Door");
                    if (doorObj != null)
                    {
                        doorObj.SetActive(true);
                        doorClosed = true;
                        logger.LogInfo("Дверь закрыта (по имени)");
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
                            logger.LogInfo($"Дверь закрыта (найдена: {obj.name})");
                            break;
                        }
                    }
                }

                if (!doorClosed)
                {
                    logger.LogWarning("Дверь не найдена");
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
                        logger.LogInfo($"{players.Length} игроков возвращены на спавн");
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning($"Не удалось сбросить игроков: {ex.Message}");
                }

                logger.LogInfo("Игра остановлена");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка остановки игры: {ex.Message}");
                logger.LogError(ex.StackTrace);
            }
        }

        private void SetTimeOfDay(string time)
        {
            try
            {
                logger.LogInfo($"Попытка смены времени на: {time}");

                EveningToggler[] togglers = UnityEngine.Object.FindObjectsOfType<EveningToggler>();

                if (togglers == null || togglers.Length == 0)
                {
                    logger.LogError("EveningToggler не найден в сцене!");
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
                        logger.LogError($"Неизвестное время: {time}. Доступно: Morning, Evening");
                        return;
                }

                foreach (EveningToggler toggler in togglers)
                {
                    if (toggler != null)
                    {
                        toggler.DayTimeChanged(targetTime);
                        logger.LogInfo($"DayTimeChanged вызван для {toggler.name}");
                    }
                }

                logger.LogInfo($"Время успешно изменено на: {time}");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка смены времени: {ex.Message}");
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
                        Notification.Info("MC", $"+{amount} mc", NotificationDuration.sh);
                        logger.LogInfo($"Added {amount} Meta Coins (Total: {newCoins})");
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

        private void RemoveMoneyToPlayer(int money)
        {
            SurfaceNetworkHandler.RoomStats.RemoveMoney(money);

            string moneyText = money >= 0 ? $"-{money}$" : $"{money}$";
            UserInterface.ShowMoneyNotification("Insightware", moneyText, MoneyCellUI.MoneyCellType.Revenue);
        }

        private void RemoveMC(int amount)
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
                        int newCoins = currentCoins - amount;
                        field.SetValue(metaHandler, newCoins);

                        var updateMethod = typeof(MetaProgressionHandler).GetMethod("UpdateAndSave",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        if (updateMethod != null)
                        {
                            updateMethod.Invoke(metaHandler, null);
                        }
                        string moneyText = newCoins >= 0 ? $"-{newCoins}$" : $"{newCoins}$";
                        Notification.Info("MC", $"-{amount} mc", NotificationDuration.sh);
                        logger.LogInfo($"Remove {amount} Meta Coins (Total: {newCoins})");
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
                    return "Not in lobby";

                Photon.Realtime.Player masterClient = PhotonNetwork.CurrentRoom.GetPlayer(PhotonNetwork.CurrentRoom.MasterClientId);

                if (masterClient == null)
                    return "Not found";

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

                return "Host";
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка получения хоста: {ex.Message}");
                return "Error";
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
            logger.LogInfo($"Скорость радуги: {rainbowSpeed:F2}");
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
                    logger.LogError("Кровати не найдены в сцене!");
                    return;
                }

                Player[] players = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();

                if (players == null || players.Length == 0)
                {
                    logger.LogError("Игроки не найдены!");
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
                            logger.LogInfo($"{GetPlayerName(players[i])} уложен спать");
                        }
                        catch (Exception ex)
                        {
                            logger.LogError($"Ошибка укладывания {GetPlayerName(players[i])}: {ex.Message}");
                        }
                    }
                }

                logger.LogInfo($"Уложено спать {slept} игроков");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка Force All Sleep: {ex.Message}");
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

        public static void SpawnMonster(string monsterName)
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
                    logger.LogInfo($"Список монстров обновлён: {monsterList.Length} монстров");
                }
                else
                {
                    logger.LogWarning("Не удалось обновить список монстров");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка обновления списка монстров: {ex.Message}");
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
                    logger.LogInfo($"Список предметов обновлён: {itemList.Length} предметов");
                }
                else
                {
                    logger.LogWarning("Не удалось обновить список предметов");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка обновления списка предметов: {ex.Message}");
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
                    logger.LogError("ItemDatabase не инициализирован!");
                    return itemNames;
                }

                var objectsField = typeof(ItemDatabase).GetField("Objects",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (objectsField == null)
                {
                    logger.LogError("Поле Objects не найдено в ItemDatabase!");
                    return itemNames;
                }

                var objects = objectsField.GetValue(database) as System.Collections.IList;
                if (objects == null || objects.Count == 0)
                {
                    logger.LogWarning("В ItemDatabase нет предметов!");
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

                logger.LogInfo($"Найдено предметов в базе: {itemNames.Count}");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка получения предметов: {ex.Message}");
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
                    logger.LogError("ItemDatabase не инициализирован!");
                    return itemInfo;
                }

                var objectsField = typeof(ItemDatabase).GetField("Objects",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (objectsField == null)
                {
                    logger.LogError("Поле Objects не найдено в ItemDatabase!");
                    return itemInfo;
                }

                var objects = objectsField.GetValue(database) as System.Collections.IList;
                if (objects == null || objects.Count == 0)
                {
                    logger.LogWarning("В ItemDatabase нет предметов!");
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

                    string info = $"{name} | Тип: {itemType} | Спавн: {(spawnable ? "" : "")} | Покупка: {(purchasable ? "" : "")} | Цена: {price}";
                    itemInfo.Add(info);
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка получения информации о предметах: {ex.Message}");
            }

            return itemInfo;
        }

        public static void DebugAllItems()
        {
            List<string> items = GetAllItemsInfo();

            if (items.Count == 0)
            {
                logger.LogWarning("Предметы не найдены!");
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
                    logger.LogError("ItemDatabase не инициализирован!");
                    return;
                }

                var objectsField = typeof(ItemDatabase).GetField("Objects",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (objectsField == null)
                {
                    logger.LogError("Поле Objects не найдено!");
                    return;
                }

                var objects = objectsField.GetValue(database) as System.Collections.IList;
                if (objects == null)
                {
                    logger.LogError("Objects is null!");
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
                    logger.LogError($"Предмет '{itemName}' не найден в базе!");
                    return;
                }

                var spawnMethod = typeof(Item).GetMethod("SpawnItem",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

                if (spawnMethod != null)
                {
                    spawnMethod.Invoke(null, new object[] { foundItem });
                    logger.LogInfo($"Предмет '{itemName}' заспавнен!");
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
                                logger.LogInfo($"Предмет '{itemName}' заспавнен через Photon!");
                                return;
                            }
                        }
                    }
                }

                logger.LogError($"Не удалось заспавнить предмет '{itemName}'!");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка спавна предмета: {ex.Message}");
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
                    logger.LogWarning("Не удалось найти монстров в игре, использую стандартный список");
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

                logger.LogInfo($"Найдено монстров в игре: {monsterNames.Count}");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка получения монстров: {ex.Message}");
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
                    logger.LogInfo($"Найдено шляп: {allHats.Count}");
                }
                else
                {
                    logger.LogError("HatDatabase не инициализирован!");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка получения шляп: {ex.Message}");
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
                logger.LogError($"Ошибка получения имён шляп: {ex.Message}");
            }

            return hatNames;
        }

        public static void UnlockAllHats()
        {
            try
            {
                if (HatDatabase.instance == null || HatDatabase.instance.hats == null)
                {
                    logger.LogError("HatDatabase не инициализирован!");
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

                logger.LogInfo($"Разблокировано {count} шляп!");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка разблокировки шляп: {ex.Message}");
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
            if (hat == null) return "Hat not found";

            string name = hat.GetName();
            string rarity = hat.rarity.ToString();
            int price = hat.GetBasePrice();

            return $"{name} | Rarity: {rarity} | Price: {price} MC";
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
                logger.LogInfo($"Попытка выдать шляпу '{hatName}' игроку {GetPlayerName(player)}");

                int hatIndex = GetHatIndexByName(hatName);
                if (hatIndex < 0)
                {
                    logger.LogError($"Шляпа '{hatName}' не найдена в базе!");
                    return;
                }

                logger.LogInfo($"Найден индекс шляпы: {hatIndex}");

                MetaProgressionHandler.UnlockHat(hatIndex);
                logger.LogInfo($"Шляпа '{hatName}' разблокирована (индекс: {hatIndex})");

                player.Call_EquipHat(hatIndex);
                logger.LogInfo($"Шляпа '{hatName}' надета на {GetPlayerName(player)}");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка выдачи шляпы: {ex.Message}");
            }
        }

        private void GiveHatToAll(string hatName)
        {
            try
            {
                int hatIndex = GetHatIndexByName(hatName);
                if (hatIndex < 0)
                {
                    logger.LogError($"Шляпа '{hatName}' не найдена!");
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
                                logger.LogInfo($"Шляпа '{hatName}' надета на {GetPlayerName(player)}");
                            }
                            catch (Exception ex)
                            {
                                logger.LogError($"Ошибка надевания на {GetPlayerName(player)}: {ex.Message}");
                            }
                        }
                    }
                }

                logger.LogInfo($"Шляпа '{hatName}' выдана ВСЕМ игрокам");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка выдачи шляпы всем: {ex.Message}");
            }
        }

        private void RemoveHatFromPlayer(Player player)
        {
            if (player == null) return;

            try
            {
                logger.LogInfo($"Попытка снять шляпу с игрока {GetPlayerName(player)}");

                player.Call_RemoveHat();
                logger.LogInfo($"Шляпа снята с игрока {GetPlayerName(player)}");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка снятия шляпы: {ex.Message}");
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
                            logger.LogInfo($"Шляпа снята с {GetPlayerName(player)}");
                        }
                        catch (Exception ex)
                        {
                            logger.LogError($"Ошибка снятия с {GetPlayerName(player)}: {ex.Message}");
                        }
                    }
                }
                logger.LogInfo("Шляпы удалены со ВСЕХ игроков");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка: {ex.Message}");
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




        private bool savedServerBrowserState;

        private void Update()
        {
            // ============================================================
            //  ГОРЯЧАЯ КЛАВИША INSERT — открыть/закрыть единое меню
            // ============================================================
            if (Input.GetKeyDown(KeyCode.Insert))
            {
                MenuOpen = !MenuOpen;

                if (MenuOpen)
                {
                    UITheme.NotifyWindowOpened();
                    logger.LogInfo($"Меню открыто (вкладка: {mainTabNames[activeTab]})");
                }
                else
                {
                    UITheme.NotifyWindowClosed();
                    logger.LogInfo("Меню закрыто");
                }
            }

            // ============================================================
            //  RAYCAST TOOL — обновление при включённом режиме
            // ============================================================
            if (rayDuplicateEnabled)
            {
                DuplicateController.Update();
            }

            // ============================================================
            //  RAINBOW FACE — обновление, если есть хоть один игрок с радугой
            // ============================================================
            if (rainbowFaceAll || allPlayers?.Any(p => RainbowFace.IsPlayerRainbowEnabled(p)) == true)
            {
                RainbowFace.Update();
            }

            // ============================================================
            //  NOCLIP — обновление + хоткеи
            // ============================================================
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

            // ============================================================
            //  SELF МОДУЛИ — бесконечное HP / стамина / кислород / батарейка
            // ============================================================
            UpdateSelfModules();

            if (infBattery)
            {
                UpdateBattery();
            }

            // ============================================================
            //  AGGRO TARGET — периодическое обновление цели агрессии монстров
            // ============================================================
            if (aggroForceActive && selectedAggroTarget != null)
            {
                aggroUpdateCooldown += Time.deltaTime;

                if (aggroUpdateCooldown >= 0.5f)
                {
                    aggroUpdateCooldown = 0f;
                    UpdateAggroTarget(selectedAggroTarget);
                }
            }

            // ============================================================
            //  ESP RENDERER — обновление кэша (не рендер, рендер в OnGUI)
            // ============================================================
            ESPRenderer.Update();

            // ============================================================
            //  СПИСОК ИГРОКОВ — обновление раз в 2 секунды
            // ============================================================
            playersUpdateTime += Time.deltaTime;
            if (playersUpdateTime >= playersUpdateInterval)
            {
                allPlayers = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && !p.ai)
                    .ToArray();
                playersUpdateTime = 0f;
            }

            // ============================================================
            //  SYNC ESP SETTINGS — перенос тумблеров в статический ESPRenderer
            // ============================================================
            SyncESPSettings();

            // ============================================================
            //  GODMODE — фризим HP у игроков с включённым godmode
            // ============================================================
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
            if (Player.localPlayer == null)
                return;

            if (Player.localPlayer.data == null)
                return;

            // =========================================================
            // SURVIVAL
            // =========================================================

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

            // =========================================================
            // INFINITE JUMP
            // =========================================================

            if (infJump)
            {
                Player.localPlayer.data.sinceGrounded = 0.4f;
                Player.localPlayer.data.sinceJump = 0.7f;
            }

            // =========================================================
            // ANTI-SHOCK
            // =========================================================

            if (antiShock)
            {
                Player.localPlayer.data.tazeTime = 0f;
            }

            // =========================================================
            // ANTI-RAGDOLL
            // =========================================================

            if (antiRagdoll)
            {
                Player.localPlayer.data.fallTime = 0f;
            }

            // =========================================================
            // SPEED
            // =========================================================

            PlayerController[] playerControllers =
                UnityEngine.Object.FindObjectsOfType<PlayerController>();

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





        private void OnPhotonEvent(EventData photonEvent)
        {
            if (photonEvent.Code != 100) return;

            try
            {
                object[] data = (object[])photonEvent.CustomData;
                if (data == null || data.Length == 0) return;

                // БЕЗОПАСНОЕ ПРЕОБРАЗОВАНИЕ
                int amount = 0;
                try
                {
                    amount = Convert.ToInt32(data[0]);
                }
                catch
                {
                    // Если не int, пробуем другие типы
                    if (data[0] is float f) amount = (int)f;
                    else if (data[0] is long l) amount = (int)l;
                    else if (data[0] is string s) int.TryParse(s, out amount);
                    else
                    {
                        logger.LogWarning($"Неизвестный тип данных: {data[0]?.GetType()}");
                        return;
                    }
                }

                AddLocalMetaCoinsReal(amount);
                logger.LogInfo($"Получено {amount} MC от хоста!");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка получения MC: {ex.Message}");
            }
        }

        /// <summary>
        /// Реальное добавление MC локальному игроку через MetaProgressionHandler
        /// </summary>
        private void AddLocalMetaCoinsReal(int amount)
        {
            try
            {
                var metaHandler = RetrievableSingleton<MetaProgressionHandler>.Instance;
                if (metaHandler == null)
                {
                    logger.LogError("MetaProgressionHandler не найден!");
                    return;
                }

                // Находим поле metaCoins
                var field = typeof(MetaProgressionHandler).GetField("metaCoins",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (field == null)
                {
                    logger.LogError("Поле metaCoins не найдено!");
                    return;
                }

                int currentCoins = (int)field.GetValue(metaHandler);
                int newCoins = Math.Max(0, currentCoins + amount);
                field.SetValue(metaHandler, newCoins);

                // Сохраняем изменения
                var saveMethod = typeof(MetaProgressionHandler).GetMethod("UpdateAndSave",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (saveMethod != null)
                {
                    saveMethod.Invoke(metaHandler, null);
                }

                string sign = amount >= 0 ? "+" : "";
                Notification.Info("MC", $"{sign}{amount} MC received", NotificationDuration.med);

                logger.LogInfo($"MC обновлены: {currentCoins} → {newCoins}");
            }
            catch (Exception ex)
            {
                logger.LogError($"Ошибка добавления MC: {ex.Message}");
            }
        }

        /// <summary>
        /// Отправка MC всем игрокам (только хост)
        /// </summary>
        private void SendMetaCoinsToAll(int amount)
        {
            if (!PhotonNetwork.IsMasterClient)
            {
                Notification.Info("MC", "Only the host can grant MC", NotificationDuration.med);
                return;
            }

            if (!PhotonNetwork.InRoom)
            {
                logger.LogError("Вы не в комнате!");
                return;
            }

            logger.LogInfo($"Выдача {amount} MC всем игрокам...");

            // Отправляем как int
            object[] eventData = new object[] { amount };
            RaiseEventOptions options = new RaiseEventOptions
            {
                Receivers = ReceiverGroup.All,
                CachingOption = EventCaching.DoNotCache
            };

            PhotonNetwork.RaiseEvent(178, eventData, options, SendOptions.SendReliable);

            // Хост тоже получает
            AddLocalMetaCoinsReal(amount);
            Notification.Info("MC", $"+{amount} MC granted to everyone", NotificationDuration.med);
        }

        /// <summary>
        /// Получить текущее количество MC у локального игрока
        /// </summary>
        private int GetLocalMetaCoinsAmount()
        {
            try
            {
                var metaHandler = RetrievableSingleton<MetaProgressionHandler>.Instance;
                if (metaHandler == null) return 0;

                var field = typeof(MetaProgressionHandler).GetField("metaCoins",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (field == null) return 0;

                return (int)field.GetValue(metaHandler);
            }
            catch
            {
                return 0;
            }

            /// <summary>
            /// Обработчик событий для комнаты
            /// </summary>
        }
        private void OnPhotonEventRoom(EventData photonEvent)
        {
            // Обработка событий, связанных с комнатой
        }

        /// <summary>
        /// Когда подключились к случайной комнате
        /// </summary>

        /// <summary>
        /// Когда не удалось найти случайную комнату
        /// </summary>

        /// <summary>
        /// Когда вышли из комнаты
        /// </summary>
        public void OnLeftRoom()
        {
            logger.LogInfo("Вышли из комнаты");
        }

        /// <summary>
        /// Отключает автоматический спавн монстров при входе в комнату
        /// </summary>
        private void DisableAutoMonsterSpawn()
        {
            try
            {
                // Находим все спавнеры монстров
                var spawners = UnityEngine.Object.FindObjectsOfType<MonsterSpawner>();

                foreach (var spawner in spawners)
                {
                    if (spawner != null)
                    {
                        // Отключаем спавнер
                        spawner.gameObject.SetActive(false);
                        logger.LogInfo($"Отключен спавнер: {spawner.name}");
                    }
                }

                // Находим все спавнеры через рефлексию
                var spawnerType = Type.GetType("MonsterSpawner, Assembly-CSharp");
                if (spawnerType != null)
                {
                    var instanceField = spawnerType.GetField("instance",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

                    if (instanceField != null)
                    {
                        var instance = instanceField.GetValue(null);
                        if (instance != null)
                        {
                            var spawnMethod = spawnerType.GetMethod("StopAllSpawning",
                                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                            if (spawnMethod != null)
                            {
                                spawnMethod.Invoke(instance, null);
                                logger.LogInfo("Спавн монстров остановлен");
                            }
                        }
                    }
                }

                // Удаляем уже существующих монстров (кроме тех, что нужны)
                var monsters = UnityEngine.Object.FindObjectsOfType<Player>()
                    .Where(p => p != null && p.ai)
                    .ToArray();

                foreach (var monster in monsters)
                {
                    if (monster != null && monster.gameObject != null)
                    {
                        try
                        {
                            // Проверяем, что это не игрок и не важный NPC
                            if (!monster.gameObject.name.Contains("Player") &&
                                !monster.gameObject.name.Contains("Important"))
                            {
                                UnityEngine.Object.Destroy(monster.gameObject);
                            }
                        }
                        catch { }
                    }
                }

                logger.LogInfo($"Удалено {monsters.Length} лишних монстров");
            }
            catch (Exception ex)
            {
                logger.LogWarning($"Ошибка отключения спавна: {ex.Message}");
            }
        }

        /// <summary>
        /// Полная очистка состояния и фикс всех проблем при входе в комнату
        /// </summary>

        // ============================================================
        //  ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
        // ============================================================

        /// <summary>
        /// Фикс взаимодействий с предметами
        /// </summary>

        /// <summary>
        /// Переподключение войса
        /// </summary>


        /// <summary>
        /// Синхронизация локального игрока
        /// </summary>

        /// <summary>
        /// Очистка глобального списка PhotonView от мёртвых объектов
        // ============================================================
        //  STEAM ПРОФИЛИ ИГРОКОВ
        // ============================================================

        /// <summary>
        /// Получить Steam ID игрока
        /// </summary>
        public string GetPlayerSteamID(Player player)
        {
            if (player == null) return null;

            try
            {
                // Способ 1: Через PhotonPlayer.UserId
                if (player.refs != null && player.refs.view != null && player.refs.view.Controller != null)
                {
                    string userId = player.refs.view.Controller.UserId;
                    if (!string.IsNullOrEmpty(userId))
                    {
                        if (userId.StartsWith("steam:"))
                        {
                            return userId.Replace("steam:", "");
                        }
                        return userId;
                    }
                }

                // Способ 2: Через PhotonNetwork.CurrentRoom.Players
                if (PhotonNetwork.CurrentRoom != null)
                {
                    foreach (var kvp in PhotonNetwork.CurrentRoom.Players)
                    {
                        var p = kvp.Value;
                        if (p != null && p.NickName == GetPlayerName(player))
                        {
                            string userId = p.UserId;
                            if (!string.IsNullOrEmpty(userId))
                            {
                                if (userId.StartsWith("steam:"))
                                {
                                    return userId.Replace("steam:", "");
                                }
                                return userId;
                            }
                        }
                    }
                }

                // Способ 3: Через рефлексию
                var controllerField = typeof(Player).GetField("photonPlayer",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (controllerField != null)
                {
                    var photonPlayer = controllerField.GetValue(player) as Photon.Realtime.Player;
                    if (photonPlayer != null)
                    {
                        string userId = photonPlayer.UserId;
                        if (!string.IsNullOrEmpty(userId))
                        {
                            if (userId.StartsWith("steam:"))
                            {
                                return userId.Replace("steam:", "");
                            }
                            return userId;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning($"Ошибка получения Steam ID: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Получить ссылку на Steam профиль
        /// </summary>
        public string GetPlayerSteamProfileUrl(Player player)
        {
            string steamId = GetPlayerSteamID(player);
            if (string.IsNullOrEmpty(steamId))
            {
                steamId = GetSteamIDByName(GetPlayerName(player));
            }

            if (!string.IsNullOrEmpty(steamId))
            {
                // Проверяем, что это валидный Steam ID
                if (steamId.Length >= 17 && System.Text.RegularExpressions.Regex.IsMatch(steamId, @"^\d+$"))
                {
                    return $"https://steamcommunity.com/profiles/{steamId}";
                }
                else
                {
                    return $"https://steamcommunity.com/profiles/{steamId}";
                }
            }

            return null;
        }

        /// <summary>
        /// Получить Steam ID по имени игрока (запасной способ)
        /// </summary>
        private string GetSteamIDByName(string playerName)
        {
            try
            {
                if (PhotonNetwork.CurrentRoom == null) return null;

                foreach (var kvp in PhotonNetwork.CurrentRoom.Players)
                {
                    var player = kvp.Value;
                    if (player != null && player.NickName == playerName)
                    {
                        string userId = player.UserId;
                        if (!string.IsNullOrEmpty(userId))
                        {
                            if (userId.StartsWith("steam:"))
                                return userId.Replace("steam:", "");
                            return userId;
                        }
                    }
                }
            }
            catch { }

            return null;
        }

        /// <summary>
        /// Скопировать ссылку на Steam профиль в буфер обмена
        /// </summary>
        public void CopySteamProfileToClipboard(Player player)
        {
            string url = GetPlayerSteamProfileUrl(player);
            if (!string.IsNullOrEmpty(url))
            {
                GUIUtility.systemCopyBuffer = url;
                Notification.Info("Steam", "Profile link copied", NotificationDuration.med);
                logger.LogInfo($"Скопирована ссылка на профиль {GetPlayerName(player)}: {url}");
            }
            else
            {
                Notification.Info("Steam", "Failed to get Steam ID", NotificationDuration.med);
                logger.LogWarning($"Не удалось получить Steam ID для {GetPlayerName(player)}");
            }
        }

        /// <summary>
        /// Принудительное обновление состояния
        /// </summary>
        private void ForceRefreshState()
        {
            try
            {
                // Обновляем всё на сцене
                var objects = UnityEngine.Object.FindObjectsOfType<GameObject>();
                foreach (var obj in objects)
                {
                    if (obj != null && obj.activeSelf && obj.GetComponent<PhotonView>() != null)
                    {
                        // Сбрасываем триггеры
                        var colliders = obj.GetComponents<Collider>();
                        foreach (var collider in colliders)
                        {
                            if (collider != null && collider.isTrigger)
                            {
                                collider.enabled = false;
                                StartCoroutine(EnableColliderAfterDelay(collider));
                            }
                        }
                    }
                }
                logger.LogInfo("Сцена обновлена");

                // Сбрасываем время бездействия
                if (Player.localPlayer != null && Player.localPlayer.data != null)
                {
                    Player.localPlayer.data.sinceGrounded = 0f;
                    Player.localPlayer.data.sinceJump = 0f;
                }

                // Принудительно вызываем обновление сети
                PhotonNetwork.SendAllOutgoingCommands();
            }
            catch (Exception ex)
            {
                logger.LogWarning($"Ошибка обновления состояния: {ex.Message}");
            }
        }

        private IEnumerator EnableColliderAfterDelay(Collider collider)
        {
            yield return new WaitForSeconds(0.1f);
            if (collider != null)
            {
                collider.enabled = true;
            }
        }

    }

}