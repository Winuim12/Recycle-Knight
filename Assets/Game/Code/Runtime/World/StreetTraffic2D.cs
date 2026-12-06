using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Ambient traffic only: triggers and bounded positional nudges; no health/damage/economy calls.
    public sealed class StreetTraffic2D : MonoBehaviour
    {
        [System.Serializable]public sealed class Lane
        {
            public string label;
            public Vector2 from,to;
            public float Length=>Vector2.Distance(from,to);
            public Vector2 Direction=>(to-from).normalized;
            public Vector2 At(float distance)=>Vector2.Lerp(from,to,distance/Mathf.Max(.01f,Length));
        }
        public StreetTrafficRider2D[] prefabs;
        public Lane[] lanes;
        [Min(1)]public int maximumRiders=8;
        [Min(.5f)]public float spawnInterval=3.5f;
        [Min(.5f)]public float minimumGap=2.4f;
        [Min(0)]public float nudgeDistance=.22f;
        [Range(1f,1.5f)]public float riderHeightRelativeToPlayer=StreetTrafficSizing.DefaultHeightRatio;
        private readonly List<StreetTrafficRider2D> riders=new List<StreetTrafficRider2D>();
        private readonly RaycastHit2D[] hits=new RaycastHit2D[24];
        private HomeBusStop2D busStop;
        private PlayerMovement2D playerReference;
        private float spawnTime,nextNudge;
        private StreetTrafficSchedule schedule;
        private void Start()
        {
            busStop=SceneReferences.Find<HomeBusStop2D>();
            playerReference=SceneReferences.Find<PlayerMovement2D>();
            if(lanes==null||prefabs==null||prefabs.Length==0)return;
            EnsureSchedule();
            for(int i=0;i<lanes.Length;i++)Spawn(i,(i%3)*.18f+.12f);
        }
        private void EnsureSchedule()
        {
            if(schedule!=null&&schedule.LaneCount==lanes.Length&&schedule.VehicleCount==prefabs.Length)return;
            int taxi=System.Array.FindIndex(prefabs,prefab=>prefab!=null&&prefab.kind==3);
            schedule=new StreetTrafficSchedule(lanes.Length,prefabs.Length,taxi);
        }
        private bool Spawn(int lane,float fraction=0)
        {
            if(riders.Count>=maximumRiders||lanes[lane].Length<1)return false;
            EnsureSchedule();
            var prefab=prefabs[schedule.VehicleFor(lane)];if(prefab==null)return false;
            var rider=Instantiate(prefab,transform);rider.name=prefab.name+" - "+lanes[lane].label;
            StreetTrafficSizing.Apply(rider,playerReference,riderHeightRelativeToPlayer);
            rider.Place(lane,lanes[lane].Length*fraction,lanes[lane].At(lanes[lane].Length*fraction),lanes[lane].Direction);
            riders.Add(rider);schedule.Commit(lane);return true;
        }
        private void FixedUpdate()
        {
            bool cinematic=QuestOneController.CinematicActive||HomeBusJourney2D.IsActive||TravelTransitionUI.IsLoading;
            for(int i=riders.Count-1;i>=0;i--)
            {if(riders[i]==null)riders.RemoveAt(i);else riders[i].SetCinematicHidden(cinematic);}
            if(cinematic||GameFlowUI.IsBlockingGameplay||Time.timeScale<=0||(busStop!=null&&busStop.IsMenuOpen)||lanes==null||lanes.Length==0)return;
            float delta=Time.fixedDeltaTime;
            for(int i=riders.Count-1;i>=0;i--)
            {
                var rider=riders[i];var lane=lanes[rider.Route];float step=rider.speed*delta;
                foreach(var other in riders)
                    if(other!=rider&&other.Route==rider.Route&&other.Distance>rider.Distance)
                        step=Mathf.Min(step,Mathf.Max(0,other.Distance-rider.Distance-minimumGap));
                if(step<=0)continue;
                TryNudge(rider,lane.Direction,step);
                float distance=rider.Distance+step;
                if(distance>=lane.Length){riders.RemoveAt(i);Destroy(rider.gameObject);continue;}
                rider.Advance(step,lane.At(distance));
            }
            spawnTime+=delta;
            if(spawnTime<spawnInterval||prefabs==null||prefabs.Length==0)return;
            spawnTime=0;
            EnsureSchedule();
            for(int attempt=0;attempt<lanes.Length;attempt++)
            {
                int lane=schedule.LaneCandidate(attempt);bool clear=true;
                foreach(var rider in riders)if(rider.Route==lane&&rider.Distance<minimumGap*2){clear=false;break;}
                if(clear&&Spawn(lane))break;
            }
        }
        private void TryNudge(StreetTrafficRider2D rider,Vector2 travel,float distance)
        {
            if(Time.time<nextNudge||nudgeDistance<=0)return;
            var filter=ContactFilter2D.noFilter;filter.useTriggers=false;
            int count=rider.Footprint.Cast(travel,filter,hits,distance+.03f);
            PlayerMovement2D player=null;
            for(int i=0;i<count;i++)if(hits[i].collider!=null)
            {player=hits[i].collider.GetComponentInParent<PlayerMovement2D>();if(player!=null)break;}
            if(player==null||!player.enabled||player.ActionLocked)return;
            var body=player.GetComponent<Rigidbody2D>();var collider=player.GetComponent<Collider2D>();
            if(body==null||collider==null||!body.simulated)return;
            Vector2 side=new Vector2(-travel.y,travel.x);
            if(Vector2.Dot((Vector2)collider.bounds.center-(Vector2)rider.Footprint.bounds.center,side)<0)side=-side;
            float allowed=nudgeDistance;
            count=collider.Cast(side,filter,hits,nudgeDistance+.02f);
            for(int i=0;i<count;i++)
            {
                var hit=hits[i].collider;
                if(hit==null||hit.transform.IsChildOf(player.transform)||hit.isTrigger)continue;
                allowed=Mathf.Min(allowed,Mathf.Max(0,hits[i].distance-.02f));
            }
            if(allowed>.005f)
            {
                var next=body.position+side*allowed;
                var bounds=CampusMap2D.WorldBounds;
                next.x=Mathf.Clamp(next.x,bounds.xMin+.4f,bounds.xMax-.4f);
                next.y=Mathf.Clamp(next.y,bounds.yMin+.4f,bounds.yMax-.4f);
                body.position=next;
            }
            // Shared cooldown prevents a passing group repeatedly shoving the player.
            nextNudge=Time.time+.65f;
        }
    }
}
