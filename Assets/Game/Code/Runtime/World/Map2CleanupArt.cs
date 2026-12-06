using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class Map2CleanupArt : ScriptableObject
    {
        public Texture2D[] drum;
        public Texture2D pools, acidEffects;
        public CleanupArt shared;
        [Header("Acid Projectile Outline")]
        [SerializeField] private Color projectileOutlineColor = new Color(1f, .2f, .2f, 1f);
        [SerializeField, Range(1, 2)] private int projectileOutlinePixels = 2;
        [SerializeField, Range(0f, 1f)] private float projectileGlowOpacity = 0f;
        internal const int AcidProjectileFrameCount = 4;
        [System.NonSerialized] private Mesh[] acidProjectileOutlines;
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly Dictionary<Texture2D, Color32[]> pixels = new Dictionary<Texture2D, Color32[]>();
        public static Map2CleanupArt Load() => GameAssets.Load<Map2CleanupArt>("Map2CleanupArt");
        internal Mesh[] AcidProjectileOutlines
        {
            get
            {
                if (acidProjectileOutlines is { Length: AcidProjectileFrameCount } && acidProjectileOutlines[0] != null)
                    return acidProjectileOutlines;
                var frames = new Sprite[AcidProjectileFrameCount];
                for (int frame = 0; frame < frames.Length; frame++) frames[frame] = Effect(0, frame);
                acidProjectileOutlines = ProjectileOutline.Build(frames, projectileOutlinePixels,
                    projectileOutlineColor, projectileGlowOpacity, pixels[acidEffects]);
                return acidProjectileOutlines;
            }
        }

        private void OnDisable()
        {
            if (acidProjectileOutlines == null) return;
            foreach (var mesh in acidProjectileOutlines)
            {
                if (mesh == null) continue;
                if (Application.isPlaying) Destroy(mesh);
                else DestroyImmediate(mesh);
            }
            acidProjectileOutlines = null;
        }
        public Sprite Drum(StudentFacing facing, int row, int frame)
        {
            int view = facing == StudentFacing.Left ? 2 : (int)facing;
            return shared.Cell(drum[view], 6, 4, frame, row, 1.05f, true);
        }
        private RectInt CellRect(Texture2D texture, int columns, int rows, int col, int row)
        {
            int x = Mathf.RoundToInt(col * texture.width / (float)columns), y = Mathf.RoundToInt((rows - row - 1) * texture.height / (float)rows);
            return new RectInt(x, y, Mathf.RoundToInt((col + 1) * texture.width / (float)columns) - x,
                Mathf.RoundToInt((rows - row) * texture.height / (float)rows) - y);
        }
        private RectInt Bounds(Texture2D texture, RectInt rect)
        {
            if (!pixels.TryGetValue(texture, out var data)) pixels[texture] = data = texture.GetPixels32();
            int minX=rect.width,minY=rect.height,maxX=0,maxY=0;
            for(int y=0;y<rect.height;y++) for(int x=0;x<rect.width;x++)
                if(data[(rect.y+y)*texture.width+rect.x+x].a>127)
                {minX=Mathf.Min(minX,x);minY=Mathf.Min(minY,y);maxX=Mathf.Max(maxX,x);maxY=Mathf.Max(maxY,y);}
            return new RectInt(minX,minY,maxX-minX+1,maxY-minY+1);
        }
        private Sprite Slice(string key, Texture2D texture, RectInt rect, Vector2 pivot, float ppu)
        {
            if(sprites.TryGetValue(key,out var cached)&&cached!=null)return cached;
            var sprite=Sprite.Create(texture,new Rect(rect.x,rect.y,rect.width,rect.height),pivot,ppu,0,SpriteMeshType.FullRect);
            sprite.name=key;return sprites[key]=sprite;
        }
        public Sprite Pool(int shape, int stage)
        {
            var rect=CellRect(pools,3,3,stage,shape); var bounds=Bounds(pools,rect);
            var reference=Bounds(pools,CellRect(pools,3,3,0,shape));
            float width=shape==1?3f:2.3f;
            return Slice("pool-"+shape+"-"+stage,pools,rect,
                new Vector2(bounds.center.x/rect.width,bounds.center.y/rect.height),reference.width/width);
        }
        public Sprite Effect(int row,int frame)
        {
            var rect=CellRect(acidEffects,4,3,frame,row);
            var reference=Bounds(acidEffects,CellRect(acidEffects,4,3,0,row));
            // One PPU per effect sequence; splashes expand naturally rather than being rescaled per frame.
            float ppu=reference.width/(row==0?0.42f:row==1?0.45f:0.55f);
            return Slice("acid-"+row+"-"+frame,acidEffects,rect,
                new Vector2(reference.center.x/rect.width,reference.center.y/rect.height),ppu);
        }
    }
}
