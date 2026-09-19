using HarmonyLib;
using Steamworks;
using System;
using System.Reflection;

namespace ContentWarning
{
    public static class MatchmakingSpoof
    {
        public static bool OverrideLanguage = false;
        public static bool OverridePlugins = false;
        public static bool SkipLanguageFilter = true;
        public static bool SkipPluginsFilter = true;

        public static string SpoofLanguage = "Russian";
        public static string SpoofPluginHash = "";

        public static readonly string[] KnownLanguages = new string[]
        {
            "All", "English", "Russian", "German", "French", "Spanish",
            "Italian", "Portuguese", "Polish", "Turkish", "Chinese", "Japanese", "Korean"
        };

        // ─── Реальные значения (через рефлексию, чтобы не зависеть от API) ───

        public static string GetRealVersion()
        {
            try
            {
                var t = Type.GetType("Portningsbolaget.PlatformsConfig, Assembly-CSharp")
                     ?? Type.GetType("PlatformsConfig, Assembly-CSharp");
                if (t == null) return "unknown";

                var m = t.GetMethod("GetMatchmakingVersion",
                    BindingFlags.Public | BindingFlags.Static);
                if (m != null) return m.Invoke(null, null)?.ToString() ?? "unknown";

                return "unknown";
            }
            catch (Exception ex)
            {
                MainController.logger.LogWarning($"[MatchmakingSpoof] GetRealVersion: {ex.Message}");
                return "unknown";
            }
        }

        public static string GetRealLanguage()
        {
            try
            {
                var handlerType = Type.GetType("GameHandler, Assembly-CSharp");
                if (handlerType == null) return "unknown";

                var instanceProp = handlerType.GetProperty("Instance",
                    BindingFlags.Public | BindingFlags.Static);
                var instance = instanceProp?.GetValue(null);
                if (instance == null) return "unknown";

                var settingsProp = handlerType.GetProperty("SettingsHandler",
                    BindingFlags.Public | BindingFlags.Instance);
                var settingsHandler = settingsProp?.GetValue(instance);
                if (settingsHandler == null) return "unknown";

                // PreferredLanguageMatchmakingSetting живёт в Portningsbolaget, возможно.
                Type settingType = null;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    settingType = asm.GetType("PreferredLanguageMatchmakingSetting", false);
                    if (settingType != null) break;
                    settingType = asm.GetType("Portningsbolaget.PreferredLanguageMatchmakingSetting", false);
                    if (settingType != null) break;
                }
                if (settingType == null) return "unknown";

                var getSetting = settingsHandler.GetType().GetMethod("GetSetting");
                if (getSetting == null) return "unknown";

                var generic = getSetting.MakeGenericMethod(settingType);
                var setting = generic.Invoke(settingsHandler, null);
                if (setting == null) return "unknown";

                // Пытаемся найти любое поле/свойство с именем, содержащим "Value".
                var valueMember = setting.GetType().GetProperty("Value")
                    ?? setting.GetType().GetField("Value") as MemberInfo;
                if (valueMember != null)
                {
                    object v = (valueMember is PropertyInfo pi) ? pi.GetValue(setting)
                             : ((FieldInfo)valueMember).GetValue(setting);
                    return v?.ToString() ?? "unknown";
                }

                // Fallback: ищем первое поле типа enum или int.
                foreach (var f in setting.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (f.FieldType.IsEnum || f.FieldType == typeof(int))
                        return f.GetValue(setting)?.ToString() ?? "unknown";
                }

                return "unknown";
            }
            catch (Exception ex)
            {
                MainController.logger.LogWarning($"[MatchmakingSpoof] GetRealLanguage: {ex.Message}");
                return "unknown";
            }
        }

        public static string GetRealPluginHash()
        {
            try
            {
                var t = Type.GetType("GameHandler, Assembly-CSharp");
                if (t == null) return "unknown";

                var m = t.GetMethod("GetPluginHash", BindingFlags.Public | BindingFlags.Static);
                return m?.Invoke(null, null)?.ToString() ?? "unknown";
            }
            catch (Exception ex)
            {
                MainController.logger.LogWarning($"[MatchmakingSpoof] GetRealPluginHash: {ex.Message}");
                return "unknown";
            }
        }
    }

    [HarmonyPatch]
    public static class LobbyDataSetPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(SteamMatchmaking), nameof(SteamMatchmaking.SetLobbyData))]
        public static bool SetLobbyData_Prefix(string pchKey, ref string pchValue)
        {
            try
            {
                if (pchKey == "MainLanguage" && MatchmakingSpoof.OverrideLanguage)
                    pchValue = MatchmakingSpoof.SpoofLanguage;
                else if (pchKey == "Plugins" && MatchmakingSpoof.OverridePlugins)
                    pchValue = MatchmakingSpoof.SpoofPluginHash ?? "";
            }
            catch { }
            return true;
        }
    }

    [HarmonyPatch]
    public static class LobbyListFilterPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(SteamMatchmaking), nameof(SteamMatchmaking.AddRequestLobbyListStringFilter))]
        public static bool AddRequestLobbyListStringFilter_Prefix(string pchKeyToMatch, ref string pchValueToMatch)
        {
            try
            {
                if (pchKeyToMatch == "MainLanguage")
                {
                    if (MatchmakingSpoof.SkipLanguageFilter) return false;
                    if (MatchmakingSpoof.OverrideLanguage) pchValueToMatch = MatchmakingSpoof.SpoofLanguage;
                }
                else if (pchKeyToMatch == "Plugins")
                {
                    if (MatchmakingSpoof.SkipPluginsFilter) return false;
                    if (MatchmakingSpoof.OverridePlugins) pchValueToMatch = MatchmakingSpoof.SpoofPluginHash ?? "";
                }
            }
            catch { }
            return true;
        }
    }
}