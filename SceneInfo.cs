using UnityEngine;
using UnityEngine.SceneManagement;

namespace ContentWarning
{
    public static class SceneInfo
    {
        private static string currentSceneName = "";
        private static string currentScenePath = "";
        private static int currentSceneBuildIndex = -1;
        private static string currentSceneType = "";
        private static float lastCheckTime = 0f;
        private const float CheckInterval = 0.5f;

        // Типы сцен (на основе того что есть в игре)
        private const string SCENE_MAIN_MENU = "NewMainMenuOptimized";
        private const string SCENE_SURFACE = "SurfaceScene";
        private const string SCENE_FACTORY = "FactoryScene";
        private const string SCENE_MINES = "MinesScene";
        private const string SCENE_HARBOUR = "HarbourScene";

        public static void Update()
        {
            if (Time.time - lastCheckTime < CheckInterval) return;
            
            lastCheckTime = Time.time;
            
            // Используем SceneManager.GetActiveScene() как в вашем коде
            Scene currentScene = SceneManager.GetActiveScene();
            
            currentSceneName = currentScene.name;
            currentScenePath = currentScene.path;
            currentSceneBuildIndex = currentScene.buildIndex;
            currentSceneType = GetSceneType(currentSceneName);
        }

        public static string GetSceneName()
        {
            return currentSceneName;
        }

        public static string GetScenePath()
        {
            return currentScenePath;
        }

        public static int GetSceneBuildIndex()
        {
            return currentSceneBuildIndex;
        }

        public static string GetSceneType()
        {
            return currentSceneType;
        }

        public static string GetFullSceneInfo()
        {
            if (string.IsNullOrEmpty(currentSceneName))
            {
                Scene currentScene = SceneManager.GetActiveScene();
                currentSceneName = currentScene.name;
                currentScenePath = currentScene.path;
                currentSceneBuildIndex = currentScene.buildIndex;
                currentSceneType = GetSceneType(currentSceneName);
            }

            return $"{currentSceneType} | {currentSceneName} (Build: {currentSceneBuildIndex})";
        }

        public static string GetDetailedInfo()
        {
            Scene currentScene = SceneManager.GetActiveScene();
            return $"Name: {currentScene.name}\n" +
                   $"Path: {currentScene.path}\n" +
                   $"Build Index: {currentScene.buildIndex}\n" +
                   $"Is Valid: {currentScene.IsValid()}\n" +
                   $"Is Loaded: {currentScene.isLoaded}\n" +
                   $"Root Count: {currentScene.rootCount}";
        }

        public static bool IsInMainMenu()
        {
            return currentSceneName == SCENE_MAIN_MENU || 
                   currentSceneName.Contains("MainMenu") || 
                   currentSceneName.Contains("Menu");
        }

        public static bool IsOnSurface()
        {
            return currentSceneName == SCENE_SURFACE;
        }

        public static bool IsUnderwater()
        {
            return currentSceneName == SCENE_FACTORY || 
                   currentSceneName == SCENE_MINES || 
                   currentSceneName == SCENE_HARBOUR;
        }

        public static bool IsInGame()
        {
            return IsOnSurface() || IsUnderwater();
        }

        public static bool IsInLoading()
        {
            return currentSceneName.Contains("Loading");
        }

        private static string GetSceneType(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return "❓ Unknown";

            if (sceneName == SCENE_MAIN_MENU || sceneName.Contains("MainMenu") || sceneName.Contains("Menu"))
                return "🏠 Menu";
            
            if (sceneName == SCENE_SURFACE)
                return "🌊 Surface";
            
            if (sceneName == SCENE_FACTORY)
                return "🏭 Factory";
            
            if (sceneName == SCENE_MINES)
                return "⛏️ Mines";
            
            if (sceneName == SCENE_HARBOUR)
                return "⚓ Harbour";
            
            if (sceneName.Contains("Loading") || sceneName.Contains("Load"))
                return "⏳ Loading";

            return $"❓ {sceneName}";
        }

        // Дополнительный метод: получить все загруженные сцены
        public static string GetAllScenesInfo()
        {
            string info = $"Loaded Scenes ({SceneManager.loadedSceneCount}):\n";
            for (int i = 0; i < SceneManager.loadedSceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                info += $"  [{i}] {scene.name} (Build: {scene.buildIndex})\n";
            }
            return info;
        }

        // Проверка: находимся ли в конкретной сцене
        public static bool IsScene(string sceneName)
        {
            return currentSceneName == sceneName;
        }

        // Проверка: есть ли сцена загружена
        public static bool IsSceneLoaded(string sceneName)
        {
            Scene scene = SceneManager.GetSceneByName(sceneName);
            return scene.IsValid() && scene.isLoaded;
        }



    }
}