using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Fades corner HUD panels while the player stands underneath them, so the character is never hidden.
    public static class HudOcclusion
    {
        public const float HiddenAlpha = .3f;
        private const float FadeSpeed = 7f, Margin = 10f;
        private static readonly Dictionary<string, float> alphas = new Dictionary<string, float>();
        private static readonly Dictionary<string, int> updatedFrame = new Dictionary<string, int>();
        private static int playerFrame = -1;
        private static Transform playerSource;
        private static Rect playerRect;
        private static bool playerVisible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            alphas.Clear(); updatedFrame.Clear(); playerFrame = -1; playerSource = null; playerVisible = false;
        }

        // Unscaled GUI-pixel rectangle (top-left origin) around the player's body.
        public static bool TryPlayerGuiRect(Transform player, out Rect rect)
        {
            if (playerFrame != Time.frameCount || playerSource != player)
            {
                playerFrame = Time.frameCount; playerSource = player; playerVisible = false;
                var camera = Camera.main;
                if (player != null && camera != null)
                {
                    // Local rig space: feet at -.55, assembled height 1.25 (see ModularStudentRig2D).
                    Vector3 a = camera.WorldToScreenPoint(player.TransformPoint(new Vector3(-.45f, -.6f, 0f)));
                    Vector3 b = camera.WorldToScreenPoint(player.TransformPoint(new Vector3(.45f, .8f, 0f)));
                    if (a.z >= 0f && b.z >= 0f)
                    {
                        playerRect = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Screen.height - Mathf.Max(a.y, b.y),
                            Mathf.Max(a.x, b.x), Screen.height - Mathf.Min(a.y, b.y));
                        playerVisible = true;
                    }
                }
            }
            rect = playerRect;
            return playerVisible;
        }

        // Smoothed opacity for one panel. guiRect is in unscaled GUI pixels.
        public static float Alpha(string key, Rect guiRect, Transform player)
        {
            if (!alphas.TryGetValue(key, out float alpha)) alpha = 1f;
            bool covered = TryPlayerGuiRect(player, out var body) &&
                body.Overlaps(new Rect(guiRect.x - Margin, guiRect.y - Margin, guiRect.width + Margin * 2, guiRect.height + Margin * 2));
            // OnGUI runs several times per frame; advance the fade once per frame only.
            if (!updatedFrame.TryGetValue(key, out int frame) || frame != Time.frameCount)
            {
                updatedFrame[key] = Time.frameCount;
                alpha = Mathf.MoveTowards(alpha, covered ? HiddenAlpha : 1f, FadeSpeed * Time.unscaledDeltaTime);
                alphas[key] = alpha;
            }
            return alpha;
        }

        public static void Apply(float alpha)
        {
            GUI.color = new Color(1f, 1f, 1f, alpha);
            PixelUITheme.Opacity = alpha;
        }

        public static void Clear()
        {
            GUI.color = Color.white;
            PixelUITheme.Opacity = 1f;
        }

        public static Rect Scaled(Rect rect, float scale) =>
            new Rect(rect.x * scale, rect.y * scale, rect.width * scale, rect.height * scale);
    }
}
