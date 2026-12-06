using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class RangedAimIndicator2D : MonoBehaviour
    {
        private const float DashLength = .18f;
        private const float DashSpacing = .30f;
        private LineRenderer[] dashes = System.Array.Empty<LineRenderer>();

        public void Initialize(SpriteRenderer source, float range, float width, float opacity)
        {
            dashes = new LineRenderer[Mathf.CeilToInt(range / DashSpacing)];
            var color = new Color(.1f, .85f, 1f, opacity);
            for (int i = 0; i < dashes.Length; i++)
            {
                var child = new GameObject("Cyan aim dash " + i);
                child.transform.SetParent(transform, false);
                var line = child.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.startWidth = line.endWidth = width;
                line.startColor = line.endColor = color;
                line.sharedMaterial = source.sharedMaterial;
                line.sortingLayerID = source.sortingLayerID;
                line.enabled = false;
                dashes[i] = line;
            }
        }

        public void Show(Vector2 origin, Vector2 direction, float range, int sortingOrder)
        {
            if (!isActiveAndEnabled) return;
            direction = direction.normalized;
            EnemyProjectile2D.TraceAcid(transform, origin, direction, range, null, out float distance, out _);
            for (int i = 0; i < dashes.Length; i++)
            {
                var line = dashes[i];
                float from = i * DashSpacing;
                line.enabled = from < distance;
                if (!line.enabled) continue;
                line.sortingOrder = sortingOrder;
                line.SetPosition(0, origin + direction * from);
                line.SetPosition(1, origin + direction * Mathf.Min(distance, from + DashLength));
            }
        }

        public void Hide()
        {
            foreach (var line in dashes)
                if (line != null) line.enabled = false;
        }

        private void OnDisable() => Hide();
    }
}
