using System;
using System.Net;
using System.IO;
using Newtonsoft.Json.Linq; // Необходимо добавить Newtonsoft.Json через NuGet
using BepInEx.Logging;
using System.Timers;
using ContentWarning.Util;
using static ContentWarning.MainController;
using System.Net.Http;
using System.Threading;

namespace ContentWarning.Update
{
    public class Update
    {
        private static System.Timers.Timer timer;

        private static string localVersion = "1.3";




        private static string versionUrl = "https://raw.githubusercontent.com/insert-T/conWarningIns/main/version.json";


        private static string downloadUrl = "https://raw.githubusercontent.com/insert-T/conWarningIns/main/Content.dll";

        public static void UpdateVersion(string[] args)
        {
            string remoteVersion = GetRemoteVersion();

            if (localVersion != remoteVersion)
            {
                logger.LogWarning("New version available, downloading update...");

                string savePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content.dll");
                DownloadUpdate(downloadUrl, savePath);

                logger.LogWarning($"Update downloaded to {savePath}");
                StartTimer(1000); // Запуск таймера на 1000 секунд
            }
            else
            {
                logger.LogWarning("Already up to date.");
            }
        }

        private static string GetRemoteVersion()
        {
            using (WebClient client = new WebClient())
            {
                string json = client.DownloadString(versionUrl);
                JObject data = JObject.Parse(json);
                return data["version"].ToString();
            }
        }

        private static void DownloadUpdate(string url, string savePath)
        {
            using (WebClient client = new WebClient())
            {
                client.DownloadFile(url, savePath);
            }
        }


        private static void StartTimer(int seconds)
        {
            timer = new System.Timers.Timer(seconds * 1000); 
            timer.Elapsed += OnTimedEvent;
            timer.AutoReset = false;
            timer.Enabled = true;

            logger.LogWarning($"Timer started for {seconds} seconds. Please replace the cheat update file with the following path - /Steam/steamapps/common/Content Warning/BepInEx/plugins.");
        }

        private static void OnTimedEvent(Object source, ElapsedEventArgs e)
        {
            logger.LogWarning(" 1000 seconds have passed.");
            timer.Stop();
            timer.Dispose();
        }


    }

}

