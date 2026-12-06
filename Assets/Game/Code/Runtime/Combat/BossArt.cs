using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class BossArt : ScriptableObject
    {
        public Texture2D[] views;
        public Texture2D effects;
        public CleanupArt shared;
        private readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        private readonly Dictionary<Texture2D,Color32[]> pixels=new Dictionary<Texture2D,Color32[]>();
        private Sprite[] scrapProjectileFrames;
        private static readonly int[] UpCuts={0,234,440,668,866,1066,1254};
        private static readonly int[] EffectX={0,226,492,774,1034,1296,1536};
        private static readonly int[] EffectY={0,382,578,815,1024};
        public static BossArt Load()=>GameAssets.Load<BossArt>("BossArt");
        internal Sprite[] ScrapProjectileFrames
        {
            get
            {
                if (scrapProjectileFrames != null && scrapProjectileFrames[0] != null) return scrapProjectileFrames;
                scrapProjectileFrames = new Sprite[6];
                for (int frame = 0; frame < scrapProjectileFrames.Length; frame++)
                    scrapProjectileFrames[frame] = Effect(1, frame);
                return scrapProjectileFrames;
            }
        }
        public Rect SourceRect(int view,int row,int frame)
        {
            var t=views[view];int top=view==1?UpCuts[row]:Mathf.RoundToInt(row*t.height/6f);
            int bottom=view==1?UpCuts[row+1]:Mathf.RoundToInt((row+1)*t.height/6f);
            int left=Mathf.RoundToInt(frame*t.width/6f),right=Mathf.RoundToInt((frame+1)*t.width/6f);
            return new Rect(left,t.height-bottom,right-left,bottom-top);
        }
        public Rect EffectRect(int row,int frame)=>new Rect(EffectX[frame],effects.height-EffectY[row+1],EffectX[frame+1]-EffectX[frame],EffectY[row+1]-EffectY[row]);
        private Rect Opaque(Texture2D texture,Rect rect)
        {
            if(!pixels.TryGetValue(texture,out var data))pixels[texture]=data=texture.GetPixels32();
            int minX=(int)rect.width,minY=(int)rect.height,maxX=-1,maxY=-1;
            for(int y=0;y<rect.height;y++)for(int x=0;x<rect.width;x++)
                if(data[((int)rect.y+y)*texture.width+(int)rect.x+x].a>127)
                {minX=Mathf.Min(minX,x);minY=Mathf.Min(minY,y);maxX=Mathf.Max(maxX,x);maxY=Mathf.Max(maxY,y);}
            return Rect.MinMaxRect(minX,minY,maxX+1,maxY+1);
        }
        public Sprite Actor(StudentFacing facing,int row,int frame)
        {
            int view=facing==StudentFacing.Left?2:(int)facing;frame=Mathf.Clamp(frame,0,5);row=Mathf.Clamp(row,0,5);
            string key=view+":"+row+":"+frame;if(cache.TryGetValue(key,out var s)&&s!=null)return s;
            var texture=views[view];var rect=SourceRect(view,row,frame);var bounds=Opaque(texture,rect);
            float ppu=Opaque(texture,SourceRect(view,0,0)).height/2.277f;
            // Anchor to the bottom of the full pose, retaining idle PPU through squash/collapse.
            s=Sprite.Create(texture,rect,new Vector2(bounds.center.x/rect.width,bounds.yMin/rect.height),ppu,0,SpriteMeshType.FullRect);
            s.name="Overlord "+key;cache[key]=s;return s;
        }
        public Sprite Effect(int row,int frame)
        {
            string key="effect:"+row+":"+frame;if(cache.TryGetValue(key,out var s)&&s!=null)return s;
            var rect=EffectRect(row,frame);var bounds=Opaque(effects,rect);
            // Trim modular beam pieces to their visible core so tiling doesn't repeat transparent gaps.
            if(row==3)rect=new Rect(rect.x+bounds.x,rect.y+bounds.y,bounds.width,bounds.height);
            // Uniformly size beam parts to the damaging width; vertical tiling
            // must not repeat two narrow cores when a wider beam is requested.
            // The stomp debris peaks at about 150 texels from its shared ground center.
            // Author it at one unit of radius so gameplay can scale it with the hit area.
            float ppu=row==0?150f:row==1?430f:row==2?240f:bounds.height/BossBeam2D.Width;
            var pivot = row == 0 ? new Vector2(.5f, 147f / rect.height) : Vector2.one * .5f;
            s=Sprite.Create(effects,rect,pivot,ppu,0,SpriteMeshType.FullRect);
            s.name="Overlord effect "+row+":"+frame;cache[key]=s;return s;
        }
    }
}
