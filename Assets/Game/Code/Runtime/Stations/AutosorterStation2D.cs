using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Visual platform/machine only. Châu owns construction in Quest 6;
    // Auto Sort is operated from the recycling menu, never this platform.
    [DisallowMultipleComponent]
    public sealed class AutosorterStation2D : MonoBehaviour
    {
        public SpriteRenderer artwork;
        // Retained for authored prefab/editor compatibility; no E interaction uses it.
        [Min(.5f)] public float interactionRadius=1.25f;
        private PrototypeRunState state;
        private AutosorterArt art;
        public static bool AnyOpen=>false;
        public bool HasInteractionPriority=>false;
        public Vector2 InteractionPoint=>(Vector2)transform.position+Vector2.down*.28f;
        private void Awake()
        {
            state=PrototypeRunState.GetOrCreate();art=AutosorterArt.Load();
            if(artwork==null)artwork=GetComponentInChildren<SpriteRenderer>();
            RefreshArt();
        }
        private void Update()=>RefreshArt();
        private void RefreshArt()
        {
            if(state==null)state=PrototypeRunState.GetOrCreate();
            if(art==null)art=AutosorterArt.Load();
            if(artwork!=null&&art!=null)artwork.sprite=art.State(state.AutosorterBuilt);
        }
    }
}
