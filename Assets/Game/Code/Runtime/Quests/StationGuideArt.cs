using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class StationGuideArt : ScriptableObject
    {
        // Recycling, tree, crafting; down/up/right for each. Left mirrors right.
        public Sprite[] standing = new Sprite[9];
    }
}
