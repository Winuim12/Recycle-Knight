using UnityEngine;
namespace RecycleKnight.Prototype
{
    public sealed class DiamondTreeArt:ScriptableObject
    {
        public Sprite tree;
        public Texture2D apple;
        public Rect appleUV=new Rect(0,0,1,1);
        private static DiamondTreeArt cached;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()=>cached=null;
        public static DiamondTreeArt Load()=>cached!=null?cached:cached=GameAssets.Load<DiamondTreeArt>("DiamondTreeArt");
        public void DrawApple(Rect area){if(apple!=null)RecyclingStationArt.Draw(area,apple,appleUV);}
    }
}
