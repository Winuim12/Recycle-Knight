using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Fence lines describe existing solid ground. They never modify the seeded manifest.
    public sealed class WastelandBoundary2D : MonoBehaviour
    {
        private readonly List<SpriteRenderer> dirty = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> clean = new List<SpriteRenderer>();
        private CleanupRestoration2D restoration;
        private WastelandBoundaryArt art;
        private Material material;
        private float nextRefresh;
        public void Initialize(ProceduralCleanupMap2D map)
        {
            art = WastelandBoundaryArt.Load(); material = map.art.material;
            if (art == null) return;
            var posts = new HashSet<Vector2Int>();
            var layout = map.Layout;
            bool Walk(int x,int y) => x >= 0 && y >= 0 && x < ProceduralCleanupLayout.Width && y < ProceduralCleanupLayout.Height && layout.Walk[x,y];
            for (int y = 0; y < ProceduralCleanupLayout.Height; y++) for (int x = 0; x < ProceduralCleanupLayout.Width; x++)
            {
                if (!Walk(x,y)) continue;
                if (!Walk(x,y-1)) Edge(new Vector2Int(x,y),new Vector2Int(x+1,y),posts);
                if (!Walk(x,y+1)) Edge(new Vector2Int(x,y+1),new Vector2Int(x+1,y+1),posts);
                if (!Walk(x-1,y)) Edge(new Vector2Int(x,y),new Vector2Int(x,y+1),posts);
                if (!Walk(x+1,y)) Edge(new Vector2Int(x+1,y),new Vector2Int(x+1,y+1),posts);
            }
            // Shared posts cap infill ends and corners, so neighbouring modules do not duplicate them.
            foreach (var point in posts) Pair("Fence post",World(point),2,false);
        }
        private static Vector2 World(Vector2Int corner) => new Vector2(corner.x - ProceduralCleanupLayout.Width / 2f, corner.y - ProceduralCleanupLayout.Height / 2f);
        private void Edge(Vector2Int a,Vector2Int b,HashSet<Vector2Int> posts)
        {
            bool horizontal = a.y == b.y;
            Vector2 position = horizontal ? (World(a)+World(b))*.5f : World(a);
            Pair(horizontal ? "Fence infill E-W" : "Fence infill N-S",position,horizontal ? 0 : 1,horizontal);
            posts.Add(a); posts.Add(b);
        }
        private void Pair(string name,Vector2 position,int kind,bool tile)
        {
            var host = new GameObject(name); host.transform.SetParent(transform,false); host.transform.position = position;
            for(int row = 0; row < 2; row++)
            {
                var child = new GameObject(row == 0 ? "Polluted" : "Restored"); child.transform.SetParent(host.transform,false);
                var sr = child.AddComponent<SpriteRenderer>(); sr.sprite = art.Fence(row == 1,kind); sr.sharedMaterial = material;
                sr.sortingOrder = Mathf.RoundToInt(-position.y*100) + (kind == 2 ? 3 : 0) + row;
                if(tile && sr.sprite != null)
                {
                    // Repeat/crop mesh infill between posts, without stretching artwork pixels.
                    sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(1,sr.sprite.bounds.size.y);
                }
                sr.color = new Color(1,1,1,row == 0 ? 1 : 0);
                (row == 0 ? dirty : clean).Add(sr);
            }
            ObstacleOcclusion2D.Ensure(host);
        }
        private void Start() => restoration = GetComponentInParent<ProceduralCleanupMap2D>()?.GetComponent<CleanupRestoration2D>();
        private void Update()
        {
            if(restoration == null || Time.time < nextRefresh) return;
            nextRefresh = Time.time + .1f;
            float value = restoration.Displayed;
            foreach(var sr in dirty) if(sr != null) sr.color = new Color(1,1,1,1-value);
            foreach(var sr in clean) if(sr != null) sr.color = new Color(1,1,1,value);
        }
    }
}
