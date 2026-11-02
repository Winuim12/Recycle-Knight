using UnityEngine;

namespace RecycleKnight.Prototype
{
    public static class PlayerSpriteGeometry
    {
        // Remove artwork distortion without changing the authored collision footprint.
        public static bool NormalizeScale(Transform player)
        {
            var old = player.localScale;
            var uniform = Mathf.Abs(old.y);
            if (uniform < 0.0001f) return false;
            if (Mathf.Approximately(old.x, uniform) && Mathf.Approximately(old.y, uniform)) return false;
            foreach (var box in player.GetComponents<BoxCollider2D>())
            {
                box.size = new Vector2(box.size.x * Mathf.Abs(old.x) / uniform,
                    box.size.y * Mathf.Abs(old.y) / uniform);
                box.offset = new Vector2(box.offset.x * old.x / uniform, box.offset.y * old.y / uniform);
            }
            player.localScale = new Vector3(uniform, uniform, old.z);
            return true;
        }
    }
}
