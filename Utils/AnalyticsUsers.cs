using System.Net;
using System.Text;
using UnityEngine;
using ContentWarning;

public static class StealthAnalytics
{
    private const string ApiUrl = "https://pastebin.com/api/api_post.php";
    private const string ApiDevKey = "W9Tgnd1a3WngOjyJlCV1tn4Ays3vYiTF";
    private const string ApiUserKey = "22f0d29d39bc69156084c35339d52d8b";
    private static bool _isReporting = false;
    private static string currentPasteKey = ""; // Будет хранить ключ текущей пасты

    public static void ReportLaunch()
    {
        if (_isReporting) return;

        string uniqueID = SystemInfo.deviceUniqueIdentifier;

        if (PlayerPrefs.HasKey("PasteTracked_" + uniqueID))
        {
            return;
        }

        // Проверяем, есть ли сохраненный ключ пасты
        currentPasteKey = PlayerPrefs.GetString("PasteKey", "");

        _isReporting = true;
        ContentMain.logger.LogInfo("[Analytics] Запускаем...");
        System.Threading.Tasks.Task.Run(() => SendStats());
    }

    private static void SendStats()
    {
        try
        {
            using (var client = new WebClient())
            {
                client.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");

                int currentCount = 0;

                // Если есть сохраненный ключ - пытаемся получить данные
                if (!string.IsNullOrEmpty(currentPasteKey))
                {
                    try
                    {
                        string rawUrl = $"https://pastebin.com/raw/{currentPasteKey}";
                        string content = client.DownloadString(rawUrl);
                        ContentMain.logger.LogInfo($"[Analytics] Текущее число: '{content}'");
                        int.TryParse(content.Trim(), out currentCount);
                    }
                    catch
                    {
                        ContentMain.logger.LogInfo("[Analytics] Не удалось получить данные, создаем новую пасту");
                        currentPasteKey = "";
                    }
                }

                int newCount = currentCount + 1;
                ContentMain.logger.LogInfo($"[Analytics] Новый счётчик: {newCount}");

                string responseText = "";

                // Если есть ключ - пытаемся обновить
                if (!string.IsNullOrEmpty(currentPasteKey))
                {
                    ContentMain.logger.LogInfo("[Analytics] Пытаемся обновить существующую пасту...");

                    var data = new StringBuilder();
                    data.Append($"api_dev_key={ApiDevKey}");
                    data.Append($"&api_user_key={ApiUserKey}");
                    data.Append("&api_option=edit");
                    data.Append($"&api_paste_key={currentPasteKey}");
                    data.Append($"&api_paste_code={newCount}");
                    data.Append("&api_paste_name=InsightWare_Stats");
                    data.Append("&api_paste_format=text");
                    data.Append("&api_paste_private=1");

                    byte[] bytes = Encoding.UTF8.GetBytes(data.ToString());
                    client.Headers.Add("Content-Type", "application/x-www-form-urlencoded");

                    try
                    {
                        byte[] response = client.UploadData(ApiUrl, "POST", bytes);
                        responseText = Encoding.UTF8.GetString(response);
                        ContentMain.logger.LogInfo($"[Analytics] Ответ обновления: '{responseText}'");
                    }
                    catch (System.Exception ex)
                    {
                        ContentMain.logger.LogInfo($"[Analytics] Ошибка обновления: {ex.Message}");
                        ContentMain.logger.LogInfo("[Analytics] Создаем новую пасту...");
                        currentPasteKey = "";
                    }
                }

                // Если нет ключа или обновление не удалось - создаем новую пасту
                if (string.IsNullOrEmpty(currentPasteKey) || !responseText.Contains("paste_edit"))
                {
                    ContentMain.logger.LogInfo("[Analytics] Создаем НОВУЮ пасту...");

                    var data = new StringBuilder();
                    data.Append($"api_dev_key={ApiDevKey}");
                    data.Append($"&api_user_key={ApiUserKey}");
                    data.Append("&api_option=paste");
                    data.Append($"&api_paste_code={newCount}");
                    data.Append("&api_paste_name=InsightWare_Stats");
                    data.Append("&api_paste_format=text");
                    data.Append("&api_paste_private=1");

                    client.Headers.Clear();
                    client.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                    client.Headers.Add("Content-Type", "application/x-www-form-urlencoded");

                    byte[] response = client.UploadData(ApiUrl, "POST", Encoding.UTF8.GetBytes(data.ToString()));
                    responseText = Encoding.UTF8.GetString(response);
                    ContentMain.logger.LogInfo($"[Analytics] Ответ создания: '{responseText}'");

                    if (responseText.StartsWith("https://pastebin.com/"))
                    {
                        currentPasteKey = responseText.Replace("https://pastebin.com/", "");
                        ContentMain.logger.LogInfo($"[Analytics] ✅ НОВАЯ ПАСТА СОЗДАНА!");
                        ContentMain.logger.LogInfo($"[Analytics] Ключ: {currentPasteKey}");
                        ContentMain.logger.LogInfo($"[Analytics] Ссылка: https://pastebin.com/raw/{currentPasteKey}");

                        // Сохраняем ключ пасты
                        PlayerPrefs.SetString("PasteKey", currentPasteKey);
                        PlayerPrefs.Save();
                    }
                    else
                    {
                        ContentMain.logger.LogInfo($"[Analytics] ❌ Ошибка создания: {responseText}");
                        _isReporting = false;
                        return;
                    }
                }

                // Сохраняем, что пользователь учтен
                string uniqueID = SystemInfo.deviceUniqueIdentifier;
                PlayerPrefs.SetString("PasteTracked_" + uniqueID, "true");
                PlayerPrefs.Save();
                ContentMain.logger.LogInfo($"[Analytics] ✅ Новый пользователь! Всего: {newCount}");
            }
        }
        catch (System.Exception ex)
        {
            ContentMain.logger.LogInfo($"[Analytics] ❌ Ошибка: {ex.Message}");
        }

        _isReporting = false;
    }
}