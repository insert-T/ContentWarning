using Content.Manager;
using System.Collections.Generic;
using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Legacy compatibility facade.
    /// Existing menu calls can continue using Render.* while all actual drawing
    /// is handled by ESPRenderer_Pro/ESPRenderer.
    /// </summary>
    public class Render
    {
        public static bool Enabled = false;
        public static Shader DefaultShader;

        public static bool renderTrigger = false;
        public static bool renderBot = false;
        public static bool renderitems = false;
        public static bool renderplayer = false;

        public static Camera cam;
        public static List<Player> PlayerControllers = new List<Player>();
        public static float distance;

        public static void Update()
        {
            ESPRenderer.Update();
            cam = Camera.main;
        }

        public static void Toggle4()
        {
            Enabled = !Enabled;
        }

        public static void RenderAll()
        {
            if (!Enabled)
                return;

            ESPRenderer.Render(
                renderplayer,
                renderBot,
                renderitems,
                renderTrigger,
                ESPRenderer.ShowAggro);
        }

        public static void RenderPlayer()
        {
            if (!Enabled)
                return;

            ESPRenderer.Render(true, false, false, false, false);
        }

        public static void RenderBOT()
        {
            if (!Enabled)
                return;

            ESPRenderer.Render(false, true, false, false, ESPRenderer.ShowAggro);
        }

        public static void RenderTrigger()
        {
            if (!Enabled)
                return;

            ESPRenderer.Render(false, false, false, true, false);
        }

        public static void RenderItems()
        {
            if (!Enabled)
                return;

            ESPRenderer.Render(false, false, true, false, false);
        }
    }
}