using UnityEngine;

namespace RecycleKnight.Prototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CleanupProgress2D))]
    public sealed class CleanupLocator2D : MonoBehaviour
    {
        [SerializeField, Min(1)] private int activationThreshold = 2;
        [SerializeField, Min(0f), Tooltip("Distance from the player in pixels at 720p.")]
        private float arrowDistance = 56f;
        [SerializeField, Min(.1f)] private float arrowScale = 1f;

        private CleanupProgress2D progress;
        private WasteItem2D lockedTarget;
        private bool canShow;
        private bool needsRefresh;
        private int wasteRevision;
        private int previousThreshold;
        private float arrowAngle;

        private void Awake() => progress = GetComponent<CleanupProgress2D>();

        private void OnEnable()
        {
            if (progress != null) progress.Changed += MarkDirty;
            needsRefresh = true;
        }

        private void OnDisable()
        {
            if (progress != null) progress.Changed -= MarkDirty;
            lockedTarget = null;
            canShow = false;
            arrowAngle = 0f;
        }

        private void MarkDirty() => needsRefresh = true;

        private void RefreshTarget()
        {
            int threshold = Mathf.Max(1, activationThreshold);
            if (!needsRefresh && wasteRevision == SceneActors.WasteRevision && previousThreshold == threshold) return;
            needsRefresh = false;
            wasteRevision = SceneActors.WasteRevision;
            previousThreshold = threshold;
            var scene = gameObject.scene;
            canShow = false;
            if (scene.name != "PrototypeMap" && scene.name != "PrototypeMap2" &&
                scene.name != "ProceduralCleanupPreview" && scene.name != "ProceduralMap2Preview")
            {
                lockedTarget = null;
                return;
            }

            if (lockedTarget == null || !lockedTarget.isActiveAndEnabled ||
                lockedTarget.gameObject.scene != scene || !progress.IsUncollected(lockedTarget))
                lockedTarget = null;

            int remaining = 0;
            WasteItem2D nearest = null;
            float nearestDistance = float.PositiveInfinity;
            var position = (Vector2)transform.position;
            foreach (var item in SceneActors.Waste)
            {
                if (item == null || item.gameObject.scene != scene || !item.isActiveAndEnabled ||
                    !progress.IsUncollected(item)) continue;
                if (++remaining > threshold) return;
                if (lockedTarget != null) continue;
                float distance = ((Vector2)item.transform.position - position).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearestDistance = distance;
                nearest = item;
            }
            if (lockedTarget == null) lockedTarget = nearest;
            canShow = lockedTarget != null;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || GameFlowUI.IsBlockingGameplay || MapOneTutorial2D.IsRunning) return;
            RefreshTarget();
            var camera = Camera.main;
            if (canShow && lockedTarget != null && camera != null)
                QuestNavigation.DrawDirectionalArrow(camera, transform.position, lockedTarget.transform.position,
                    arrowDistance, arrowScale, ref arrowAngle);
        }
    }
}
