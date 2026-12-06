using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class CleanupArt : ScriptableObject
    {
        public Texture2D[] student, monster;
        public Texture2D polluted, restored, props, trash, litter, effects;
        public Material material;
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public static CleanupArt Load() => GameAssets.Load<CleanupArt>("CleanupArt");

        public Sprite Cell(Texture2D texture, int columns, int rows, int column, int row, float height, bool feet = false)
        {
            string key = texture.name + columns + ":" + rows + ":" + column + ":" + row + ":" + height + ":" + feet;
            if (sprites.TryGetValue(key, out var cached) && cached != null) return cached;
            var rect = CellRect(texture, columns, rows, column, row);
            var bounds = Opaque(texture, rect);
            float ppu = bounds.height / height;
            float anchorX = bounds.center.x;
            // Actor sheets share the ready/idle frame's scale; bent and defeated poses retain it.
            if (feet && (columns == 3 || columns == 6))
            {
                var reference = Opaque(texture, new Rect(0, (rows - 1) * texture.height / (float)rows, texture.width / (float)columns, texture.height / (float)rows));
                ppu = reference.height / height;
                anchorX = reference.center.x;
            }
            var pivot = new Vector2(anchorX / rect.width, (feet ? bounds.yMin + (columns == 3 ? ppu * 0.55f : 0f) : bounds.center.y) / rect.height);
            var sprite = Sprite.Create(texture, rect, pivot, ppu, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            sprites[key] = sprite;
            return sprite;
        }
        internal static Rect CellRect(Texture2D texture, int columns, int rows, int column, int row)
        {
            int x = Mathf.RoundToInt(column * texture.width / (float)columns);
            int right = Mathf.RoundToInt((column + 1) * texture.width / (float)columns);
            int y = Mathf.RoundToInt((rows - row - 1) * texture.height / (float)rows);
            int top = Mathf.RoundToInt((rows - row) * texture.height / (float)rows);
            return Rect.MinMaxRect(x, y, right, top);
        }
        private readonly Dictionary<Texture2D, Color32[]> pixels = new Dictionary<Texture2D, Color32[]>();
        private Rect Opaque(Texture2D texture, Rect rect)
        {
            if (!pixels.TryGetValue(texture, out var data)) pixels[texture] = data = texture.GetPixels32();
            int minX = (int)rect.width, minY = (int)rect.height, maxX = 0, maxY = 0;
            for (int y = 0; y < rect.height; y++) for (int x = 0; x < rect.width; x++)
                if (data[((int)rect.y + y) * texture.width + (int)rect.x + x].a > 127)
                { minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y); maxX = Mathf.Max(maxX, x); maxY = Mathf.Max(maxY, y); }
            return Rect.MinMaxRect(minX, minY, maxX + 1, maxY + 1);
        }
        public Sprite Student(StudentFacing facing, int frame)
        {
            int view = facing == StudentFacing.Left ? 2 : (int)facing;
            // Player root scale is .60714287. Its standing visual height is .759 world units.
            return Cell(student[view], 3, 2, frame % 3, frame / 3, 1.25f, true);
        }
        public Sprite Monster(StudentFacing facing, int row, int frame)
        {
            int view = facing == StudentFacing.Left ? 2 : (int)facing;
            return Cell(monster[view], 6, 4, frame, row, 1.05f, true);
        }
        public Sprite Ground(bool clean, int kind, int variant)
        {
            var texture = clean ? restored : polluted;
            var key = texture.name + kind + ":" + variant;
            if (sprites.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            int half = texture.width / 2;
            const int size = 156;
            int x = (kind % 2) * half + (variant % 3) * size;
            int y = (1 - kind / 2) * half + (variant / 3 % 3) * size;
            return sprites[key] = Sprite.Create(texture, new Rect(x, y, size, size), Vector2.one * 0.5f, size, 0, SpriteMeshType.FullRect);
        }
    }
}
