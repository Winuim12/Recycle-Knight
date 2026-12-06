using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Review-03 reference pixels. Exact physical footprints leave clearance where roofs overlap in the illustration.
    public static class CampusTerrainLayout
    {
        public static Vector2 Point(float x, float y) => CampusMap2D.Point(x, y);
        public static Vector2 Pixel(Vector2 world) => new Vector2(world.x * 1386f / 64f + 693f, 568f - world.y * 1386f / 64f);
        public static Rect Park => Rect.MinMaxRect(395, 380, 765, 600);
        public static Rect Field => Rect.MinMaxRect(780, 380, 1200, 600);
        public static Vector2 Spawn => Point(440, 612);
        public static Vector2[] ReviewStops => new[] { Spawn, Point(610, 483), Point(988, 485), Point(228, 875), Point(547, 275) };
        public static readonly string[] Names = { "9", "B3", "B4", "1", "2", "B1A", "B1B", "B1 connector", "B2 vertical", "B2 horizontal" };
        public static readonly Rect[] Buildings = {
            Rect.MinMaxRect(343,100,414,335), Rect.MinMaxRect(367,239,535,335), Rect.MinMaxRect(555,120,950,255),
            Rect.MinMaxRect(291,815,347,966), Rect.MinMaxRect(293,645,350,785),
            Rect.MinMaxRect(442,690,500,965), Rect.MinMaxRect(642,690,700,965), Rect.MinMaxRect(500,690,642,746),
            Rect.MinMaxRect(776,636,832,965), Rect.MinMaxRect(832,696,1177,780)
        };
    }
}
