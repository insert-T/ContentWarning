using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ContentWarning
{
    [BepInPlugin("ins.insert.insightware", "Insightware", "1.0.0")]
    public class ContentMain : BaseUnityPlugin
    {
        public static ManualLogSource logger = BepInEx.Logging.Logger.CreateLogSource("INSERT.CC");
        public static GameObject gameObject;
        private static Harmony harmony;

        public void Awake()
        {
            Logger.LogInfo("Plugin Awake method called");

            try
            {
                // Инициализируем Harmony для денежных патчей
                harmony = new Harmony("ins.insert.insightware.moneyhacks");

                // НЕ ПАТЧИМ ВСЕ! Только те что нужны
                // Патчи будут включаться по нажатию кнопок

                gameObject = new GameObject("ContentWarningObject");
                DontDestroyOnLoad(gameObject);

                if (gameObject != null)
                {
                    gameObject.AddComponent<MainController>();
                    Logger.LogInfo("MainController created");
                }
                else
                {
                    Logger.LogFatal("Failed to create GameObject");
                }

                Logger.LogInfo("Initialized!");
            }
            catch (System.Exception ex)
            {
                Logger.LogFatal("Error during Awake: " + ex.Message);
                Logger.LogFatal(ex.StackTrace);
            }
        }
    }
}