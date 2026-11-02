using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class AutosorterArt : ScriptableObject
    {
        public Sprite platform,machine;
        public static AutosorterArt Load()=>GameAssets.Load<AutosorterArt>("AutosorterArt");
        public Sprite State(bool built)=>built?machine:platform;
        public void Draw(Rect area,bool built)
        {
            var s=State(built);if(s==null)return;var r=s.rect;var t=s.texture;
            RecyclingStationArt.Draw(area,t,new Rect(r.x/t.width,r.y/t.height,r.width/t.width,r.height/t.height));
        }
    }
}
