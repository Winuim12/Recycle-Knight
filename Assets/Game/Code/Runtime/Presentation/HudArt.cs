using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class HudArt : ScriptableObject
    {
        public enum Icon { Heart,EmptyHeart,Shield,EmptyShield,Attack,Bag,Enemy,Points,Treatment,Material,Reserve,Compass }
        public Sprite[] icons=new Sprite[12];
        private static HudArt cached;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()=>cached=null;
        public static void Draw(Rect rect,Icon icon)
        {
            if(cached==null)cached=GameAssets.Load<HudArt>("HudArt");
            var sprite=cached!=null&&cached.icons!=null&&(int)icon<cached.icons.Length?cached.icons[(int)icon]:null;
            if(sprite==null)return;
            var r=sprite.rect;var t=sprite.texture;
            RecyclingStationArt.Draw(rect,t,new Rect(r.x/t.width,r.y/t.height,r.width/t.width,r.height/t.height));
        }
        public static void Hearts(Rect area,int current,int maximum)
        {
            int count=Mathf.Clamp(maximum,1,10);float cell=Mathf.Min(26,area.width/count),value=Mathf.Max(1,maximum)/(float)count;
            for(int i=0;i<count;i++)
            {
                var r=new Rect(area.x+i*cell,area.y,cell-2,area.height);Draw(r,Icon.EmptyHeart);
                float fraction=Mathf.Clamp01((current-i*value)/value);
                if(fraction<=0)continue;
                GUI.BeginGroup(new Rect(r.x,r.y,r.width*fraction,r.height));Draw(new Rect(0,0,r.width,r.height),Icon.Heart);GUI.EndGroup();
            }
        }
        public static void Bar(Rect area,float fraction,Color fill)
        {
            PixelUITheme.Slot(area);var r=new Rect(area.x+4,area.y+4,(area.width-8)*Mathf.Clamp01(fraction),area.height-8);
            if(r.width<=0)return;PixelUITheme.Fill(r,fill);
            PixelUITheme.Fill(new Rect(r.x,r.y,r.width,Mathf.Min(2,r.height)),Color.Lerp(fill,Color.white,.4f));
        }
    }
}
