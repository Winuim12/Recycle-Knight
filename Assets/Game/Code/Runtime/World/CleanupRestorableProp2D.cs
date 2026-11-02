using UnityEngine;
namespace RecycleKnight.Prototype
{
    public sealed class CleanupRestorableProp2D : MonoBehaviour
    {
        public int kind;
        private SpriteRenderer dirty, clean;
        private void Awake()
        {
            var art = CleanupArt.Load();
            float height = new[] { 2.3f, 0.7f, 0.8f, 0.6f }[kind];
            dirty = GetComponent<SpriteRenderer>(); dirty.sprite = art.Cell(art.props, 4, 2, kind, 0, height, true); dirty.sharedMaterial = art.material;
            dirty.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100);
            var host = new GameObject("Restored variant"); host.transform.SetParent(transform, false);
            clean = host.AddComponent<SpriteRenderer>(); clean.sprite = art.Cell(art.props, 4, 2, kind, 1, height, true); clean.sharedMaterial = art.material;
            clean.sortingOrder = dirty.sortingOrder + 1; clean.color = new Color(1, 1, 1, 0);
            ObstacleOcclusion2D.Ensure(gameObject);
        }
        public void SetRestoration(float value)
        {
            dirty.color = new Color(1, 1, 1, 1 - value); clean.color = new Color(1, 1, 1, value);
        }
    }
}
