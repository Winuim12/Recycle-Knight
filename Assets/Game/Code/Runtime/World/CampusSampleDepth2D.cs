using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Compare feet/base positions instead of sprite centres in modular home and review scenes.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CampusSampleDepth2D : MonoBehaviour
    {
        public float feetOffset;
        private SpriteRenderer visual;
        private void Awake() => visual = GetComponent<SpriteRenderer>();
        private void LateUpdate()
        {
            if (visual == null) visual = GetComponent<SpriteRenderer>();
            visual.sortingOrder = Mathf.RoundToInt(-(transform.position.y + feetOffset) * 100f);
        }
    }
}
