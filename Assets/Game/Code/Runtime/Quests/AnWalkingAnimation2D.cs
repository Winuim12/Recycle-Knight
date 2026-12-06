using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Animation follows actual guide movement; later quests retain ownership of paths/destinations.
    [DefaultExecutionOrder(90)]
    public sealed class AnWalkingAnimation2D : MonoBehaviour
    {
        private StationGuideNPC2D guide;private QuestOneArt art;
        private Vector3 previous,originalScale;private float clock,scale;private bool initialized;
        private void Start()
        {
            guide=GetComponent<StationGuideNPC2D>();art=QuestOneArt.Load();previous=transform.position;
            if(guide==null||guide.artwork==null||guide.artwork.sprite==null||art==null||art.anWalk[0]==null){enabled=false;return;}
            originalScale=guide.artwork.transform.localScale;
            initialized=true;
            scale=guide.artwork.sprite.bounds.size.y*Mathf.Abs(originalScale.y)/Mathf.Max(.001f,art.anWalk[0].bounds.size.y);
        }
        private void LateUpdate()
        {
            if(guide==null||art==null||guide.artwork==null)return;
            Vector2 delta=transform.position-previous;previous=transform.position;
            bool walking=delta.sqrMagnitude>.000001f&&delta.sqrMagnitude<1&&!GameFlowUI.IsApplicationMenuOpen;
            if(walking)
            {
                clock+=Time.deltaTime;var facing=StudentAnimationFrames.ResolveFacing(delta);
                guide.walkingPose=art.Walk(facing,(int)(clock*7)%6);guide.SetFacing(facing);
                guide.artwork.transform.localScale=Vector3.one*scale;
            }
            else{guide.walkingPose=null;guide.artwork.transform.localScale=originalScale;guide.SetFacing(guide.facing);}
        }
        private void OnDisable(){if(guide!=null){guide.walkingPose=null;if(initialized&&guide.artwork!=null)guide.artwork.transform.localScale=originalScale;}}
    }
}
