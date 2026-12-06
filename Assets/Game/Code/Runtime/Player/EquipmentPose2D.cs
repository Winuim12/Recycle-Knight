using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Pose data comes from the active body frame, never the tallest limb or sprite rectangle.
    public sealed class EquipmentPose2D
    {
        public Vector2 chest,head,chestSize,headSize;
        private readonly List<Vector2> skin=new List<Vector2>();
        private static readonly Dictionary<Sprite,EquipmentPose2D> cache=new Dictionary<Sprite,EquipmentPose2D>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()=>cache.Clear();
        public static EquipmentPose2D Measure(Sprite sprite)
        {
            if(cache.TryGetValue(sprite,out var pose))return pose;
            pose=new EquipmentPose2D();var rect=sprite.rect;var texture=sprite.texture;var data=texture.GetPixels32();
            int l=(int)rect.xMax,r=(int)rect.x,b=(int)rect.yMax,t=(int)rect.y;
            for(int y=(int)rect.y;y<(int)rect.yMax;y++)for(int x=(int)rect.x;x<(int)rect.xMax;x++)
                if(data[y*texture.width+x].a>192){l=Mathf.Min(l,x);r=Mathf.Max(r,x+1);b=Mathf.Min(b,y);t=Mathf.Max(t,y+1);}
            float h=Mathf.Max(1,t-b),cx=rect.x+sprite.pivot.x,ppu=sprite.pixelsPerUnit;
            int wl=t,wr=b,wx=l,wy=r;bool white=false;float headTop=b+h*.98f;
            for(int y=b;y<t;y++)for(int x=l;x<r;x++)
            {
                var c=data[y*texture.width+x];if(c.a<192)continue;
                float yy=(y-b)/h;
                bool skin=c.r>125&&c.g>55&&c.g<215&&c.b<145&&c.r>c.g*1.14f;
                // Exclude the face from the grip candidates, but retain raised hands outside it.
                if(skin&&!(yy>.62f&&Mathf.Abs(x-cx)<h*.16f))
                    pose.skin.Add(new Vector2((x-rect.x-sprite.pivot.x)/ppu,(y-rect.y-sprite.pivot.y)/ppu));
                if(yy>.30f&&yy<.65f&&Mathf.Abs(x-cx)<h*.18f&&c.r>165&&c.g>165&&c.b>165&&
                    Mathf.Max(c.r,Mathf.Max(c.g,c.b))-Mathf.Min(c.r,Mathf.Min(c.g,c.b))<55)
                {
                    if(!white){wx=x;wy=x;wl=y;wr=y;white=true;}
                    wx=Mathf.Min(wx,x);wy=Mathf.Max(wy,x);wl=Mathf.Min(wl,y);wr=Mathf.Max(wr,y);
                }
            }
            // Hair top in the central head column cannot be displaced by a raised fist.
            for(int y=t-1;y>b+h*.65f;y--)
            {
                bool found=false;
                for(int x=Mathf.Max(l,(int)(cx-h*.12f));x<Mathf.Min(r,(int)(cx+h*.12f));x++)
                {var c=data[y*texture.width+x];if(c.a>192&&c.r<100&&c.g<105&&c.b<130){headTop=y;found=true;break;}}
                if(found)break;
            }
            Vector2 Point(float x,float y)=>new Vector2((x-rect.x-sprite.pivot.x)/ppu,(y-rect.y-sprite.pivot.y)/ppu);
            pose.chest=white?Point((wx+wy)*.5f,(wl+wr)*.5f):Point(cx,b+h*.48f);
            pose.chestSize=white?new Vector2((wy-wx+1)/ppu,(wr-wl+1)/ppu):new Vector2(h*.30f/ppu,h*.24f/ppu);
            pose.headSize=new Vector2(h*.48f/ppu,h*.32f/ppu);
            pose.head=Point(cx,headTop+h*.01f-h*.16f);
            cache[sprite]=pose;return pose;
        }
        public Vector2 Grip(Vector2 expected,bool flip)
        {
            if(flip)expected.x=-expected.x;
            float best=float.PositiveInfinity;Vector2 point=expected;
            foreach(var p in skin)
            {float distance=(p-expected).sqrMagnitude;if(distance<best){best=distance;point=p;}}
            if(flip)point.x=-point.x;return point;
        }
        public static void Fit(Transform part,Sprite sprite,Vector2 centre,Vector2 size,bool flip)
        {
            if(sprite==null)return;
            float scale=Mathf.Min(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y);
            if(flip)centre.x=-centre.x;
            part.localPosition=centre;part.localScale=Vector3.one*scale;part.localRotation=Quaternion.identity;
        }
    }
}
