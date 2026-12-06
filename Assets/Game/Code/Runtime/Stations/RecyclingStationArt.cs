using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class RecyclingStationArt : ScriptableObject
    {
        public Texture2D bins, bag, trash;
        public static RecyclingStationArt Load() => GameAssets.Load<RecyclingStationArt>("RecyclingStationArt");
        public Rect BinUV(int column) => new Rect(column * 0.25f, 0.11f, 0.25f, 0.81f);
        public Rect TrashUV(WasteCategory category, string itemName)
        {
            string name = (itemName ?? "").ToLowerInvariant();
            bool second = name.Contains("tissue") || name.Contains("can") || name.Contains("apple") || name.Contains("bulb");
            return new Rect((int)category * 0.25f, second ? 0f : 0.5f, 0.25f, 0.5f);
        }
        public Rect TrashUV(CleanupProgress2D.CollectedWaste item)
        {
            if (trash == null || (item.SpriteVariant != WasteSpriteVariant.TopRow &&
                item.SpriteVariant != WasteSpriteVariant.BottomRow))
                return TrashUV(item.Category, item.DisplayName);

            int row = item.SpriteVariant == WasteSpriteVariant.TopRow ? 0 : 1;
            Rect rect = CleanupArt.CellRect(trash, 4, 2, (int)item.Category, row);
            return new Rect(rect.x / trash.width, rect.y / trash.height,
                rect.width / trash.width, rect.height / trash.height);
        }
        public static void Draw(Rect area, Texture2D texture, Rect uv)
        {
            if (texture == null) return;
            float aspect = texture.width * uv.width / (texture.height * uv.height);
            float width = Mathf.Min(area.width, area.height * aspect), height = width / aspect;
            var destination = new Rect(area.center.x - width * 0.5f, area.center.y - height * 0.5f, width, height);
            GUI.DrawTextureWithTexCoords(destination, texture, uv, true);
        }
    }
}
