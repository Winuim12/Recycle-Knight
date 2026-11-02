using UnityEngine;

namespace RecycleKnight.Prototype
{
    public enum StudentFacing { Down, Up, Right, Left }

    public static class StudentAnimationFrames
    {
        private static Sprite[] cached;
        public static bool HasDirectionalSet { get; private set; }
        public const string ResourcePrefix = "Characters/HcmutStudent";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetCache() { cached = null; HasDirectionalSet = false; }

        public static StudentFacing ResolveFacing(Vector2 direction)
        {
            if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
                return direction.x < 0f ? StudentFacing.Left : StudentFacing.Right;
            return direction.y > 0f ? StudentFacing.Up : StudentFacing.Down;
        }

        public static int FrameIndex(StudentFacing facing, int actionRow, int frame)
        {
            var view = facing == StudentFacing.Left ? 2 : (int)facing;
            return view * 12 + actionRow * 4 + frame;
        }

        public static Sprite[] Load()
        {
            if (cached != null && cached[0] != null) return cached;
            var views = new[] { "Down", "Up", "Right" };
            var textures = new Texture2D[3];
            var complete = true;
            for (var index = 0; index < 3; index++)
            {
                textures[index] = GameAssets.Load<Texture2D>(ResourcePrefix + views[index] + "-v2");
                if (textures[index] == null || !textures[index].isReadable) complete = false;
            }
            if (complete)
            {
                var frames = new Sprite[36];
                for (var view = 0; view < 3; view++)
                    if (!Extract(textures[view], views[view], frames, view * 12)) return null;
                HasDirectionalSet = true;
                return cached = frames;
            }
            var legacy = GameAssets.Load<Texture2D>(ResourcePrefix + "Animations-v1");
            if (legacy == null || !legacy.isReadable) return null;
            var fallback = new Sprite[12];
            if (!Extract(legacy, "Down", fallback, 0)) return null;
            HasDirectionalSet = false;
            return cached = fallback;
        }

        private static bool Extract(Texture2D texture, string view, Sprite[] frames, int start)
        {
            var width = texture.width / 4;
            var height = texture.height / 3;
            var pixels = texture.GetPixels32();
            var bounds = new RectInt[12];
            var referenceHeight = 0f;
            var anchorX = 0f;
            for (var row = 0; row < 3; row++)
                for (var column = 0; column < 4; column++)
                {
                    var originX = column * width;
                    var originY = (2 - row) * height;
                    int minX = width, minY = height, maxX = -1, maxY = -1;
                    for (var yy = 0; yy < height; yy++)
                        for (var xx = 0; xx < width; xx++)
                            if (pixels[(originY + yy) * texture.width + originX + xx].a > 127)
                            {
                                minX = Mathf.Min(minX, xx); minY = Mathf.Min(minY, yy);
                                maxX = Mathf.Max(maxX, xx); maxY = Mathf.Max(maxY, yy);
                            }
                    if (maxX < minX) { Debug.LogError("Empty student animation cell: " + view + " " + row + ":" + column); return false; }
                    bounds[row * 4 + column] = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
                    if (row == 0)
                    {
                        referenceHeight += maxY - minY + 1;
                        anchorX += (minX + maxX + 1) * 0.5f;
                    }
                }
            // One PPU per sheet preserves pixel aspect; do not rescale individual bent-knee poses.
            var ppu = referenceHeight / 4f / 1.25f;
            anchorX /= 4f;
            for (var row = 0; row < 3; row++)
                for (var column = 0; column < 4; column++)
                {
                    var index = row * 4 + column;
                    var pivot = new Vector2(anchorX / width, (bounds[index].yMin + ppu * 0.55f) / height);
                    var sprite = Sprite.Create(texture, new Rect(column * width, (2 - row) * height, width, height),
                        pivot, ppu, 0, SpriteMeshType.FullRect);
                    sprite.name = view + "_" + new[] { "Idle", "Walk", "Attack" }[row] + "_" + column;
                    frames[start + index] = sprite;
                }
            return true;
        }
    }
}
