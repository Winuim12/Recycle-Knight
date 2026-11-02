using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class MagicalTreeArt : ScriptableObject
    {
        public Texture2D trees, items;
        public Material material;
        public Sprite polluted, restored;
        public static MagicalTreeArt Load() => GameAssets.Load<MagicalTreeArt>("MagicalTreeArt");
        public Sprite Tree(bool clean)
        {
            var cached = clean ? restored : polluted;
            if (cached != null || trees == null) return cached;
            int width = trees.width / 2;
            cached = Sprite.Create(trees, new Rect(clean ? width : 0, 0, width, trees.height),
                new Vector2(.5f, .035f), trees.height / 7.5f, 0, SpriteMeshType.FullRect);
            cached.name = clean ? "Magical tree restored" : "Magical tree polluted";
            if (clean) restored = cached; else polluted = cached;
            return cached;
        }
        public void DrawItem(Rect area, bool apple)
        {
            if (items == null) return;
            // Transparent inventory sheet: crop the generous margins for readable icons.
            var uv = new Rect(apple ? .61f : .13f, .19f, .25f, .58f);
            RecyclingStationArt.Draw(area, items, uv);
        }
    }
}
