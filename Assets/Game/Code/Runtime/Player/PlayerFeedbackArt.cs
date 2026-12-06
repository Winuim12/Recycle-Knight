using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class PlayerFeedbackArt : ScriptableObject
    {
        public const float DefeatDuration = .96f;
        public Texture2D[] defeat = new Texture2D[3];
        public Texture2D punch;
        private readonly Dictionary<int, Sprite[]> defeatFrames = new Dictionary<int, Sprite[]>();
        private Sprite[] punchFrames;
        public static PlayerFeedbackArt Load() => GameAssets.Load<PlayerFeedbackArt>("PlayerFeedbackArt");
        public bool HasDefeat => defeat != null && defeat.Length == 3 && defeat[0] != null && defeat[1] != null && defeat[2] != null;
        public Sprite Defeat(StudentFacing facing,int frame)
        {
            if(!HasDefeat)return null;
            int view=facing == StudentFacing.Left ? 2 : (int)facing;
            if(!defeatFrames.TryGetValue(view,out var frames))
            {
                var texture=defeat[view]; var pixels=texture.GetPixels32();
                var bounds=new Rect[6];
                for(int i=0;i<6;i++)bounds[i]=Opaque(texture,pixels,DefeatCell(texture,i));
                // One PPU per view: collapsed body volume is never fitted to standing height.
                float ppu=Mathf.Max(1,bounds[0].height)/1.25f;
                float anchorX=bounds[0].center.x;
                frames=new Sprite[6];
                for(int i=0;i<6;i++)
                {
                    var rect=DefeatCell(texture,i);
                    // Calibrate each floor-contact line; the root/collider stays in place.
                    // The legacy student root sits .55 local units above its feet.
                    var pivot=new Vector2(anchorX/rect.width,(bounds[i].yMin+ppu*.55f)/rect.height);
                    frames[i]=Sprite.Create(texture,rect,pivot,ppu,0,SpriteMeshType.FullRect);
                    frames[i].name="Student defeat "+view+":"+i;
                }
                defeatFrames[view]=frames;
            }
            return frames[Mathf.Clamp(frame,0,5)];
        }
        public Sprite Punch(int frame)
        {
            if(punch==null)return null;
            if(punchFrames==null)
            {
                var pixels=punch.GetPixels32(); float extent=1;
                var regions=new Rect[4];
                for(int i=0;i<4;i++)
                {
                    var bounds=Opaque(punch,pixels,Cell(punch,2,2,i));
                    regions[i]=bounds;
                    extent=Mathf.Max(extent,bounds.width,bounds.height);
                }
                punchFrames=new Sprite[4];
                for(int i=0;i<4;i++)
                {
                    var rect=Cell(punch,2,2,i);
                    var pivot=new Vector2(regions[i].center.x/rect.width,regions[i].center.y/rect.height);
                    punchFrames[i]=Sprite.Create(punch,rect,pivot,extent/.55f,0,SpriteMeshType.FullRect);
                    punchFrames[i].name="White punch impact "+i;
                }
            }
            return punchFrames[Mathf.Clamp(frame,0,3)];
        }
        private static Rect Cell(Texture2D texture,int columns,int rows,int index)
        {
            int col=index%columns,row=index/columns;
            int left=Mathf.RoundToInt(col*texture.width/(float)columns),right=Mathf.RoundToInt((col+1)*texture.width/(float)columns);
            int bottom=Mathf.RoundToInt((rows-row-1)*texture.height/(float)rows),top=Mathf.RoundToInt((rows-row)*texture.height/(float)rows);
            return new Rect(left,bottom,right-left,top-bottom);
        }
        private static Rect DefeatCell(Texture2D texture,int index)
        {
            var rect=Cell(texture,3,2,index);
            // The rows have ample blank separation; include a small safety margin
            // across their division for shoes/low hands close to the nominal edge.
            float padding=Mathf.Round(texture.height*.02f);
            float bottom=Mathf.Max(0,rect.yMin-padding),top=Mathf.Min(texture.height,rect.yMax+padding);
            return Rect.MinMaxRect(rect.xMin,bottom,rect.xMax,top);
        }
        private static Rect Opaque(Texture2D texture,Color32[] pixels,Rect rect)
        {
            int minX=(int)rect.width,minY=(int)rect.height,maxX=-1,maxY=-1;
            for(int y=0;y<rect.height;y++)for(int x=0;x<rect.width;x++)
                if(pixels[((int)rect.y+y)*texture.width+(int)rect.x+x].a>192)
                {minX=Mathf.Min(minX,x);minY=Mathf.Min(minY,y);maxX=Mathf.Max(maxX,x);maxY=Mathf.Max(maxY,y);}
            return maxX<minX?new Rect(0,0,rect.width,rect.height):Rect.MinMaxRect(minX,minY,maxX+1,maxY+1);
        }
    }
}
