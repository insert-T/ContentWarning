using Content.Manager;
using Photon.Realtime;
using System; 
using System.Collections.Generic;
using System.Linq;
using System.Runtime;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static DummyMonsterContentProvider;
using static ContentWarning.MainController;
using static HasSpaceTest;

namespace ContentWarning
{
    public class Render
    {
        public static bool Enabled = false;
        public static Shader DefaultShader;
        public static bool renderTrigger = false;
        public static bool renderBot = false;
        public static bool renderitems = false;
        public static bool renderplayer = false;
        private static Color lightBlue = new Color(0f, 1f, 1f);
        public static Color limeColor = new Color(0f, 1f, 0f);
        private static float timeSinceLastUpdate = 0f;
        private static float updateInterval = 2f;
        private static Player[] players;
        private static Bot[] bots;
        private static UseDivingBellButton[] divingBells;
        private static ItemInstance[] items;
        public static Camera cam;
        public static List<Player> PlayerControllers = new List<Player>();
        public static float distance;

        public static void Update()
        {
            Render.timeSinceLastUpdate += Time.deltaTime;
            if (Render.timeSinceLastUpdate >= Render.updateInterval)
            {
                Render.players = UnityEngine.Object.FindObjectsOfType<Player>();
                Render.PlayerControllers = Resources.FindObjectsOfTypeAll<Player>().ToList<Player>();
                Render.bots = UnityEngine.Object.FindObjectsOfType<Bot>();
                Render.divingBells = UnityEngine.Object.FindObjectsOfType<UseDivingBellButton>();
                Render.items = UnityEngine.Object.FindObjectsOfType<ItemInstance>();
                Render.cam = Camera.main;
                Render.timeSinceLastUpdate = 0f;
            }
        }

        private string[] enemyNames = new string[] { "AnglerMimic", "Harpooner", "BarnacleBall", "Fire", "BigSlap", "BigSlap_Small", "BlackHoleBot", "ButtonRobot", "CamCreep", "Mime", "Bombs", "Dog", "Ear", "EyeGuy", "Flicker", "Ghost", "Jello", "Knifo", "Larva", "Infiltrator2", "Mouthe", "Streamer", "", "Slurper", "Snatcho", "Spider", "SnailSpawner", "Toolkit_Fan", "Toolkit_Hammer", "Toolkit_Iron", "Toolkit_Vaccum", "Toolkit_Wisk", "Weeping", "Zombe", "Arms" };
        public static void Toggle4()
        {
            Enabled = !Enabled;
        }

        public static void RenderAll()
        {
            if (Enabled)
            {
                if (renderBot)
                {
                    RenderBOT();
                }
                if (renderTrigger)
                {
                    RenderTrigger();
                }
                if (renderitems)
                {
                    RenderItems();
                }
                if (renderplayer)
                {
                    RenderPlayer();
                }
            }
        }

        public static void RenderPlayer()
        {
            foreach (Player player in PlayerControllers)
            {
                Vector3.Distance(Player.localPlayer.transform.position, player.transform.position);
                Vector3 vector2 = Camera.main.WorldToScreenPoint(player.HeadPosition());
                if (vector2.z > 0f)
                {
                    vector2.y = (float)Screen.height - vector2.y;
                    GUI.color = Color.green;
                    GUI.Label(new Rect(new Vector2(vector2.x, vector2.y), new Vector2(100f, 100f)), "Player");
                }
            }
        }


        public static void RenderBOT()
        {
            foreach (var monster in UnityEngine.Object.FindObjectsOfType<Bot>())
            {
               
                Debug.Log($"Monster Object Name: {monster.gameObject.name}");

                Vector3 headPosition = monster.transform.position + Vector3.up * 2.0f;
                Vector3 screenPos = Camera.main.WorldToScreenPoint(headPosition);

                float distance = Vector3.Distance(Camera.main.transform.position, monster.transform.position);

                if (screenPos.z > 0)
                {
                    screenPos.y = Screen.height - screenPos.y;

                    GUI.color = Color.red;
                    GUI.Label(new Rect(new Vector2(screenPos.x, screenPos.y), new Vector2(100f, 100f)), monster.name);
                }
            }
        }




        public static void RenderTrigger()
        {
            foreach (var player in UnityEngine.Object.FindObjectsOfType<PlayerController>())
            {

                Vector3 headPosition = player.transform.position + Vector3.up * 2.0f;
                Vector3 screenPos = Camera.main.WorldToScreenPoint(headPosition);


                float distance = Vector3.Distance(Camera.main.transform.position, player.transform.position);
                float size = 5000 / distance;


                if (screenPos.z > 0)
                {

                    screenPos.y = Screen.height - screenPos.y;

                    string labeltext = $"<color=blue>Trigger</color> <color=yellow>[{distance:F1}m]</color>";
                    VisualUtil.DrawString(screenPos, labeltext);

                }
            }
        }

        public static void RenderItems()
        {

            foreach (var flashlight in UnityEngine.Object.FindObjectsOfType<Flashlight>())
            {
                if (flashlight == null)
                {
                    continue;
                }

                Vector3 position3 = flashlight.transform.position;
                Vector3 screenPos = Camera.main.WorldToScreenPoint(position3);

                if (screenPos.z > 0f)
                {
                    screenPos.y = Screen.height - screenPos.y;
                    float distance = Vector3.Distance(Camera.main.transform.position, flashlight.transform.position);
                    string labeltext = $"<color=yellow><b>Flashlight [{distance:F1}m]</b></color>";
                    VisualUtil.DrawString(screenPos, labeltext);
                }
            }
            foreach (var defib in UnityEngine.Object.FindObjectsOfType<Defib>())
            {
                if (defib == null)
                {
                    continue;
                }

                Vector3 position = defib.transform.position;
                Vector3 screenPos = Camera.main.WorldToScreenPoint(position);

                if (screenPos.z > 0f)
                {
                    screenPos.y = Screen.height - screenPos.y;
                    float distance = Vector3.Distance(Camera.main.transform.position, defib.transform.position);
                    string labeltext = $"<color=green><b>Defibrillator [{distance:F1}m]</b></color>";
                    VisualUtil.DrawString(screenPos, labeltext);
                }
            }

            foreach (var shockStick in UnityEngine.Object.FindObjectsOfType<ShockStick>())
            {
                if (shockStick == null)
                {
                    continue;
                }

                Vector3 position = shockStick.transform.position;
                Vector3 screenPos = Camera.main.WorldToScreenPoint(position);

                if (screenPos.z > 0f)
                {
                    screenPos.y = Screen.height - screenPos.y;
                    float distance = Vector3.Distance(Camera.main.transform.position, shockStick.transform.position);
                    string labeltext = $"<color=orange><b>Shock Stick [{distance:F1}m]</b></color>";
                    VisualUtil.DrawString(screenPos, labeltext);
                }
            }


            foreach (var videoCamera in UnityEngine.Object.FindObjectsOfType<VideoCamera>())
            {
                if (videoCamera == null)
                {
                    continue;
                }

                Vector3 position = videoCamera.transform.position;
                Vector3 screenPos = Camera.main.WorldToScreenPoint(position);

                if (screenPos.z > 0f)
                {
                    screenPos.y = Screen.height - screenPos.y;
                    float distance = Vector3.Distance(Camera.main.transform.position, videoCamera.transform.position);
                    string labeltext = $"<color=blue><b>Video Camera [{distance:F1}m]</b></color>";
                    VisualUtil.DrawString(screenPos, labeltext);
                }
            }
            foreach (var hook in UnityEngine.Object.FindObjectsOfType<RescueHook>())
            {
                if (hook == null)
                {
                    continue;
                }

                Vector3 position = hook.transform.position;
                Vector3 screenPos = Camera.main.WorldToScreenPoint(position);

                if (screenPos.z > 0f)
                {
                    screenPos.y = Screen.height - screenPos.y;
                    float distance = Vector3.Distance(Camera.main.transform.position, hook.transform.position);
                    string labeltext = $"<color=blue><b>Rescue hook [{distance:F1}m]</b></color>";
                    VisualUtil.DrawString(screenPos, labeltext);
                }
            }
        }


    }
}
