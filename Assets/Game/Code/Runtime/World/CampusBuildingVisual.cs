using UnityEngine;
using UnityEngine.Rendering;

namespace RecycleKnight.Prototype
{
    [ExecuteAlways]
    [RequireComponent(typeof(SortingGroup))]
    public sealed class CampusBuildingVisual : MonoBehaviour
    {
        public string[] buildingCodes;
        public Rect[] localFootprints;
        public float projectedHeight = 3f;
        private SortingGroup group;
        private void OnEnable() { UpdateDepth(); if(Application.isPlaying)ObstacleOcclusion2D.Ensure(gameObject); }
        private void LateUpdate() => UpdateDepth();
        public void UpdateDepth()
        {
            if (group == null) group = GetComponent<SortingGroup>();
            group.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
        }
    }
}
