using UnityEngine;

namespace RecycleKnight.Prototype
{
    public enum WasteCategory { Other, Recyclable, Organic, Hazardous }

    // Zero is deliberately reserved for older saves with no recorded atlas row.
    public enum WasteSpriteVariant { Unspecified = 0, TopRow = 1, BottomRow = 2 }

    [RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
    public sealed class WasteItem2D : MonoBehaviour
    {
        [SerializeField] private string itemId;
        [SerializeField] private string displayName;
        [SerializeField] private WasteCategory category;
        [SerializeField] private WasteSpriteVariant spriteVariant;

        public string ItemId => itemId;
        public string DisplayName => displayName;
        public WasteCategory Category => category;
        public WasteSpriteVariant SpriteVariant => spriteVariant;
        private void OnEnable()=>SceneActors.Register(this);
        private void OnDisable()=>SceneActors.Remove(this);

        public void Configure(string id, string name, WasteCategory wasteCategory,
            WasteSpriteVariant variant = WasteSpriteVariant.Unspecified)
        {
            itemId = id;
            displayName = name;
            category = wasteCategory;
            spriteVariant = variant;
        }

        public bool IsClaimed { get; private set; }
        public bool TryClaim()
        {
            if (IsClaimed || !isActiveAndEnabled) return false;
            IsClaimed = true;
            return true;
        }
        public void Release() => IsClaimed = false;
    }
}
