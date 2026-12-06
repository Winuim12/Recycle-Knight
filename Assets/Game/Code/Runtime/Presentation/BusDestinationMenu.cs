using System;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Presentation only; HomeBusStop2D owns proximity, input and travel.
    public static class BusDestinationMenu
    {
        private const string IconPath = "UI/BusDestinations/";
        private const float MarkerSize = 42f, MarkerHitSize = 58f;
        private static readonly Color32 SelectedEdge = new Color32(255, 220, 111, 255);
        private static readonly Color32 AvailableEdge = new Color32(234, 245, 238, 255);
        private static readonly Color32 LockedEdge = new Color32(174, 165, 144, 255);
        private static readonly string[] Destinations = {
            "HCMUT Campus", "Polluted Park", "Toxic Wetland", "Landfill" };
        private static readonly string[] RouteNumbers = { "H", "1", "2", "3" };
        private static readonly string[] Scenes = { null, "PrototypeMap", "PrototypeMap2", "FinalBoss" };
        private static readonly Vector2[] Anchors = {
            new Vector2(.125f, .57f), new Vector2(.356f, .342f),
            new Vector2(.665f, .64f), new Vector2(.845f, .29f) };
        private static readonly string[] Objectives = {
            "Your current stop.", CleanupObjective(Scenes[1]), CleanupObjective(Scenes[2]),
            "Defeat the Scrap Overlord." };
        private static Texture2D map, campusPin, check, padlock;
        private static GUIStyle headingStyle, destinationStyle, markerStyle, selectedMarkerStyle, objectiveStyle;

        public static string SceneFor(int stop) => stop > 0 && stop < Scenes.Length ? Scenes[stop] : null;
        public static bool Available(int stop, PrototypeRunState state) => state != null &&
            state.Map1Available &&
            (stop == 1 || (stop == 2 && state.Map2Available) || (stop == 3 && state.Map2Completed && (!state.Guidance.Enabled || state.Guidance.bossUnlocked)));

        public static bool CanSelect(int stop, PrototypeRunState state) => stop == 0 || Available(stop, state);

        private static bool Completed(int stop, PrototypeRunState state) =>
            stop == 1 ? state.Map1Completed : stop == 2 ? state.Map2Completed : stop == 3 && state.BossDefeated;

        private static string CleanupObjective(string scene)
        {
            var config = new ProceduralCleanupConfig();
            config.ApplyDistribution(scene);
            return $"Defeat {config.enemies + config.rangedEnemies} enemies and collect all trash.";
        }

        public static void Draw(PrototypeRunState state, int selected, Action<int> select, Action travel, Action close, string message)
        {
            if (state == null) return;
            if (!CanSelect(selected, state)) selected = 0;
            map ??= GameAssets.Load<Texture2D>("UI/BusRouteMap-v1");
            campusPin ??= GameAssets.Load<Texture2D>(IconPath + "campus-pin");
            check ??= GameAssets.Load<Texture2D>(IconPath + "route-check");
            padlock ??= GameAssets.Load<Texture2D>(IconPath + "route-lock");
            headingStyle ??= PixelUITheme.Label(27, true, TextAnchor.MiddleLeft);
            destinationStyle ??= PixelUITheme.Label(22, true, TextAnchor.MiddleLeft);
            markerStyle ??= PixelUITheme.Label(20, true, TextAnchor.MiddleCenter);
            selectedMarkerStyle ??= new GUIStyle(markerStyle);
            selectedMarkerStyle.normal.textColor = Color.white;
            objectiveStyle ??= PixelUITheme.Label(17, false, TextAnchor.MiddleLeft);

            float scale = Mathf.Max(.01f, Mathf.Min(Screen.width / 1280f, Screen.height / 800f));
            float width = Screen.width / scale, height = Screen.height / scale;
            Rect mapArea = MapArea(width, height, map != null ? (float)map.width / map.height : 3f);
            var panel = Rect.MinMaxRect(mapArea.x - 23, mapArea.y - 74, mapArea.xMax + 23, mapArea.yMax + 115);
            PixelUITheme.Fill(new Rect(0, 0, width, height), new Color(0, 0, 0, .55f));
            PixelUITheme.Panel(panel);
            GameLocalization.Label(new Rect(mapArea.x, panel.y + 22, mapArea.width - 100, 36), "Bus destinations", headingStyle);
            if (PixelUITheme.Button(new Rect(mapArea.xMax - 74, panel.y + 23, 74, 34), "Close"))
            {
                close();
                return;
            }

            var border = Rect.MinMaxRect(mapArea.x - 3, mapArea.y - 3, mapArea.xMax + 3, mapArea.yMax + 3);
            PixelUITheme.Slot(border);
            if (map != null) GUI.DrawTexture(mapArea, map, ScaleMode.StretchToFill);
            for (int stop = 0; stop < Destinations.Length; stop++)
            {
                if (DrawMarker(mapArea, stop, state, selected == stop))
                {
                    select(stop);
                    selected = stop;
                    message = null;
                }
            }

            var details = new Rect(mapArea.x - 3, mapArea.yMax + 14, mapArea.width + 6, 80);
            PixelUITheme.Fill(details, new Color32(151, 151, 151, 255));
            PixelUITheme.Fill(new Rect(details.x + 1, details.y + 1, details.width - 2, details.height - 2),
                new Color32(210, 210, 210, 255));
            GameLocalization.Label(new Rect(details.x + 12, details.y + 10, details.width - 150, 28),
                Destinations[selected], destinationStyle);
            GameLocalization.Label(new Rect(details.x + 12, details.y + 39, details.width - 150, 32),
                string.IsNullOrEmpty(message) ? Objectives[selected] : message, objectiveStyle);

            bool enabled = GUI.enabled;
            GUI.enabled = enabled && Available(selected, state);
            bool go = PixelUITheme.Button(new Rect(details.xMax - 122, details.center.y - 18, 110, 36), "Travel", 17);
            GUI.enabled = enabled;
            if (go) travel();
        }

        private static Rect MapArea(float width, float height, float aspect)
        {
            const float panelPadding = 46, surroundingHeight = 189;
            float mapWidth = Mathf.Min(1100 - panelPadding, width - 2 * panelPadding, (height - surroundingHeight - 36) * aspect);
            float mapHeight = mapWidth / aspect;
            return new Rect((width - mapWidth) / 2, (height - mapHeight - surroundingHeight) / 2 + 74, mapWidth, mapHeight);
        }

        private static Rect MarkerHitRect(Rect mapArea, int stop)
        {
            var anchor = mapArea.position + Vector2.Scale(mapArea.size, Anchors[stop]);
            float half = MarkerHitSize * .5f;
            return new Rect(anchor.x - half, anchor.y - (stop == 0 ? MarkerHitSize : half), MarkerHitSize, MarkerHitSize);
        }

        private static bool DrawMarker(Rect mapArea, int stop, PrototypeRunState state, bool selected)
        {
            Rect hit = MarkerHitRect(mapArea, stop);
            bool unlocked = CanSelect(stop, state);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && unlocked;
            bool clicked = GUI.Button(hit, GUIContent.none, GUIStyle.none);
            GUI.enabled = enabled;

            Color32 edge = selected ? SelectedEdge : unlocked ? AvailableEdge : LockedEdge;
            if (stop == 0 && campusPin != null)
            {
                // Keep the enlarged pin based on the same campus anchor.
                var pinBase = new Rect(hit.center.x - 22, hit.yMax - 9, 44, 13);
                GUI.DrawTexture(pinBase, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, edge, 0f, 6f);
                GUI.DrawTexture(new Rect(pinBase.x + 2, pinBase.y + 2, 40, 9), Texture2D.whiteTexture,
                    ScaleMode.StretchToFill, true, 0f, PixelUITheme.Ink, 0f, 4f);
                var color = GUI.color;
                if (selected) GUI.color = new Color(.82f, .82f, .82f);
                GUI.DrawTexture(new Rect(hit.center.x - 20, hit.yMax - 48 + (selected ? 1 : 0), 40, 48), campusPin);
                GUI.color = color;
                return clicked;
            }

            float half = MarkerSize * .5f;
            var tile = new Rect(hit.center.x - half, hit.center.y - half, MarkerSize, MarkerSize);
            PixelUITheme.Fill(Rect.MinMaxRect(tile.xMin - 5, tile.yMin - 5, tile.xMax + 5, tile.yMax + 5),
                new Color32(24, 28, 26, 225));
            PixelUITheme.Fill(Rect.MinMaxRect(tile.xMin - 3, tile.yMin - 3, tile.xMax + 3, tile.yMax + 3), edge);
            if (selected) PixelUITheme.Slot(tile);
            else PixelUITheme.Panel(tile);
            if (!unlocked) PixelUITheme.Fill(tile, new Color(.23f, .23f, .21f, .33f));
            GameLocalization.Label(tile, RouteNumbers[stop], selected ? selectedMarkerStyle : markerStyle);
            var badge = !unlocked ? padlock : Completed(stop, state) ? check : null;
            if (badge != null) GUI.DrawTexture(new Rect(tile.xMax - 12, tile.y - 10, 22, 22), badge);
            return clicked;
        }
    }
}
