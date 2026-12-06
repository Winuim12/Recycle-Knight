using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    // Independent from the opening comic's first-launch preference and campaign data.
    [DefaultExecutionOrder(-1100), DisallowMultipleComponent]
    public sealed class EndingComicUI : MonoBehaviour
    {
        private static EndingComicUI instance;
        private static readonly string[] Names={"01-rescue","02-promise","03-goodbye","04-campus-gate","05-celebration","06-thank-you"};
        private static readonly int[] Starts={0,3,5},Counts={3,2,1};
        private Texture2D[] art;
        private bool open,returnHome,presented,oldCursorVisible;
        private float elapsed,oldTimeScale;
        private CursorLockMode oldCursorLock;
        private int page,inputFrame=-1;
        public static bool IsOpen=>instance!=null&&instance.open;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>instance=null;
        private void Awake()
        {
            instance=this;art=new Texture2D[Names.Length];
            for(int i=0;i<Names.Length;i++)art[i]=GameAssets.Load<Texture2D>("UI/EndingComic/"+Names[i]);
            SceneManager.sceneLoaded+=SceneLoaded;
        }
        private void SceneLoaded(Scene scene,LoadSceneMode mode){if(open)Close(false,false);}
        private bool Ready { get {if(art==null)return false;foreach(var image in art)if(image==null)return false;return true;} }
        public static bool Show(bool goHomeOnFinish,int startPage=0)
        {
            if(instance==null||IsOpen||OpeningComicUI.IsOpen||QuestDialogueUI.IsOpen||TravelTransitionUI.IsLoading)return false;
            if(!instance.Ready){Debug.LogWarning("Ending comic artwork is unavailable. Victory remains saved.");return false;}
            instance.oldTimeScale=Time.timeScale;instance.oldCursorVisible=Cursor.visible;instance.oldCursorLock=Cursor.lockState;
            instance.page=Mathf.Clamp(startPage,0,2);instance.returnHome=goHomeOnFinish;instance.open=true;
            instance.ResetPage();instance.inputFrame=Time.frameCount;PlayerInventoryUI.SuppressForFrame();
            Time.timeScale=0;Cursor.visible=true;Cursor.lockState=CursorLockMode.None;return true;
        }
        private void ResetPage(){elapsed=0;presented=false;}
        private bool NextReady=>elapsed>=Counts[page];
        private bool Consume(){if(inputFrame==Time.frameCount)return false;inputFrame=Time.frameCount;PlayerInventoryUI.SuppressForFrame();return true;}
        private void Advance()
        {
            if(!NextReady||!Consume())return;
            if(page==2){Close(true);return;}page++;ResetPage();
        }
        private void Update()
        {
            if(!open||!Application.isFocused)return;
            if(presented)elapsed+=Mathf.Clamp(Time.unscaledDeltaTime,0,.1f);
            var keys=Keyboard.current;if(keys==null)return;
            if(keys.leftArrowKey.wasPressedThisFrame||keys.backspaceKey.wasPressedThisFrame)
            {if(page>0&&Consume()){page--;ResetPage();}return;}
            // Escape goes to the reminder, rather than bypassing the ending entirely.
            if(keys.escapeKey.wasPressedThisFrame)
            {if(Consume()&&page<2){page=2;ResetPage();}return;}
            if(keys.enterKey.wasPressedThisFrame||keys.spaceKey.wasPressedThisFrame||keys.rightArrowKey.wasPressedThisFrame)Advance();
        }
        private void Close(bool finish,bool restoreClock=true)
        {
            if(!open)return;open=false;
            if(restoreClock)Time.timeScale=oldTimeScale;
            Cursor.visible=oldCursorVisible;Cursor.lockState=oldCursorLock;PlayerInventoryUI.SuppressForFrame();
            bool leave=finish&&returnHome;returnHome=false;if(leave)GameFlowUI.GoHome();
        }
        public static void Cancel(){if(instance!=null)instance.Close(false);}
        private void OnDisable(){if(open)Close(false);}
        private void OnDestroy(){SceneManager.sceneLoaded-=SceneLoaded;if(open)Close(false);if(instance==this)instance=null;}
        private void OnGUI()
        {
            if(!open||!Ready)return;
            if(Event.current.type==EventType.Repaint)presented=true;
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;bool enabled=GUI.enabled;
            try
            {
                GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.depth=-1100;GUI.enabled=true;
                PixelUITheme.Fill(new Rect(0,0,Screen.width,Screen.height),Color.white);
                int count=Counts[page];float aspect=page==2?16f/9f:3;
                float scale=Mathf.Clamp(Screen.height/720f,.65f,1.6f),margin=18*scale,gap=10*scale;
                float width=Mathf.Max(1,Mathf.Min(Screen.width-margin*2,(Screen.height-margin*2-gap*(count-1))*aspect/count));
                float height=width*count/aspect+gap*(count-1);
                var paper=new Rect((Screen.width-width)*.5f,(Screen.height-height)*.5f,width,height);Rect last=paper;
                for(int i=0;i<count;i++)
                {
                    if(elapsed<i)break;
                    var frame=new Rect(paper.x,paper.y+i*(width/aspect+gap),width,width/aspect);last=frame;
                    float pop=Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-i)/.2f)),size=Mathf.Lerp(.94f,1,pop);
                    var draw=new Rect(frame.center.x-frame.width*size*.5f,frame.center.y-frame.height*size*.5f,frame.width*size,frame.height*size);
                    GUI.color=new Color(1,1,1,pop);GUI.DrawTexture(draw,art[Starts[page]+i],ScaleMode.ScaleToFit,true);
                    if(page==2)
                    {
                        var heading=PixelUITheme.Label(Mathf.Max(16,Mathf.RoundToInt(Mathf.Min(40*scale,draw.width*.05f))),true,TextAnchor.MiddleCenter);
                        var message=PixelUITheme.Label(Mathf.Max(12,Mathf.RoundToInt(Mathf.Min(23*scale,draw.width*.033f))),false,TextAnchor.MiddleCenter);
                        GameLocalization.Label(new Rect(draw.x+draw.width*.06f,draw.y+draw.height*.06f,draw.width*.88f,draw.height*.13f),"Thank you for playing!",heading);
                        GameLocalization.Label(new Rect(draw.x+draw.width*.08f,draw.y+draw.height*.2f,draw.width*.84f,draw.height*.19f),"Please don't litter.\nSort your waste and recycle whenever you can.",message);
                    }
                    GUI.color=Color.white;
                }
                if(NextReady)
                {
                    float pop=Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-count)/.2f));
                    float w=Mathf.Min((page==2?190:132)*scale,last.width*.42f),h=Mathf.Min(42*scale,last.height*.25f);
                    var button=new Rect(last.xMax-w-12*scale,last.yMax-h-12*scale,w,h);
                    PixelUITheme.Fill(button,new Color(0,0,0,pop));
                    PixelUITheme.Fill(new Rect(button.x+2,button.y+2,w-4,h-4),new Color(1,1,1,pop*.96f));
                    GUI.color=new Color(1,1,1,pop);
                    var label=PixelUITheme.Label(Mathf.RoundToInt(17*scale),true,TextAnchor.MiddleCenter);label.wordWrap=false;
                    if(GUI.Button(button,GameLocalization.Resolve(page==2?(returnHome?"Return to campus":"Close preview"):"Next ›"),label))Advance();
                }
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;GUI.enabled=enabled;}
        }
    }
}
