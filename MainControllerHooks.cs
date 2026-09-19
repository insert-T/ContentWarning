using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Хук для Server Browser.
    /// Не рисует свою кнопку на экране — окно открывается через
    /// кнопку в MainWindow (в меню на INSERT).
    /// </summary>
    public class ServerBrowserHook : MonoBehaviour
    {
        private static ServerBrowserHook _instance;
        private static ServerBrowserWindow _window = new ServerBrowserWindow();

        public static ServerBrowserHook Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("ServerBrowserHook");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<ServerBrowserHook>();
                }
                return _instance;
            }
        }

        public static bool IsOpen => _window.IsOpen;

        public static void OpenInModMenu()
        {
            _window.SetVisible(true);
            MainController.logger.LogInfo("[ServerBrowserHook] Server Browser открыт.");
        }

        public static void CloseInModMenu()
        {
            _window.SetVisible(false);
            MainController.logger.LogInfo("[ServerBrowserHook] Server Browser закрыт.");
        }

        /// <summary>
        /// Рисует содержимое окна. Вызывается из MainController.OnGUI
        /// через GUI.Window(...).
        /// </summary>
        public static void DrawWindowContent()
        {
            _window.DrawContent();
        }
    }
}