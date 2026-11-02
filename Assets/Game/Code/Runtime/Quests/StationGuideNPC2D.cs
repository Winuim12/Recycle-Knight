using UnityEngine;
using UnityEngine.Rendering;

namespace RecycleKnight.Prototype
{
    // Visual station guide only. Dialogue and missions will be designed separately.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(SortingGroup))]
    public sealed class StationGuideNPC2D : MonoBehaviour
    {
        public enum GuideRole { Recycling, Tree, Crafting }
        public GuideRole role;
        public SpriteRenderer artwork;
        public Sprite down, up, right;
        public StudentFacing facing=StudentFacing.Down;
        [System.NonSerialized] public Sprite walkingPose;
        private void OnEnable()
        {
            if(Application.isPlaying)SceneActors.Register(this);
            ApplyPose();
            // This stationary guide has a solid footprint, so support conditional scenery fade.
            if(Application.isPlaying)ObstacleOcclusion2D.Ensure(gameObject);
        }
        private void OnValidate()=>ApplyPose();
        private void OnDisable(){if(Application.isPlaying)SceneActors.Remove(this);}
        private void LateUpdate()=>ApplyPose();
        public void SetFacing(StudentFacing direction){facing=direction;ApplyPose();}
        private void ApplyPose()
        {
            var group=GetComponent<SortingGroup>();
            if(group!=null)group.sortingOrder=Mathf.RoundToInt(-(transform.position.y+.08f)*100f);
            if(artwork==null)return;
            artwork.sprite=walkingPose!=null?walkingPose:facing==StudentFacing.Up?up:
                facing==StudentFacing.Right||facing==StudentFacing.Left?right:down;
            artwork.flipX=facing==StudentFacing.Left;
        }
    }
}
