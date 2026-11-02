using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Calibrate against opaque player pixels, not a guessed height or transparent cell size.
    public static class StreetTrafficSizing
    {
        public const float DefaultHeightRatio=1.25f;
        private static readonly Dictionary<Sprite,float> heights=new Dictionary<Sprite,float>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()=>heights.Clear();
        public static float OpaqueHeight(Sprite sprite)
        {
            if(sprite==null)return 0;
            if(heights.TryGetValue(sprite,out float height))return height;
            if(!sprite.texture.isReadable)return sprite.bounds.size.y;
            var r=sprite.rect;var pixels=sprite.texture.GetPixels32();int low=(int)r.yMax,high=(int)r.yMin;
            for(int y=(int)r.yMin;y<(int)r.yMax;y++)for(int x=(int)r.xMin;x<(int)r.xMax;x++)
                if(pixels[y*sprite.texture.width+x].a>127){low=Mathf.Min(low,y);high=Mathf.Max(high,y+1);}
            height=Mathf.Max(0,high-low)/sprite.pixelsPerUnit;heights[sprite]=height;return height;
        }
        public static float PlayerHeight(PlayerMovement2D player)
        {
            if(player==null)return 0;
            var frames=StudentAnimationFrames.Load();
            var sprite=frames!=null&&frames.Length>0?frames[0]:player.GetComponent<SpriteRenderer>()?.sprite;
            return OpaqueHeight(sprite)*Mathf.Abs(player.transform.lossyScale.y);
        }
        public static void Apply(StreetTrafficRider2D rider,PlayerMovement2D player,float ratio=DefaultHeightRatio)
        {
            if(rider==null||rider.art==null)return;
            float playerHeight=PlayerHeight(player),reference=OpaqueHeight(rider.art.Frame(rider.kind,StudentFacing.Down,0));
            if(playerHeight<=0||reference<=0)return;
            float parent=rider.transform.parent!=null?Mathf.Abs(rider.transform.parent.lossyScale.y):1f;
            float scale=playerHeight*Mathf.Clamp(ratio,1f,1.5f)*Mathf.Max(.1f,rider.sizeMultiplier)/reference/Mathf.Max(.0001f,parent);
            rider.transform.localScale=Vector3.one*scale;
        }
    }
}
