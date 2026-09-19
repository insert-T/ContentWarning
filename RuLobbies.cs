using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// 🇷🇺 Russian Lobbies — поиск комнат через OnRoomListUpdate
    /// </summary>
    public class RussianLobbies : MonoBehaviourPunCallbacks
    {
        private static RussianLobbies _instance;
        private static List<RoomInfo> cachedRooms = new List<RoomInfo>();
        private static bool isRefreshing = false;
        private static string searchFilter = "";
        private static Vector2 scrollPos = Vector2.zero;
        private static bool showOnlyRussian = true;
        private static float lastRefreshTime = 0f;
        private static bool isConnected = false;

        public static RussianLobbies Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("RussianLobbies");
                    _instance = go.AddComponent<RussianLobbies>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // Подписываемся на события
            PhotonNetwork.AddCallbackTarget(this);
        }

        private void OnDestroy()
        {
            PhotonNetwork.RemoveCallbackTarget(this);
        }

        // ==========================================
        //  ОБНОВЛЕНИЕ СПИСКА КОМНАТ (автоматически)
        // ==========================================
        public override void OnRoomListUpdate(List<RoomInfo> roomList)
        {
            // Это вызывается Photon автоматически при изменении списка комнат
            UpdateRoomList(roomList);
            MainController.logger.LogInfo($"🇷🇺 Обновлён список комнат: {cachedRooms.Count} комнат");
        }

        private void UpdateRoomList(List<RoomInfo> roomList)
        {
            cachedRooms.Clear();

            foreach (var room in roomList)
            {
                if (room == null) continue;
                if (!room.IsOpen) continue; // Не показываем закрытые комнаты

                // Проверяем регион
                bool isRussian = IsRussianRoom(room);

                // Фильтр по региону
                if (showOnlyRussian && !isRussian) continue;

                // Фильтр по поиску
                if (!string.IsNullOrEmpty(searchFilter))
                {
                    string name = room.Name ?? "";
                    if (!name.ToLower().Contains(searchFilter.ToLower())) continue;
                }

                cachedRooms.Add(room);
            }

            // Сортируем
            cachedRooms = cachedRooms
                .OrderByDescending(r => IsRussianRoom(r))
                .ThenByDescending(r => r.PlayerCount)
                .ToList();

            lastRefreshTime = Time.time;
        }

        // ==========================================
        //  ПРОВЕРКА РУССКОЙ КОМНАТЫ
        // ==========================================
        private static bool IsRussianRoom(RoomInfo room)
        {
            if (room == null) return false;

            string name = room.Name ?? "";

            // Проверка по кириллице
            if (System.Text.RegularExpressions.Regex.IsMatch(name, @"[а-яА-Я]"))
                return true;

            // Проверка по ключевым словам
            string[] keywords = { "рус", "ru", "rus", "РУС", "RU", "RUS", "cyka", "blyat", "сука" };
            foreach (string keyword in keywords)
            {
                if (name.ToLower().Contains(keyword.ToLower()))
                    return true;
            }

            return false;
        }

        // ==========================================
        //  ПУБЛИЧНЫЕ МЕТОДЫ
        // ==========================================

        /// <summary>
        /// Принудительное обновление списка
        /// </summary>
        public static void RefreshLobbies()
        {
            if (isRefreshing) return;

            try
            {
                isRefreshing = true;

                // Запрашиваем список комнат через Photon
                if (PhotonNetwork.InLobby)
                {
                    // Если в лобби - обновляем
                    PhotonNetwork.GetCustomRoomList(TypedLobby.Default, "");
                }
                else
                {
                    // Если не в лобби - подключаемся
                    PhotonNetwork.JoinLobby();
                }

                MainController.logger.LogInfo($"🇷🇺 Обновление списка комнат...");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка обновления: {ex.Message}");
            }
            finally
            {
                isRefreshing = false;
            }
        }

        /// <summary>
        /// Подключиться к комнате
        /// </summary>
        public static void JoinRoom(RoomInfo room)
        {
            if (room == null) return;

            try
            {
                if (PhotonNetwork.InRoom)
                {
                    PhotonNetwork.LeaveRoom();
                }

                MainController.logger.LogInfo($"🇷🇺 Подключение к {room.Name}...");
                PhotonNetwork.JoinRoom(room.Name);
                Notification.Info("Lobby", $"🇷🇺 Joining {room.Name}...", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка: {ex.Message}");
                Notification.Error("Lobby", $"❌ {ex.Message}", NotificationDuration.med);
            }
        }

        /// <summary>
        /// Создать комнату
        /// </summary>
        public static void CreateRussianRoom(string roomName = "Russian Room")
        {
            try
            {
                if (PhotonNetwork.InRoom)
                {
                    PhotonNetwork.LeaveRoom();
                }

                RoomOptions options = new RoomOptions
                {
                    MaxPlayers = 20,
                    IsOpen = true,
                    IsVisible = true
                };

                PhotonNetwork.CreateRoom(roomName, options);
                Notification.Info("Lobby", $"🇷🇺 Created: {roomName}", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                Notification.Error("Lobby", $"❌ {ex.Message}", NotificationDuration.med);
            }
        }

        /// <summary>
        /// Случайная русская комната
        /// </summary>
        public static void JoinRandomRussianRoom()
        {
            try
            {
                var russianRooms = cachedRooms
                    .Where(r => IsRussianRoom(r) && r.IsOpen)
                    .ToList();

                if (russianRooms.Count == 0)
                {
                    Notification.Info("Lobby", "❌ No Russian rooms!", NotificationDuration.med);
                    CreateRussianRoom("Russian Room " + UnityEngine.Random.Range(100, 999));
                    return;
                }

                RoomInfo randomRoom = russianRooms[UnityEngine.Random.Range(0, russianRooms.Count)];
                JoinRoom(randomRoom);
            }
            catch (Exception ex)
            {
                Notification.Error("Lobby", $"❌ {ex.Message}", NotificationDuration.med);
            }
        }

        /// <summary>
        /// Подключиться к региону RU
        /// </summary>
        public static void ConnectToRussianRegion()
        {
            try
            {
                if (PhotonNetwork.InRoom)
                {
                    PhotonNetwork.LeaveRoom();
                }

                // Отключаемся и подключаемся к региону RU
                PhotonNetwork.Disconnect();
                PhotonNetwork.ConnectToRegion("ru");

                Notification.Info("Lobby", "🌍 Connecting to RU region...", NotificationDuration.med);
                MainController.logger.LogInfo("🇷🇺 Подключение к региону RU");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка: {ex.Message}");
                Notification.Error("Lobby", $"❌ {ex.Message}", NotificationDuration.med);
            }
        }

        // ==========================================
        //  СВОЙСТВА
        // ==========================================

        public static List<RoomInfo> GetRooms()
        {
            return cachedRooms.ToList();
        }

        public static void SetFilter(string filter)
        {
            searchFilter = filter;
            // Обновляем список с новым фильтром
            if (PhotonNetwork.InLobby)
            {
                PhotonNetwork.GetCustomRoomList(TypedLobby.Default, "");
            }
        }

        public static void SetShowOnlyRussian(bool value)
        {
            showOnlyRussian = value;
            // Обновляем список
            if (PhotonNetwork.InLobby)
            {
                PhotonNetwork.GetCustomRoomList(TypedLobby.Default, "");
            }
        }

        public static int GetRoomCount()
        {
            return cachedRooms.Count;
        }

        public static int GetTotalPlayers()
        {
            return cachedRooms.Sum(r => r.PlayerCount);
        }
    }
}