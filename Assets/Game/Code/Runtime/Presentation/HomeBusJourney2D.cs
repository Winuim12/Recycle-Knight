using System;
using System.Collections;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Forced outbound home travel. Existing destination guards/seeds remain owned by HomeBusStop2D.
    public sealed class HomeBusJourney2D : MonoBehaviour
    {
        private static HomeBusJourney2D active;
        public static bool IsActive=>active!=null;
        public Transform busRoot;
        public Vector2 roadBottom,roadTop;
        [Min(.1f)]public float arrivalDuration=2.5f,departureDuration=3.8f;
        private Renderer[] busRenderers;
        private bool[] busVisible;
        private Collider2D[] busColliders;
        private Vector3 parkedPosition;
        private PlayerMovement2D player;
        private Rigidbody2D body;
        private PlayerAttack2D attack;
        private PlayerEquipmentVisual2D equipment;
        private Renderer[] playerRenderers;
        private bool[] playerVisible;
        private bool movementEnabled,actionLocked,bodySimulated,attackEnabled,equipmentEnabled;
        private Vector3 playerStart;
        private CameraFollow2D cameraFollow;
        private Transform cameraTarget;
        private GameObject cameraAnchor;
        private Action<bool> completed;
        private bool running,handedOff;
        private string caption;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>active=null;
        private void Awake()
        {
            if(busRoot==null)return;
            parkedPosition=busRoot.position;
            busRenderers=busRoot.GetComponentsInChildren<Renderer>(true);
            busVisible=new bool[busRenderers.Length];
            for(int i=0;i<busRenderers.Length;i++)busVisible[i]=busRenderers[i].enabled;
            busColliders=busRoot.GetComponentsInChildren<Collider2D>(true);
            // Stop is callable without an already parked vehicle. No invisible solid bus is left behind.
            ShowBus(false);foreach(var collider in busColliders)collider.enabled=false;
        }
        private void ShowBus(bool show)
        {
            if(busRenderers==null)return;
            for(int i=0;i<busRenderers.Length;i++)if(busRenderers[i]!=null)busRenderers[i].enabled=show&&busVisible[i];
        }
        public bool Begin(PlayerMovement2D passenger,string destination,Action<bool> onComplete)
        {
            if(running||IsActive||busRoot==null||passenger==null||TravelTransitionUI.IsLoading)return false;
            player=passenger;completed=onComplete;running=true;handedOff=false;active=this;
            movementEnabled=player.enabled;actionLocked=player.ActionLocked;playerStart=player.transform.position;
            body=player.GetComponent<Rigidbody2D>();bodySimulated=body!=null&&body.simulated;
            attack=player.GetComponent<PlayerAttack2D>();attackEnabled=attack!=null&&attack.enabled;
            equipment=player.GetComponent<PlayerEquipmentVisual2D>();equipmentEnabled=equipment!=null&&equipment.enabled;
            playerRenderers=player.GetComponentsInChildren<Renderer>(true);playerVisible=new bool[playerRenderers.Length];
            for(int i=0;i<playerRenderers.Length;i++)playerVisible[i]=playerRenderers[i].enabled;
            player.ActionLocked=true;player.enabled=false;
            if(body!=null){body.linearVelocity=Vector2.zero;body.simulated=false;}
            if(attack!=null)attack.enabled=false;
            PlayerInventoryUI.SuppressForFrame();
            cameraFollow=Camera.main!=null?Camera.main.GetComponent<CameraFollow2D>():null;
            if(cameraFollow!=null)
            {
                cameraTarget=cameraFollow.Target;cameraAnchor=new GameObject("Bus cinematic camera target");
                cameraAnchor.transform.position=player.transform.position;cameraFollow.SetTarget(cameraAnchor.transform);
            }
            StartCoroutine(Journey(destination));return true;
        }
        private IEnumerator Journey(string destination)
        {
            caption="Your bus is arriving…";
            var bottom=new Vector3(roadBottom.x,roadBottom.y,parkedPosition.z);
            busRoot.position=bottom;ShowBus(true);
            yield return Drive(bottom,parkedPosition,arrivalDuration,true);
            caption="Boarding…";
            player.Face(Vector2.left);player.SetCinematicVelocity(Vector2.zero);
            float wait=0;while(wait<.35f){wait+=Time.unscaledDeltaTime;yield return null;}
            Bounds bounds=new Bounds(busRoot.position,Vector3.one);
            foreach(var renderer in busRenderers)if(renderer is SpriteRenderer&&renderer.enabled){bounds=renderer.bounds;break;}
            // Northbound bus doors open to the pavement on its right side.
            float scale=Mathf.Abs(player.transform.lossyScale.y);
            var door=new Vector3(bounds.max.x+.20f*scale,bounds.center.y-.4f+.55f*scale,playerStart.z);
            yield return Walk(player.transform.position,door,Mathf.Clamp(Vector3.Distance(player.transform.position,door)/3f,.4f,1.6f),false);
            var seat=new Vector3(bounds.center.x,bounds.center.y+.55f*scale,playerStart.z);
            yield return Walk(door,seat,.55f,true);
            player.SetCinematicVelocity(Vector2.zero);
            if(equipment!=null)equipment.enabled=false;
            foreach(var renderer in playerRenderers)if(renderer!=null)renderer.enabled=false;
            caption="Next stop: "+(destination=="PrototypeMap"?"Polluted Park":destination=="PrototypeMap2"?"Toxic Wetland":"Landfill");
            var top=new Vector3(roadTop.x,roadTop.y,parkedPosition.z);
            yield return Drive(parkedPosition,top,departureDuration,false);
            handedOff=TravelTransitionUI.Begin(destination);
            if(!handedOff)
            {
                RestorePlayer();ShowBus(false);busRoot.position=parkedPosition;
                GameFeedback.Notify("The trip could not start. Please choose your destination again.");
            }
            Finish();
        }
        private IEnumerator Drive(Vector3 from,Vector3 to,float duration,bool arriving)
        {
            float elapsed=0;
            while(elapsed<duration)
            {
                elapsed+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(elapsed/duration);
                float blend=arriving?1-Mathf.Pow(1-t,2):t*t;
                busRoot.position=Vector3.Lerp(from,to,blend);
                if(!arriving&&player!=null)player.transform.position=busRoot.position+Vector3.up;
                if(cameraAnchor!=null)cameraAnchor.transform.position=busRoot.position+Vector3.up*1.5f;
                yield return null;
            }
            busRoot.position=to;
        }
        private IEnumerator Walk(Vector3 from,Vector3 to,float duration,bool hop)
        {
            float elapsed=0;Vector2 velocity=(to-from)/duration;
            player.SetCinematicVelocity(velocity);
            while(elapsed<duration)
            {
                elapsed+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(elapsed/duration);
                var position=Vector3.Lerp(from,to,t);if(hop)position.y+=Mathf.Sin(t*Mathf.PI)*.32f;
                player.transform.position=position;
                if(cameraAnchor!=null)cameraAnchor.transform.position=Vector3.Lerp(position,busRoot.position+Vector3.up*1.5f,.35f);
                yield return null;
            }
            player.transform.position=to;player.SetCinematicVelocity(Vector2.zero);
        }
        private void RestorePlayer()
        {
            if(player==null)return;
            player.transform.position=playerStart;player.SetCinematicVelocity(Vector2.zero);
            player.ActionLocked=actionLocked;player.enabled=movementEnabled;
            if(body!=null){body.position=playerStart;body.simulated=bodySimulated;body.linearVelocity=Vector2.zero;}
            if(attack!=null)attack.enabled=attackEnabled;
            if(equipment!=null)equipment.enabled=equipmentEnabled;
            for(int i=0;i<playerRenderers.Length;i++)if(playerRenderers[i]!=null)playerRenderers[i].enabled=playerVisible[i];
        }
        private void Finish()
        {
            if(cameraFollow!=null&&cameraTarget!=null)cameraFollow.SetTarget(cameraTarget);
            if(cameraAnchor!=null)Destroy(cameraAnchor);
            if(active==this)active=null;running=false;
            var callback=completed;completed=null;callback?.Invoke(handedOff);
        }
        private void OnDisable()
        {
            if(!running)return;
            StopAllCoroutines();
            if(!handedOff)
            {
                RestorePlayer();ShowBus(false);
                if(busRoot!=null)busRoot.position=parkedPosition;
            }
            Finish();
        }
        private void OnGUI()
        {
            if(!running||TravelTransitionUI.IsLoading)return;
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try
            {
                GUI.depth=-80;float scale=Mathf.Max(.01f,Mathf.Min(Screen.width/960f,Screen.height/540f));
                GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
                float width=Screen.width/scale,height=Screen.height/scale;
                var area=new Rect(width*.5f-220,height-72,440,52);PixelUITheme.Panel(area);
                GameLocalization.Label(new Rect(area.x+10,area.y+7,420,38),caption,PixelUITheme.Label(20,true,TextAnchor.MiddleCenter));
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }
    }
}
