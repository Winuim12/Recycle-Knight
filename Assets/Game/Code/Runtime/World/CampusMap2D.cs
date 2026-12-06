using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Common campus coordinate system. Gameplay anchors follow the final modular home.
    public sealed class CampusMap2D : MonoBehaviour
    {
        public const float ReferenceWidth = 1386f, ReferenceHeight = 1136f, WorldWidth = 64f;

        public static float WorldHeight => WorldWidth * ReferenceHeight / ReferenceWidth;
        public static Rect WorldBounds => new Rect(-WorldWidth / 2f, -WorldHeight / 2f, WorldWidth, WorldHeight);
        public static Vector2 Point(float x, float y) => new Vector2(
            (x - ReferenceWidth / 2f) * WorldWidth / ReferenceWidth,
            (ReferenceHeight / 2f - y) * WorldWidth / ReferenceWidth);
        public static Rect PixelRect(float left, float top, float right, float bottom)
        {
            var min = Point(left, bottom); var max = Point(right, top);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        public static Vector2 Spawn => Point(442f, 602f);
        public static Vector2 Station => Point(600f, 356f);
        public static Vector2 Bus => Point(217f, 885f);
        public static Vector2 Friend => Point(510f, 522f);
        public static Vector2 FieldEntrance => Point(756f, 484f);
    }
}
