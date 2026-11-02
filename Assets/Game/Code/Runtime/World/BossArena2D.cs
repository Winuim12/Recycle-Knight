using UnityEngine;
using UnityEngine.Tilemaps;

namespace RecycleKnight.Prototype
{
    public sealed class BossArena2D : MonoBehaviour
    {
        public Rect bounds=new Rect(-12,-12,24,24);
        public Tilemap pollution;
        public TargetHealth2D boss;
        [Header("Combat camera")]
        public Transform cameraTarget;
        [Min(1f)] public float cameraHalfHeight=6f;
        [Min(0f)] public float cameraSmoothTime=0.12f;
        private Vector3 cameraVelocity;
        private bool cameraPositioned;
        public float Displayed {get;private set;}
        public Rect Bounds=>bounds;
        private float goal;
        public void SetRestoration(float value)=>goal=Mathf.Max(goal,Mathf.Clamp01(value));
        private void Update()
        {
            if(boss!=null)SetRestoration(1f-boss.CurrentHealth/(float)boss.MaximumHealth);
            if(!GameFlowUI.IsBlockingGameplay||goal>=1f)Displayed=Mathf.MoveTowards(Displayed,goal,(goal>=1?Time.unscaledDeltaTime:Time.deltaTime)*0.5f);
            if(pollution!=null)pollution.color=new Color(1,1,1,1-Displayed);
        }
        private void LateUpdate()
        {
            var camera=Camera.main;
            if(camera!=null)
            {
                // Reserve the existing 316-reference-pixel player HUD; the combat floor must never sit under it.
                float guiScale=Mathf.Min(Screen.width/960f,Screen.height/540f);
                float sidebar=Mathf.Clamp(328f*guiScale/Mathf.Max(1,Screen.width),0.2f,0.46f);
                camera.rect=new Rect(sidebar,0,1-sidebar,1);
                // Keep a usable horizontal view on narrow windows without returning to full-arena framing.
                camera.orthographicSize=Mathf.Max(cameraHalfHeight,4.5f/Mathf.Max(.1f,camera.aspect));
                if(cameraTarget==null)
                {
                    var player=SceneReferences.Find<PlayerHealth2D>();
                    if(player!=null)cameraTarget=player.transform;
                }
                var desired=cameraTarget!=null?cameraTarget.position:(Vector3)bounds.center;
                desired.z=camera.transform.position.z;
                desired=Constrain(desired,camera);
                if(cameraPositioned&&Time.deltaTime<=0f)return;
                camera.transform.position=!cameraPositioned||cameraSmoothTime<=0f?desired:
                    Constrain(Vector3.SmoothDamp(camera.transform.position,desired,ref cameraVelocity,cameraSmoothTime),camera);
                cameraPositioned=true;
            }
        }
        private Vector3 Constrain(Vector3 position,Camera camera)
        {
            float halfY=camera.orthographicSize,halfX=halfY*camera.aspect;
            position.x=bounds.width<=halfX*2f?bounds.center.x:Mathf.Clamp(position.x,bounds.xMin+halfX,bounds.xMax-halfX);
            position.y=bounds.height<=halfY*2f?bounds.center.y:Mathf.Clamp(position.y,bounds.yMin+halfY,bounds.yMax-halfY);
            return position;
        }
    }
}
