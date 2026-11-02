using UnityEngine;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(95),DisallowMultipleComponent]
    public sealed class ChauQuestAnimation2D : MonoBehaviour
    {
        private StationGuideNPC2D guide;private ChauQuestArt art;
        private Vector3 previous,originalScale;private float scale,clock;
        private bool building;
        public bool Building
        {
            get=>building;
            set{if(value&&!building)clock=0;building=value;}
        }
        public StudentFacing BuildFacing {get;set;}
        private void Awake()
        {
            guide=GetComponent<StationGuideNPC2D>();art=ChauQuestArt.Load();previous=transform.position;
            originalScale=guide!=null&&guide.artwork!=null?guide.artwork.transform.localScale:Vector3.one;
            if(guide==null||guide.artwork==null||guide.down==null||art==null||art.Pose(false,StudentFacing.Down,0)==null){enabled=false;return;}
            scale=guide.down.bounds.size.y*Mathf.Abs(originalScale.y)/Mathf.Max(.001f,art.walk[0].bounds.size.y);
        }
        private void LateUpdate()
        {
            if(guide==null||guide.artwork==null||art==null)return;
            Vector2 delta=transform.position-previous;previous=transform.position;
            bool moving=delta.sqrMagnitude>.000001f&&delta.sqrMagnitude<1;
            if(!GameFlowUI.IsBlockingGameplay)clock+=Time.deltaTime;
            if(Building||moving)
            {
                var direction=Building?BuildFacing:StudentAnimationFrames.ResolveFacing(delta);
                guide.walkingPose=art.Pose(Building,direction,(int)(clock*(Building?7:9))%6);
                guide.artwork.transform.localScale=Vector3.one*scale;guide.SetFacing(direction);
            }
            else RestoreStanding();
        }
        private void RestoreStanding()
        {
            if(guide==null)return;guide.walkingPose=null;
            if(guide.artwork!=null)guide.artwork.transform.localScale=originalScale;
            guide.SetFacing(guide.facing);
        }
        private void OnDisable(){Building=false;RestoreStanding();}
    }
}
