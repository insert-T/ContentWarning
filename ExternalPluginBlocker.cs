using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Content Warning имеет собственный загрузчик "external plugins"
    /// (внутренний класс PluginExternal, метод TryFrom(Assembly, out PluginExternal)).
    /// Он сканирует BepInEx/plugins и пытается загрузить КАЖДЫЙ .dll как свой мод,
    /// включая плагины BepInEx (например наш InsightCont.dll).
    ///
    /// Это приводит к двойной загрузке мода: сначала через BepInEx (как BaseUnityPlugin),
    /// затем через CW. Второй экземпляр ломает матчмейкинг Photon — игру всегда
    /// выкидывает в "Hosting", Join Random не работает.
    ///
    /// Патч ставится через рефлексию (тип PluginExternal не public),
    /// чтобы Harmony нашёл метод TryFrom и отсекал наш .dll.
    /// </summary>
    public static class ExternalPluginBlocker
    {
        // Пути/имена .dll, которые НЕ должны грузиться как external plugin CW.
        // Сравнение идёт по концу пути (EndsWith, без учёта регистра).
        private static readonly string[] BlockedFiles =
        {
            "InsightCont.dll",
            "Insightware.dll",
            "ContentWarning.dll", // на всякий случай, если переименуешь обратно
        };

        public static void Apply(Harmony harmony)
        {
            try
            {
                // Ищем тип PluginExternal в Assembly-CSharp
                Type pluginExternalType = null;

                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type t = asm.GetType("PluginExternal", throwOnError: false);
                    if (t != null)
                    {
                        pluginExternalType = t;
                        break;
                    }
                }

                if (pluginExternalType == null)
                {
                    ContentMain.logger.LogWarning(
                        "[ExternalPluginBlocker] Тип PluginExternal не найден — блокировка не установлена.");
                    return;
                }

                // Ищем метод TryFrom(Assembly, out PluginExternal)
                MethodInfo tryFrom = null;

                foreach (MethodInfo m in pluginExternalType.GetMethods(
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                {
                    if (m.Name != "TryFrom") continue;

                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length != 2) continue;

                    if (ps[0].ParameterType == typeof(Assembly)
                        && ps[1].ParameterType.IsByRef
                        && ps[1].ParameterType.GetElementType() == pluginExternalType)
                    {
                        tryFrom = m;
                        break;
                    }
                }

                if (tryFrom == null)
                {
                    ContentMain.logger.LogWarning(
                        "[ExternalPluginBlocker] Метод PluginExternal.TryFrom не найден — блокировка не установлена.");
                    return;
                }

                MethodInfo prefix = typeof(ExternalPluginBlocker).GetMethod(
                    nameof(TryFrom_Prefix),
                    BindingFlags.Public | BindingFlags.Static);

                harmony.Patch(tryFrom, prefix: new HarmonyMethod(prefix));

                ContentMain.logger.LogInfo(
                    "[ExternalPluginBlocker] Патч на PluginExternal.TryFrom установлен.");
            }
            catch (Exception ex)
            {
                ContentMain.logger.LogError(
                    $"[ExternalPluginBlocker] Ошибка установки патча: {ex.Message}");
            }
        }

        // Prefix ставится на PluginExternal.TryFrom(Assembly, out PluginExternal).
        // Первый параметр — assembly, последний — ref-параметр результата (out).
        // Если это наш .dll, возвращаем false и ставим __result = false,
        // чтобы CW не регистрировал нашу сборку как свой external plugin.
        public static bool TryFrom_Prefix(Assembly assembly, ref bool __result)
        {
            try
            {
                string location = assembly?.Location ?? "";
                if (string.IsNullOrEmpty(location))
                    return true;

                foreach (string blocked in BlockedFiles)
                {
                    if (location.EndsWith(blocked, StringComparison.OrdinalIgnoreCase))
                    {
                        ContentMain.logger.LogInfo(
                            $"[ExternalPluginBlocker] Отсечена загрузка CW: {location}");

                        __result = false;
                        return false; // не даём оригинальному TryFrom выполниться
                    }
                }
            }
            catch (Exception ex)
            {
                ContentMain.logger.LogError($"[ExternalPluginBlocker] Ошибка: {ex.Message}");
            }

            return true;
        }
    }
}