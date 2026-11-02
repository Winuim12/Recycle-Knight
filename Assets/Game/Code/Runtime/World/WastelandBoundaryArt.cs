using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Independent resource: the boss and existing shared CleanupArt remain untouched.
    public sealed class WastelandBoundaryArt : ScriptableObject
    {
        public Texture2D fences, ground;
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly Dictionary<int, Rect> fenceBounds = new Dictionary<int, Rect>();
        public static WastelandBoundaryArt Load() => GameAssets.Load<WastelandBoundaryArt>("WastelandBoundaryArt");
        public Sprite Ground(bool clean, bool gravel, int variant)
        {
            if (ground == null) return null;
            variant = Mathf.Abs(variant % 9);
            string key = "ground:" + clean + gravel + variant;
            if (sprites.TryGetValue(key, out var cached) && cached != null) return cached;
            int halfX = ground.width / 2, halfY = ground.height / 2;
            int size = Mathf.Min(156, Mathf.Min(halfX, halfY) / 3);
            int x = (gravel ? halfX : 0) + variant % 3 * size;
            int y = (clean ? 0 : halfY) + variant / 3 * size;
            return sprites[key] = Sprite.Create(ground, new Rect(x,y,size,size), Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
        }
        public Sprite Fence(bool clean, int kind)
        {
            if (fences == null) return null;
            string key = "fence:" + clean + ":" + kind;
            if (sprites.TryGetValue(key, out var cached) && cached != null) return cached;
            // Generated atlas uses a wide horizontal panel, thin side strip and post.
            // These explicit regions follow that composition instead of assuming equal thirds.
            int half = fences.height / 2;
            int left = kind == 0 ? 0 : kind == 1 ? fences.width / 2 : fences.width * 7 / 10;
            int right = kind == 0 ? fences.width / 2 : kind == 1 ? fences.width * 7 / 10 : fences.width;
            if (!fenceBounds.TryGetValue(kind, out var bounds))
            {
                int minX = right, maxX = left, minY = half, maxY = 0;
                var pixels = fences.GetPixels32();
                for (int row = 0; row < 2; row++)
                    for (int y = 0; y < half; y++) for (int x = left; x < right; x++)
                        if (pixels[(row * half + y) * fences.width + x].a > 192)
                        { minX = Mathf.Min(minX,x); maxX = Mathf.Max(maxX,x); minY = Mathf.Min(minY,y); maxY = Mathf.Max(maxY,y); }
                bounds = minX <= maxX && minY <= maxY ? Rect.MinMaxRect(minX,minY,maxX+1,maxY+1) : new Rect(left,0,right-left,half);
                fenceBounds[kind] = bounds;
            }
            // Same crop and scale for dirty/clean rows keeps their contact and joins stable.
            var rect = new Rect(bounds.x, (clean ? 0 : half) + bounds.y, bounds.width, bounds.height);
            float ppu = kind == 0 ? bounds.width / 2f : kind == 1 ? bounds.height : bounds.height / .7f;
            cached = Sprite.Create(fences, rect, new Vector2(.5f,0), ppu, 0, SpriteMeshType.FullRect);
            cached.name = key; sprites[key] = cached; return cached;
        }
    }
}
