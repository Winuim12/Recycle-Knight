using UnityEngine;

namespace RecycleKnight.Prototype
{
    public enum WasteCategory { Other, Recyclable, Organic, Hazardous }

    [RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
    public sealed class WasteItem2D : MonoBehaviour
    {
        [SerializeField] private string itemId;
        [SerializeField] private string displayName;
        [SerializeField] private WasteCategory category;

        public string ItemId => itemId;
        public string DisplayName => displayName;
        public WasteCategory Category => category;
        private void OnEnable()=>SceneActors.Register(this);
        private void OnDisable()=>SceneActors.Remove(this);

        public void Configure(string id, string name, WasteCategory wasteCategory)
        {
            itemId = id;
            displayName = name;
            category = wasteCategory;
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
