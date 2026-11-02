using UnityEngine;
using UnityEngine.Rendering;

namespace RecycleKnight.Prototype
{
    [ExecuteAlways, RequireComponent(typeof(SortingGroup))]
    public sealed class CampusProp2D : MonoBehaviour
    {
        public string kind;
        public float baseOffset;
        public void UpdateDepth()=>GetComponent<SortingGroup>().sortingOrder=Mathf.RoundToInt(-(transform.position.y+baseOffset)*100f);
        private void OnEnable(){UpdateDepth();if(Application.isPlaying)ObstacleOcclusion2D.Ensure(gameObject);}
        private void LateUpdate()=>UpdateDepth();
    }
}
