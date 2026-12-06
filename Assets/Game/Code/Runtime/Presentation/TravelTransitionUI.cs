using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-1200)]
    public sealed class TravelTransitionUI : MonoBehaviour
    {
        private static TravelTransitionUI instance;
        public static bool IsLoading=>instance!=null&&instance.loading;
        private bool loading,returning;
        private string destination;
        private int startRow,endRow;
        private float started,progress,exit;
        private Texture2D scenery,bus;
        private AsyncOperation pending;
        private Rect busUV=new Rect(0,0,1,1);
        private const float MinimumJourney=3.2f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>instance=null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {if(instance==null)new GameObject("Bus Travel Transition").AddComponent<TravelTransitionUI>();}
        private void Awake()
        {
            if(instance!=null&&instance!=this){Destroy(gameObject);return;}
            instance=this;DontDestroyOnLoad(gameObject);
            scenery=GameAssets.Load<Texture2D>("UI/TitleTravel/Travel-Scenery-v1");
            bus=GameAssets.Load<Texture2D>("UI/TitleTravel/Bus-Side-v1");
            // Ignore generous transparent bus-canvas margins when drawing its aspect ratio.
            if(bus!=null&&bus.isReadable)
            {
                var data=bus.GetPixels32();int minX=bus.width,minY=bus.height,maxX=0,maxY=0;
                for(int y=0;y<bus.height;y++)for(int x=0;x<bus.width;x++)if(data[y*bus.width+x].a>192)
                {minX=Mathf.Min(minX,x);minY=Mathf.Min(minY,y);maxX=Mathf.Max(maxX,x+1);maxY=Mathf.Max(maxY,y+1);}
                if(maxX>minX&&maxY>minY)busUV=new Rect(minX/(float)bus.width,minY/(float)bus.height,(maxX-minX)/(float)bus.width,(maxY-minY)/(float)bus.height);
            }
        }
        public static bool Begin(string scene)
        {
            if(IsLoading||!Application.CanStreamedLevelBeLoaded(scene))return false;
            if(instance==null)Bootstrap();
            instance.destination=scene;instance.returning=scene=="HCMUTHome";
            string origin=SceneManager.GetActiveScene().name;
            instance.startRow=origin=="PrototypeMap"?1:origin=="PrototypeMap2"||origin=="FinalBoss"?2:0;
            instance.endRow=scene=="HCMUTHome"?0:scene=="PrototypeMap"?1:2;
            instance.loading=true;instance.progress=instance.exit=0;instance.started=Time.unscaledTime;
            PlayerInventoryUI.SuppressForFrame();Time.timeScale=0;
            instance.StartCoroutine(instance.Travel(scene));return true;
        }
        private IEnumerator Travel(string scene)
        {
            // Render at least one overlay frame before synchronous scene deserialization can begin.
            yield return null;
            AsyncOperation operation=null;string failure=null;
            try{operation=SceneManager.LoadSceneAsync(scene,LoadSceneMode.Single);}
            catch(System.Exception error){failure=error.Message;}
            if(operation==null)
            {
                loading=false;Time.timeScale=1;GameFeedback.Notify("Travel unavailable. "+failure);yield break;
            }
            pending=operation;
            operation.allowSceneActivation=false;
            while(operation.progress<.9f||Time.unscaledTime-started<MinimumJourney)
            {
                progress=Mathf.Max(progress,Mathf.Min(operation.progress/.9f,Mathf.Clamp01((Time.unscaledTime-started)/MinimumJourney))*.92f);
                yield return null;
            }
            float exitStarted=Time.unscaledTime;
            while(exit<1)
            {exit=Mathf.Clamp01((Time.unscaledTime-exitStarted)/.6f);progress=Mathf.Lerp(.92f,1,exit);yield return null;}
            operation.allowSceneActivation=true;
            while(!operation.isDone)yield return null;
            // Retain blocking through sceneLoaded/initial input processing.
            yield return null;
            PlayerInventoryUI.SuppressForFrame();pending=null;loading=false;Time.timeScale=1;
        }
        private static string LabelFor(string scene)=>scene=="HCMUTHome"?"HCMUT Campus":
            scene=="PrototypeMap"?"Polluted Park":scene=="PrototypeMap2"?"Toxic Wetland":"Landfill";
        private void DrawStrip(Rect area,int row,float alpha)
        {
            if(scenery==null)return;
            var old=GUI.color;GUI.color=new Color(1,1,1,alpha);
            // Two copies move continuously; artwork is scenery, never a baked loading UI.
            float tileWidth=area.height*scenery.width/(scenery.height/3f);
            float offset=Mathf.Repeat((Time.unscaledTime-started)*40f,tileWidth);
            GUI.BeginGroup(area);
            var uv=new Rect(0,(2-row)/3f+.003f,1,1f/3f-.006f);
            GUI.DrawTextureWithTexCoords(new Rect(-offset,0,tileWidth,area.height),scenery,uv);
            GUI.DrawTextureWithTexCoords(new Rect(tileWidth-offset,0,tileWidth,area.height),scenery,uv);
            GUI.EndGroup();GUI.color=old;
        }
        private void OnGUI()
        {
            if(!loading)return;
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try
            {
                GUI.depth=-10000;GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;
                PixelUITheme.Fill(new Rect(0,0,Screen.width,Screen.height),new Color32(18,26,34,255));
                float scale=Mathf.Max(.01f,Mathf.Min(Screen.width/960f,Screen.height/540f));
                GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*scale)*.5f,(Screen.height-540*scale)*.5f,0),Quaternion.identity,Vector3.one*scale);
                PixelUITheme.Panel(new Rect(0,0,960,540));
                GameLocalization.Label(new Rect(24,24,912,42),(returning?"Returning to ":"Travelling to ")+LabelFor(destination),PixelUITheme.Label(26,true,TextAnchor.MiddleCenter));
                var road=new Rect(0,94,960,300);
                float route=Mathf.Clamp01((Time.unscaledTime-started)/MinimumJourney);
                DrawStrip(road,startRow,1);
                if(startRow!=endRow)DrawStrip(road,1,Mathf.Clamp01(route*2));
                DrawStrip(road,endRow,Mathf.Clamp01((route-.5f)*2));
                if(bus!=null)
                {
                    float width=220,height=width*(bus.height*busUV.height)/(bus.width*busUV.width);
                    float x=Mathf.Lerp(-width,360,Mathf.SmoothStep(0,1,Mathf.Clamp01(route*2)));
                    x=Mathf.Lerp(x,980,exit);
                    GUI.DrawTextureWithTexCoords(new Rect(x,road.yMax-28-height+Mathf.Sin((Time.unscaledTime-started)*12)*.7f,width,height),bus,busUV);
                }
                PixelUITheme.Progress(new Rect(185,432,590,22),progress);
                GameLocalization.Label(new Rect(24,467,912,30),exit>0?"Arriving…":progress<.9f?"On the road…":"Preparing your destination…",PixelUITheme.Label(18,false,TextAnchor.MiddleCenter));
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }
        private void OnDestroy()
        {
            if(instance!=this)return;
            if(pending!=null)pending.allowSceneActivation=true;
            instance=null;Time.timeScale=1;
        }
    }
}
