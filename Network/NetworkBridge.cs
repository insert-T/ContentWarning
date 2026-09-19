using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace ContentWarning.Network
{
    /// <summary>
    /// ════════════════════════════════════════════════════════════════════
    /// 🌉 NETWORK BRIDGE
    /// ════════════════════════════════════════════════════════════════════
    ///
    /// Модель: ЛЮБОЙ клиент может вызвать зарегистрированную функцию.
    /// Вызов уходит ХОСТУ, хост проверяет и выполняет её у себя,
    /// затем рассылает результат ВСЕМ остальным клиентам, чтобы
    /// функция выполнилась одинаково у всех игроков.
    ///
    /// ВАЖНО: выполняются ТОЛЬКО функции, явно зарегистрированные через
    /// RegisterHandler. Никакого reflection по произвольным типам/методам —
    /// это была дыра безопасности в исходной версии (любой клиент мог
    /// прислать пакет с TargetType/TargetMethod и вызвать что угодно).
    ///
    /// 📦 ИСПОЛЬЗОВАНИЕ:
    ///
    ///   // где-то в Awake / инициализации мода (должно быть ОДИНАКОВО
    ///   // зарегистрировано на всех клиентах — сервера у игры нет,
    ///   // "сервер" эмулирует хост):
    ///   NetworkBridge.Register("SpawnItem", args =>
    ///   {
    ///       float x = Convert.ToSingle(args[0]);
    ///       float y = Convert.ToSingle(args[1]);
    ///       float z = Convert.ToSingle(args[2]);
    ///       MySpawnItemFunction(x, y, z); // твоя обычная клиентская функция
    ///       return null;
    ///   });
    ///
    ///   // вызов с любого клиента (в т.ч. не хоста):
    ///   NetworkBridge.Call("SpawnItem", 1.5f, 2f, 0f);
    ///
    ///   // если нужен результат/подтверждение:
    ///   var result = await NetworkBridge.CallAsync("SpawnItem", 1.5f, 2f, 0f);
    ///
    /// ════════════════════════════════════════════════════════════════════
    /// </summary>
    public class NetworkBridge : MonoBehaviourPunCallbacks
    {
        #region ███████████ Singleton ███████████

        private static NetworkBridge _instance;
        private static readonly object _lock = new object();
        private static bool _isInitialized = false;

        public static NetworkBridge Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            GameObject go = new GameObject("NetworkBridge");
                            DontDestroyOnLoad(go);
                            _instance = go.AddComponent<NetworkBridge>();
                            _instance.Initialize();
                        }
                    }
                }
                return _instance;
            }
        }

        #endregion

        #region ███████████ Конфигурация ███████████

        // Коды пользовательских событий (0-199 — Photon резервирует 200-255 под системные события)
        private const byte EVENT_COMMAND_REQUEST = 10;  // клиент -> хост: "выполни, пожалуйста"
        private const byte EVENT_COMMAND_EXECUTE = 11;  // хост -> все: "выполните это у себя"
        private const byte EVENT_PING = 12;
        private const byte EVENT_PONG = 13;

        private const float COMMAND_TIMEOUT = 5f;
        private const float PING_INTERVAL = 10f;
        private const float CLEANUP_INTERVAL = 1f;
        private const int MAX_COMMAND_HISTORY = 1000;

        #endregion

        #region ███████████ Структуры данных ███████████

        public enum CommandStatus
        {
            Pending,
            Completed,
            Failed,
            Timeout
        }

        [Serializable]
        public class NetworkCommand
        {
            public string CommandId;
            public string CommandName;
            public object[] Parameters;
            public int SenderActorId;
            public DateTime CreatedAt;

            public NetworkCommand()
            {
                CommandId = Guid.NewGuid().ToString();
                CreatedAt = DateTime.UtcNow;
                Parameters = new object[0];
            }

            public NetworkCommand(string commandName, params object[] parameters) : this()
            {
                CommandName = commandName;
                Parameters = parameters ?? new object[0];
            }
        }

        public class CommandResult
        {
            public string CommandId;
            public string CommandName;
            public CommandStatus Status;
            public object Result;
            public string Error;
            public DateTime StartedAt;
            public DateTime CompletedAt;

            public bool Success => Status == CommandStatus.Completed;

            public override string ToString()
            {
                return $"[{CommandId}] {CommandName} => {(Success ? "✅ SUCCESS" : $"❌ {Error}")}";
            }
        }

        public class HistoryEntry
        {
            public string CommandId;
            public string CommandName;
            public int SenderActorId;
            public DateTime Timestamp;
            public CommandStatus Status;
            public string Error;
        }

        /// <summary>
        /// Обработчик команды. Выполняется ЛОКАЛЬНО на каждом клиенте,
        /// когда приходит подтверждённое хостом событие EVENT_COMMAND_EXECUTE.
        /// Здесь и нужно вызывать твою обычную клиентскую функцию.
        /// </summary>
        public delegate object CommandHandler(object[] parameters);

        #endregion

        #region ███████████ Внутренние хранилища ███████████

        private ConcurrentQueue<NetworkCommand> _hostQueue;              // очередь запросов, ждущих проверки хостом
        private ConcurrentDictionary<string, TaskCompletionSource<CommandResult>> _pendingCalls; // для CallAsync
        private ConcurrentQueue<HistoryEntry> _commandHistory;
        private HashSet<string> _processedCommands;                      // dedup по CommandId
        private Dictionary<string, CommandHandler> _registeredHandlers;
        private HashSet<string> _hostOnlyCommands; // команды, которые ДОЛЖНЫ выполняться только на хосте
                                                   // (например если функция сама уже сетевая: PhotonNetwork.Instantiate и т.п.)

        private float _lastPingTime;
        private float _lastCleanupTime;

        #endregion

        #region ███████████ Инициализация ███████████

        private void Initialize()
        {
            if (_isInitialized) return;

            _hostQueue = new ConcurrentQueue<NetworkCommand>();
            _pendingCalls = new ConcurrentDictionary<string, TaskCompletionSource<CommandResult>>();
            _commandHistory = new ConcurrentQueue<HistoryEntry>();
            _processedCommands = new HashSet<string>();
            _registeredHandlers = new Dictionary<string, CommandHandler>();
            _hostOnlyCommands = new HashSet<string>();

            PhotonNetwork.NetworkingClient.EventReceived += OnCustomEvent;
            _isInitialized = true;

            RegisterHandler("_ping", _ => DateTime.UtcNow.Ticks);

            MainController.logger.LogInfo("🌉 NetworkBridge инициализирован " +
                $"(Actor {PhotonNetwork.LocalPlayer?.ActorNumber ?? -1}, " +
                (PhotonNetwork.IsMasterClient ? "MASTER" : "CLIENT") + ")");
        }

        private void OnDestroy()
        {
            if (PhotonNetwork.NetworkingClient != null)
                PhotonNetwork.NetworkingClient.EventReceived -= OnCustomEvent;
            _isInitialized = false;
        }

        #endregion

        #region ███████████ Публичные API ███████████

        /// <summary>
        /// Зарегистрировать функцию, которую можно будет вызывать через сеть.
        /// ДОЛЖНО быть вызвано одинаково на всех клиентах (у каждого свой
        /// экземпляр мода), потому что выполняется локально у каждого,
        /// когда приходит подтверждение от хоста.
        /// </summary>
        /// <param name="hostOnly">
        /// true — функция сама уже сетевая (PhotonNetwork.Instantiate, игровой сетевой спавнер и т.п.),
        /// повторно выполнять её на остальных клиентах не нужно, иначе будут дубликаты.
        /// false (по умолчанию) — функция чисто локальная (визуал/эффект), должна выполниться на каждом клиенте.
        /// </param>
        public void RegisterHandler(string commandName, CommandHandler handler, bool hostOnly = false)
        {
            if (_registeredHandlers.ContainsKey(commandName))
                MainController.logger.LogWarning($"⚠️ Обработчик '{commandName}' уже зарегистрирован, перезаписываем");

            _registeredHandlers[commandName] = handler;

            if (hostOnly) _hostOnlyCommands.Add(commandName);
            else _hostOnlyCommands.Remove(commandName);
        }

        /// <summary>
        /// Вызвать команду "и забыть". Отправляется хосту на валидацию,
        /// хост выполняет и рассылает всем (в т.ч. этому клиенту).
        /// </summary>
        public void CallCommand(string commandName, params object[] parameters)
        {
            var command = new NetworkCommand(commandName, parameters)
            {
                SenderActorId = PhotonNetwork.LocalPlayer.ActorNumber
            };

            if (PhotonNetwork.IsMasterClient)
            {
                // Мы и есть хост — валидируем и выполняем сразу же,
                // затем рассылаем остальным (не себе, чтобы не было двойного выполнения).
                ValidateAndExecuteOnHost(command, broadcastToOthersOnly: true);
            }
            else
            {
                if (!PhotonNetwork.InRoom)
                {
                    MainController.logger.LogWarning($"⚠️ Не в комнате, команда '{commandName}' не отправлена");
                    return;
                }

                var options = new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient };
                object[] data = { command.CommandId, command.CommandName, command.Parameters, command.SenderActorId };
                PhotonNetwork.RaiseEvent(EVENT_COMMAND_REQUEST, data, options, SendOptions.SendReliable);

                MainController.logger.LogInfo($"📤 Запрос '{commandName}' отправлен хосту (ID: {command.CommandId})");
            }
        }

        /// <summary>
        /// Вызвать команду и дождаться подтверждения выполнения (с таймаутом).
        /// </summary>
        public async Task<CommandResult> CallCommandAsync(string commandName, params object[] parameters)
        {
            var command = new NetworkCommand(commandName, parameters)
            {
                SenderActorId = PhotonNetwork.LocalPlayer.ActorNumber
            };

            var tcs = new TaskCompletionSource<CommandResult>();
            _pendingCalls.TryAdd(command.CommandId, tcs);

            if (PhotonNetwork.IsMasterClient)
            {
                ValidateAndExecuteOnHost(command, broadcastToOthersOnly: true);
            }
            else
            {
                if (!PhotonNetwork.InRoom)
                {
                    _pendingCalls.TryRemove(command.CommandId, out _);
                    return new CommandResult { CommandId = command.CommandId, CommandName = commandName, Status = CommandStatus.Failed, Error = "Not in a room" };
                }

                var options = new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient };
                object[] data = { command.CommandId, command.CommandName, command.Parameters, command.SenderActorId };
                PhotonNetwork.RaiseEvent(EVENT_COMMAND_REQUEST, data, options, SendOptions.SendReliable);
            }

            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(COMMAND_TIMEOUT));
            var completed = await Task.WhenAny(tcs.Task, timeoutTask);

            _pendingCalls.TryRemove(command.CommandId, out _);

            if (completed == timeoutTask)
            {
                return new CommandResult { CommandId = command.CommandId, CommandName = commandName, Status = CommandStatus.Timeout, Error = "Timeout waiting for host" };
            }

            return tcs.Task.Result;
        }

        public List<HistoryEntry> GetHistory(int count = 50)
        {
            var all = _commandHistory.ToList(); // снапшот очереди
            int skip = Math.Max(0, all.Count - count);
            return all.Skip(skip).ToList();
        }

        #endregion

        #region ███████████ Хост: валидация и выполнение ███████████

        /// <summary>
        /// Выполняется ТОЛЬКО на хосте. Единственное место, где решается,
        /// разрешено ли выполнять команду — если хендлер не зарегистрирован,
        /// команда отклоняется, никакого reflection/fallback нет.
        /// </summary>
        private void ValidateAndExecuteOnHost(NetworkCommand command, bool broadcastToOthersOnly)
        {
            if (_processedCommands.Contains(command.CommandId))
                return;

            if (!_registeredHandlers.TryGetValue(command.CommandName, out var handler))
            {
                MainController.logger.LogWarning($"⚠️ Отклонена неизвестная команда '{command.CommandName}' от {command.SenderActorId}");
                AddToHistory(command.CommandId, command.CommandName, command.SenderActorId, CommandStatus.Failed, "Unknown command");
                return;
            }

            object result;
            try
            {
                result = handler(command.Parameters);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка выполнения '{command.CommandName}' на хосте: {ex.Message}");
                AddToHistory(command.CommandId, command.CommandName, command.SenderActorId, CommandStatus.Failed, ex.Message);
                return;
            }

            _processedCommands.Add(command.CommandId);
            AddToHistory(command.CommandId, command.CommandName, command.SenderActorId, CommandStatus.Completed, null);

            // Рассылаем всем остальным клиентам, чтобы у них выполнилась та же функция
            var options = new RaiseEventOptions
            {
                Receivers = broadcastToOthersOnly ? ReceiverGroup.Others : ReceiverGroup.All
            };
            object[] data = { command.CommandId, command.CommandName, command.Parameters, command.SenderActorId };
            PhotonNetwork.RaiseEvent(EVENT_COMMAND_EXECUTE, data, options, SendOptions.SendReliable);

            // Если сам хост ждёт результат (CallCommandAsync с хоста)
            if (_pendingCalls.TryGetValue(command.CommandId, out var tcs))
            {
                tcs.TrySetResult(new CommandResult
                {
                    CommandId = command.CommandId,
                    CommandName = command.CommandName,
                    Status = CommandStatus.Completed,
                    Result = result,
                    StartedAt = command.CreatedAt,
                    CompletedAt = DateTime.UtcNow
                });
            }
        }

        #endregion

        #region ███████████ Photon события ███████████

        private void OnCustomEvent(EventData photonEvent)
        {
            switch (photonEvent.Code)
            {
                case EVENT_COMMAND_REQUEST:
                    HandleCommandRequest(photonEvent);
                    break;
                case EVENT_COMMAND_EXECUTE:
                    HandleCommandExecute(photonEvent);
                    break;
                case EVENT_PING:
                    HandlePing();
                    break;
                case EVENT_PONG:
                    HandlePong(photonEvent);
                    break;
            }
        }

        /// <summary>Только хост слушает запросы клиентов.</summary>
        private void HandleCommandRequest(EventData photonEvent)
        {
            if (!PhotonNetwork.IsMasterClient) return;

            object[] data = (object[])photonEvent.CustomData;
            var command = new NetworkCommand
            {
                CommandId = (string)data[0],
                CommandName = (string)data[1],
                Parameters = (object[])data[2],
                SenderActorId = (int)data[3]
            };

            MainController.logger.LogInfo($"📥 Запрос '{command.CommandName}' от {command.SenderActorId} (ID: {command.CommandId})");

            // Хост уже сам "участник" рассылки Others, поэтому broadcastToOthersOnly=false —
            // отправителю (не хосту) и остальным нужно событие EVENT_COMMAND_EXECUTE.
            ValidateAndExecuteOnHost(command, broadcastToOthersOnly: false);
        }

        /// <summary>Все клиенты (кроме хоста, если он broadcastToOthersOnly) выполняют команду у себя.</summary>
        private void HandleCommandExecute(EventData photonEvent)
        {
            object[] data = (object[])photonEvent.CustomData;
            string commandId = (string)data[0];
            string commandName = (string)data[1];
            object[] parameters = (object[])data[2];
            int senderId = (int)data[3];

            if (_processedCommands.Contains(commandId)) return; // хост сам себе не выполняет дважды
            _processedCommands.Add(commandId);

            if (!_registeredHandlers.TryGetValue(commandName, out var handler))
            {
                MainController.logger.LogWarning($"⚠️ Нет локального обработчика '{commandName}' — пропущено");
                return;
            }

            // hostOnly-команда: хост уже всё выполнил, и объект должен был реплицироваться
            // через саму игровую сеть (PhotonNetwork.Instantiate и т.п.) — повторный локальный
            // вызов тут даст дубликат, поэтому просто фиксируем историю и резолвим CallAsync.
            if (_hostOnlyCommands.Contains(commandName) && !PhotonNetwork.IsMasterClient)
            {
                AddToHistory(commandId, commandName, senderId, CommandStatus.Completed, null);
                if (_pendingCalls.TryGetValue(commandId, out var skipTcs))
                {
                    skipTcs.TrySetResult(new CommandResult
                    {
                        CommandId = commandId,
                        CommandName = commandName,
                        Status = CommandStatus.Completed,
                        CompletedAt = DateTime.UtcNow
                    });
                }
                return;
            }

            object result = null;
            CommandStatus status = CommandStatus.Completed;
            string error = null;

            try
            {
                result = handler(parameters);
            }
            catch (Exception ex)
            {
                status = CommandStatus.Failed;
                error = ex.Message;
                MainController.logger.LogError($"❌ Ошибка выполнения '{commandName}': {ex.Message}");
            }

            AddToHistory(commandId, commandName, senderId, status, error);

            if (_pendingCalls.TryGetValue(commandId, out var tcs))
            {
                tcs.TrySetResult(new CommandResult
                {
                    CommandId = commandId,
                    CommandName = commandName,
                    Status = status,
                    Result = result,
                    Error = error,
                    CompletedAt = DateTime.UtcNow
                });
            }
        }

        private void HandlePing()
        {
            if (!PhotonNetwork.IsMasterClient) return;
            var options = new RaiseEventOptions { Receivers = ReceiverGroup.All };
            PhotonNetwork.RaiseEvent(EVENT_PONG, new object[] { DateTime.UtcNow.Ticks }, options, SendOptions.SendReliable);
        }

        private void HandlePong(EventData photonEvent)
        {
            object[] data = (object[])photonEvent.CustomData;
            long ping = (DateTime.UtcNow.Ticks - (long)data[0]) / TimeSpan.TicksPerMillisecond;
            MainController.logger.LogInfo($"📶 PONG: {ping}ms");
        }

        #endregion

        #region ███████████ История / очистка ███████████

        private void AddToHistory(string commandId, string commandName, int senderActorId, CommandStatus status, string error)
        {
            _commandHistory.Enqueue(new HistoryEntry
            {
                CommandId = commandId,
                CommandName = commandName,
                SenderActorId = senderActorId,
                Timestamp = DateTime.UtcNow,
                Status = status,
                Error = error
            });

            while (_commandHistory.Count > MAX_COMMAND_HISTORY)
                _commandHistory.TryDequeue(out _);
        }

        private void CleanupProcessedCommands()
        {
            // _processedCommands растёт бесконечно — раз в интервал подрезаем,
            // если стало слишком много (простая защита от утечки за долгую сессию).
            if (_processedCommands.Count > MAX_COMMAND_HISTORY * 2)
            {
                _processedCommands.Clear();
                MainController.logger.LogInfo("🧹 Кэш обработанных команд очищен");
            }
        }

        #endregion

        #region ███████████ Unity Lifecycle ███████████

        private void Update()
        {
            if (!_isInitialized) return;

            if (Time.time - _lastCleanupTime > CLEANUP_INTERVAL)
            {
                _lastCleanupTime = Time.time;
                CleanupProcessedCommands();
            }

            if (PhotonNetwork.IsMasterClient && Time.time - _lastPingTime > PING_INTERVAL)
            {
                _lastPingTime = Time.time;
                var options = new RaiseEventOptions { Receivers = ReceiverGroup.All };
                PhotonNetwork.RaiseEvent(EVENT_PING, new object[] { DateTime.UtcNow.Ticks }, options, SendOptions.SendReliable);
            }
        }

        #endregion

        #region ███████████ Статические обёртки ███████████

        public static void Register(string commandName, CommandHandler handler, bool hostOnly = false) => Instance.RegisterHandler(commandName, handler, hostOnly);
        public static void Call(string commandName, params object[] parameters) => Instance.CallCommand(commandName, parameters);
        public static Task<CommandResult> CallAsync(string commandName, params object[] parameters) => Instance.CallCommandAsync(commandName, parameters);

        #endregion
    }
}