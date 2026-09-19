using System.Collections.Generic;
using UnityEngine;

namespace ContentWarning
{
    public enum NotificationType
    {
        Info,
        Success,
        Warning,
        Error
    }

    public enum NotificationDuration
    {
        sh = 3,
        ssh = 4,
        med = 5,
        mmed = 7,
        lon = 10
    }

    /// <summary>
    /// Всплывающие уведомления в углу экрана в стиле UITheme ("Void Violet").
    /// Используется из любого места мода одной строкой, без предварительной настройки:
    ///
    ///     Notification.Show("Чит включён", "NoClip");
    ///     Notification.Success("Готово", "Деньги начислены");
    ///     Notification.Error("Ошибка", "Игрок не найден");
    ///
    /// Рендерер (скрытый GameObject с OnGUI) создаётся автоматически при первом вызове.
    /// </summary>
    public static class Notification
    {
        public static void Show(string header, string message = null, NotificationDuration duration = NotificationDuration.sh, NotificationType type = NotificationType.Info)
        {
            NotificationRenderer.EnsureExists().Push(header, message, duration, type);
        }

        public static void Info(string header, string message = null, NotificationDuration duration = NotificationDuration.sh)
            => Show(header, message, duration, NotificationType.Info);

        public static void Success(string header, string message = null, NotificationDuration duration = NotificationDuration.sh)
            => Show(header, message, duration, NotificationType.Success);

        public static void Warning(string header, string message = null, NotificationDuration duration = NotificationDuration.sh)
            => Show(header, message, duration, NotificationType.Warning);

        public static void Error(string header, string message = null, NotificationDuration duration = NotificationDuration.sh)
            => Show(header, message, duration, NotificationType.Error);
    }

    /// <summary>
    /// Внутренний MonoBehaviour, который держит очередь уведомлений и рисует карточки
    /// через OnGUI. Использовать напрямую не нужно — вызывайте методы класса Notification.
    /// </summary>
    internal class NotificationRenderer : MonoBehaviour
    {
        private class Entry
        {
            public string Header;
            public string Message;
            public float Duration;
            public float TimeShown;
            public NotificationType Type;
        }

        private static NotificationRenderer instance;
        private readonly List<Entry> entries = new List<Entry>();

        private const float CardWidth = 300f;
        private const float Padding = 10f;
        private const float FadeIn = 0.2f;
        private const float FadeOut = 0.4f;
        private const float TopMargin = 20f;
        private const float RightMargin = 20f;
        private const float Spacing = 8f;
        private const int MaxQueued = 8;

        private const float BarHeight = 3f;
        private const float BarTopGap = 8f; // отступ между текстом и баром

        public static NotificationRenderer EnsureExists()
        {
            if (instance != null) return instance;

            var go = new GameObject("[ContentWarning] NotificationRenderer");
            Object.DontDestroyOnLoad(go);
            instance = go.AddComponent<NotificationRenderer>();
            return instance;
        }

        public void Push(string header, string message, NotificationDuration duration, NotificationType type)
        {
            entries.Add(new Entry
            {
                Header = header,
                Message = message,
                Duration = (float)duration, // enum задан значениями 3/5/10 — это уже секунды
                TimeShown = Time.time,
                Type = type
            });

            if (entries.Count > MaxQueued)
                entries.RemoveAt(0);
        }

        private void Update()
        {
            if (entries.Count == 0) return;

            for (int i = entries.Count - 1; i >= 0; i--)
            {
                float elapsed = Time.time - entries[i].TimeShown;
                if (elapsed >= entries[i].Duration + FadeOut)
                    entries.RemoveAt(i);
            }
        }

        private void OnGUI()
        {
            if (entries.Count == 0) return;

            try
            {
                UITheme.EnsureInitialized();

                float y = TopMargin;

                foreach (var entry in entries)
                {
                    float elapsed = Time.time - entry.TimeShown;
                    float alpha = ComputeAlpha(elapsed, entry.Duration);
                    if (alpha <= 0f) continue;

                    var headerStyle = new GUIStyle(UITheme.Header) { wordWrap = true };
                    var bodyStyle = new GUIStyle(UITheme.Label) { wordWrap = true };

                    var headerContent = new GUIContent(entry.Header);
                    bool hasBody = !string.IsNullOrEmpty(entry.Message);
                    var bodyContent = hasBody ? new GUIContent(entry.Message) : null;

                    float innerWidth = CardWidth - Padding * 2f - 8f;
                    float headerHeight = headerStyle.CalcHeight(headerContent, innerWidth);
                    float bodyHeight = hasBody ? bodyStyle.CalcHeight(bodyContent, innerWidth) : 0f;

                    float cardHeight = Padding * 2f + headerHeight + (hasBody ? bodyHeight + 4f : 0f) + BarTopGap + BarHeight;
                    float x = Screen.width - CardWidth - RightMargin;
                    var cardRect = new Rect(x, y, CardWidth, cardHeight);

                    Color prevColor = GUI.color;
                    Color typeColor = TypeColor(entry.Type);

                    // Фон карточки — тот же запечённый градиент/скругление/свечение, что и у окна мода
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.Box(cardRect, GUIContent.none, UITheme.Window());

                    // Цветной маркер слева — тип уведомления читается по цвету
                    var markerRect = new Rect(cardRect.x + 6f, cardRect.y + 8f, 4f, cardHeight - 16f);
                    GUI.color = new Color(typeColor.r, typeColor.g, typeColor.b, alpha);
                    GUI.DrawTexture(markerRect, Texture2D.whiteTexture);

                    GUI.color = new Color(1f, 1f, 1f, alpha);

                    var headerRect = new Rect(cardRect.x + Padding + 8f, cardRect.y + Padding, innerWidth, headerHeight);
                    GUI.Label(headerRect, entry.Header, headerStyle);

                    float bodyBottom = headerRect.yMax;
                    if (hasBody)
                    {
                        var bodyRect = new Rect(cardRect.x + Padding + 8f, headerRect.yMax + 4f, innerWidth, bodyHeight);
                        GUI.Label(bodyRect, entry.Message, bodyStyle);
                        bodyBottom = bodyRect.yMax;
                    }

                    // Прогресс-бар — сколько времени осталось до исчезновения.
                    // Считаем от момента показа до конца fade-out, чтобы бар опустошался
                    // синхронно с полным исчезновением карточки (не только "активной" фазы).
                    float totalLifetime = entry.Duration + FadeOut;
                    float progress = 1f - Mathf.Clamp01(elapsed / totalLifetime);

                    float barY = bodyBottom + BarTopGap;
                    var barTrackRect = new Rect(cardRect.x + Padding + 8f, barY, innerWidth, BarHeight);
                    var barFillRect = new Rect(barTrackRect.x, barTrackRect.y, barTrackRect.width * progress, BarHeight);

                    // Трек — приглушённый, полупрозрачный
                    GUI.color = new Color(1f, 1f, 1f, alpha * 0.15f);
                    GUI.DrawTexture(barTrackRect, Texture2D.whiteTexture);

                    // Заливка — цвет типа уведомления, сужается со временем
                    GUI.color = new Color(typeColor.r, typeColor.g, typeColor.b, alpha * 0.9f);
                    GUI.DrawTexture(barFillRect, Texture2D.whiteTexture);

                    GUI.color = prevColor;
                    y += cardHeight + Spacing;
                }
            }
            catch (System.Exception ex)
            {
                MainController.logger.LogError($"❌ NotificationRenderer OnGUI error: {ex.Message}");
            }
        }

        private static float ComputeAlpha(float elapsed, float duration)
        {
            if (elapsed < FadeIn) return elapsed / FadeIn;
            if (elapsed < duration) return 1f;

            float fadeOutElapsed = elapsed - duration;
            if (fadeOutElapsed < FadeOut) return 1f - fadeOutElapsed / FadeOut;

            return 0f;
        }

        private static Color TypeColor(NotificationType type)
        {
            switch (type)
            {
                case NotificationType.Success: return UITheme.ToggleOn;
                case NotificationType.Warning: return new Color(0.85f, 0.65f, 0.25f);
                case NotificationType.Error: return UITheme.ToggleOff;
                case NotificationType.Info:
                default: return UITheme.Accent;
            }
        }
    }
}