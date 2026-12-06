namespace RecycleKnight.Prototype
{
    // Presentation flags are deliberately unavailable in a player build.
    public static class GameplayDebugOverlay
    {
#if UNITY_EDITOR
        public static bool ShowBottomNotifications {get;set;}
        public static bool ShowMapStatistics {get;set;}
#else
        public static bool ShowBottomNotifications=>false;
        public static bool ShowMapStatistics=>false;
#endif
    }
}
