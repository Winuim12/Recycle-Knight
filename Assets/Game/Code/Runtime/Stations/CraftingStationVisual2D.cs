using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Scenery only: no crafting, resource consumption or player interaction.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class CraftingStationVisual2D : MonoBehaviour
    {
        public SpriteRenderer artwork;
        public Sprite openSprite;
        public Sprite closedSprite;
        public BoxCollider2D tableFootprint;
        public BoxCollider2D furnaceFootprint;
        public bool fitCollisionToArtwork = true;
        public bool animate = true;
        [Min(.1f)] public float openDuration = 3f;
        [Min(.1f)] public float closedDuration = .8f;
        [Tooltip("Normalized sprite rectangle describing the physical table base, excluding elevated artwork.")]
        public Rect tableRegion = new Rect(.04f, .025f, .85f, .165f);
        public Rect furnaceRegion = new Rect(.20f, .19f, .54f, .20f);
        private float elapsed;
        private Matrix4x4 lastMatrix;
        private Bounds lastBounds;
        private bool fitted;

        private void OnEnable() { elapsed = 0; fitted = false; RefreshFootprints(); }
        private void OnValidate() { fitted = false; }
        private void Update()
        {
            if (Application.isPlaying && artwork != null && openSprite != null && closedSprite != null)
            {
                if (animate) elapsed += Time.deltaTime;
                float cycle = Mathf.Max(.1f, openDuration) + Mathf.Max(.1f, closedDuration);
                artwork.sprite = !animate || elapsed % cycle < Mathf.Max(.1f, openDuration) ? openSprite : closedSprite;
            }
            if (fitCollisionToArtwork) RefreshFootprints();
        }

        [ContextMenu("Fit Collision To Current Artwork")]
        public void RefreshFootprints()
        {
            if (artwork == null || artwork.sprite == null) return;
            var bounds = (openSprite != null ? openSprite : artwork.sprite).bounds;
            var matrix = transform.worldToLocalMatrix * artwork.transform.localToWorldMatrix;
            if (fitted && matrix == lastMatrix && bounds == lastBounds) return;
            Fit(tableFootprint, tableRegion, bounds, matrix);
            Fit(furnaceFootprint, furnaceRegion, bounds, matrix);
            if (tableFootprint != null)
            {
                var prop = GetComponent<CampusProp2D>();
                if (prop != null)
                {
                    var front = tableFootprint.transform.TransformPoint(tableFootprint.offset - new Vector2(0, tableFootprint.size.y * .5f));
                    prop.baseOffset = front.y - transform.position.y + .05f;
                    prop.UpdateDepth();
                }
            }
            lastMatrix = matrix; lastBounds = bounds; fitted = true;
        }

        private void Fit(BoxCollider2D collider, Rect region, Bounds bounds, Matrix4x4 rootMatrix)
        {
            if (collider == null) return;
            var matrix = collider.transform.worldToLocalMatrix * transform.localToWorldMatrix * rootMatrix;
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < 4; i++)
            {
                float u = (i & 1) == 0 ? region.xMin : region.xMax;
                float v = (i & 2) == 0 ? region.yMin : region.yMax;
                var p = new Vector3(bounds.min.x + bounds.size.x * u, bounds.min.y + bounds.size.y * v, 0);
                if (artwork.flipX) p.x = -p.x;
                if (artwork.flipY) p.y = -p.y;
                var point = (Vector2)matrix.MultiplyPoint3x4(p);
                min = Vector2.Min(min, point); max = Vector2.Max(max, point);
            }
            collider.offset = (min + max) * .5f;
            collider.size = max - min;
        }
    }
}
