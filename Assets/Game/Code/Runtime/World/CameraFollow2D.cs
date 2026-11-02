using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0f)] private float smoothTime = 0.12f;
        private Vector3 velocity;
        public Transform Target=>target;
        [SerializeField] private bool clampToBounds;
        [SerializeField] private Rect mapBounds;

        public void SetMapBounds(Rect bounds) { mapBounds = bounds; clampToBounds = true; }

        public Vector3 Constrain(Vector3 position)
        {
            var camera = GetComponent<Camera>();
            if (!clampToBounds || camera == null || !camera.orthographic) return position;
            var halfY = camera.orthographicSize;
            var halfX = halfY * camera.aspect;
            position.x = mapBounds.width <= halfX * 2f ? mapBounds.center.x :
                Mathf.Clamp(position.x, mapBounds.xMin + halfX, mapBounds.xMax - halfX);
            position.y = mapBounds.height <= halfY * 2f ? mapBounds.center.y :
                Mathf.Clamp(position.y, mapBounds.yMin + halfY, mapBounds.yMax - halfY);
            return position;
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            SnapToTarget();
        }

        private void Start() => SnapToTarget();

        private void SnapToTarget()
        {
            velocity = Vector3.zero;
            if (target != null)
                transform.position = Constrain(new Vector3(target.position.x, target.position.y, transform.position.z));
        }

        private void LateUpdate()
        {
            if (target == null) return;
            var destination = Constrain(new Vector3(target.position.x, target.position.y, transform.position.z));
            transform.position = Constrain(smoothTime <= 0f ? destination :
                Vector3.SmoothDamp(transform.position, destination, ref velocity, smoothTime));
        }
    }
}
