using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class OpeningComicArt : ScriptableObject
    {
        public Texture2D[] illustrations=new Texture2D[11];
        public Texture2D background,man,monster;
        public Material actorMaterial;
        public float appearanceSeconds=2.6f,swallowSeconds=1.5f;
        public bool IsReady
        {
            get
            {
                if(illustrations==null||illustrations.Length!=11||background==null||man==null||monster==null)return false;
                for(int i=0;i<11;i++)if(i!=6&&i!=7&&illustrations[i]==null)return false;
                return true;
            }
        }
        public static OpeningComicArt Load()=>GameAssets.Load<OpeningComicArt>("UI/OpeningComic/OpeningComicArt");
    }
}
