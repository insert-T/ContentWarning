using UnityEngine;
using System;

namespace ContentWarning
{
    public class RGBAColor
    {
        public float r, g, b, a;
        public RGBAColor(Color color) { r = color.r; g = color.g; b = color.b; a = color.a; }
        public RGBAColor(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color GetColor() { return new Color(r, g, b, a); }
    }

    public static class VisualUtil
    {
        // Перегрузка с цветом
        public static void DrawString(Vector2 position, string label, RGBAColor color, bool centered = true, bool alignMiddle = false)
        {
            Color oldColor = GUI.color;
            GUI.color = color.GetColor();
            DrawStringInternal(position, label, centered);
            GUI.color = oldColor;
        }

        // Перегрузка без цвета (используется в Render.cs)
        public static void DrawString(Vector2 position, string label, bool centered = true, bool alignMiddle = false)
        {
            DrawStringInternal(position, label, centered);
        }

        private static void DrawStringInternal(Vector2 position, string label, bool centered)
        {
            var content = new GUIContent(label);
            var size = GUI.skin.label.CalcSize(content);
            var upperLeft = centered ? position - size / 2f : position;
            GUI.Label(new Rect(upperLeft, size), content);
        }
    }

    public static class ESP
    {
        private static Player[] players;
        private static Bot[] bots;
        private static ItemInstance[] items;
        private static PlayerController[] triggers;
        private static Camera cam;
        private static float updateTime = 0f;
        private static float updateInterval = 1f;

        private static RGBAColor purpleColor = new RGBAColor(180f, 0f, 255f, 1f);
        private static RGBAColor redColor = new RGBAColor(255f, 0f, 0f, 1f);
        private static RGBAColor yellowColor = new RGBAColor(255f, 255f, 0f, 1f);
        private static RGBAColor cyanColor = new RGBAColor(0f, 255f, 255f, 1f);

        public static void Update()
        {
            updateTime += Time.deltaTime;
            if (updateTime >= updateInterval)
            {
                cam = Camera.main;
                players = UnityEngine.Object.FindObjectsOfType<Player>();
                bots = UnityEngine.Object.FindObjectsOfType<Bot>();
                items = UnityEngine.Object.FindObjectsOfType<ItemInstance>();
                triggers = UnityEngine.Object.FindObjectsOfType<PlayerController>();
                updateTime = 0f;
            }
        }

        public static void Render(bool espPlayers, bool espMonsters, bool espItems, bool espTriggers)
        {
            if (cam == null) return;

            if (espPlayers && players != null)
            {
                foreach (Player player in players)
                {
                    if (player == null || player == Player.localPlayer) continue;
                    Vector3 headPos = player.HeadPosition();
                    Vector3 screenPos = cam.WorldToScreenPoint(headPos);
                    if (screenPos.z > 0)
                    {
                        screenPos.y = Screen.height - screenPos.y;
                        float distance = Vector3.Distance(cam.transform.position, player.transform.position);
                        string playerName = player.name ?? "Player";
                        string label = $"{playerName} [{distance:F1}m]";
                        VisualUtil.DrawString(screenPos, label, purpleColor, true, true);
                    }
                }
            }

            if (espMonsters && bots != null)
            {
                foreach (Bot bot in bots)
                {
                    if (bot == null) continue;
                    Vector3 headPos = bot.transform.position + Vector3.up * 2.0f;
                    Vector3 screenPos = cam.WorldToScreenPoint(headPos);
                    if (screenPos.z > 0)
                    {
                        screenPos.y = Screen.height - screenPos.y;
                        float distance = Vector3.Distance(cam.transform.position, bot.transform.position);
                        string label = $"Monster [{distance:F1}m]";
                        VisualUtil.DrawString(screenPos, label, redColor, true, true);
                    }
                }
            }

            if (espItems && items != null)
            {
                foreach (ItemInstance item in items)
                {
                    if (item == null) continue;
                    Vector3 screenPos = cam.WorldToScreenPoint(item.transform.position);
                    if (screenPos.z > 0)
                    {
                        screenPos.y = Screen.height - screenPos.y;
                        float distance = Vector3.Distance(cam.transform.position, item.transform.position);

                        // Получаем название предмета
                        string itemName = item.name ?? "Item";
                        // Убираем "(Clone)" из названия если есть
                        if (itemName.Contains("(Clone)"))
                        {
                            itemName = itemName.Replace("(Clone)", "").Trim();
                        }

                        string label = $"{itemName} [{distance:F1}m]";
                        GUI.color = Color.yellow;
                        GUI.Label(new Rect(screenPos.x - 75, screenPos.y - 10, 150, 20), label);
                        GUI.color = Color.white;
                    }
                }
            }


            if (espTriggers && triggers != null)
            {
                foreach (PlayerController trigger in triggers)
                {
                    if (trigger == null) continue;
                    Vector3 headPos = trigger.transform.position + Vector3.up * 2.0f;
                    Vector3 screenPos = cam.WorldToScreenPoint(headPos);
                    if (screenPos.z > 0)
                    {
                        screenPos.y = Screen.height - screenPos.y;
                        float distance = Vector3.Distance(cam.transform.position, trigger.transform.position);
                        string label = $"Trigger [{distance:F1}m]";
                        VisualUtil.DrawString(screenPos, label, cyanColor, true, true);
                    }
                }
            }
        }
    }
}