using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    // Presentation only; a caller may continue its flow after the comic closes.
    [DefaultExecutionOrder(-1100),DisallowMultipleComponent]
    public sealed class OpeningComicUI : MonoBehaviour
    {
        private const string LegacySeenKey="RecycleKnight.OpeningComic.v1.Seen";
        private static OpeningComicUI instance;
        private OpeningComicArt art;
        private Material manMaterial,monsterMaterial;
        private bool open,oldCursorVisible;
        private Action completed;
        private CursorLockMode oldCursorLock;
        private float oldTimeScale,pageElapsed;
        private bool pagePresented;
        private int page,inputFrame=-1;
        private static readonly int[] PageStarts={0,3,6,8};
        private static readonly int[] PageCounts={3,3,1,3};
        public static bool IsOpen=>instance!=null&&instance.open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>instance=null;
        private void Awake()
        {
            if(PlayerPrefs.HasKey(LegacySeenKey))
            {
                PlayerPrefs.DeleteKey(LegacySeenKey);
                PlayerPrefs.Save();
            }
            instance=this;art=OpeningComicArt.Load();
            if(art!=null&&art.actorMaterial!=null)
            {manMaterial=new Material(art.actorMaterial);monsterMaterial=new Material(art.actorMaterial);}
            SceneManager.sceneLoaded+=SceneLoaded;
        }
        private void SceneLoaded(Scene scene,LoadSceneMode mode)
        {if(open&&mode==LoadSceneMode.Single)Close(false);}
        public static bool Show(Action onFinished=null)
        {
            if(instance==null||!instance.isActiveAndEnabled||IsOpen||EndingComicUI.IsOpen||
                !GameFlowUI.IsTitle||TravelTransitionUI.IsLoading)return false;
            if(instance.art==null||!instance.art.IsReady)
            {Debug.LogWarning("Opening comic resources are unavailable; title menu remains usable.");return false;}
            instance.oldTimeScale=Time.timeScale;instance.oldCursorVisible=Cursor.visible;instance.oldCursorLock=Cursor.lockState;
            instance.completed=onFinished;
            instance.open=true;instance.page=0;instance.ResetPageClock();instance.inputFrame=Time.frameCount;
            Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            return true;
        }
        private bool ConsumeInput()
        {if(inputFrame==Time.frameCount)return false;inputFrame=Time.frameCount;return true;}
        private float PageElapsed=>pageElapsed;
        private int RevealedCount=>Mathf.Min(PageCounts[page],1+Mathf.FloorToInt(PageElapsed));
        private void ResetPageClock(){pageElapsed=0;pagePresented=false;}
        private void AdvancePresentation(float delta)
        {
            // Scene loading/first texture upload can consume several real seconds before
            // anything is displayed. Count presented frames, not that startup wall time.
            if(pagePresented)pageElapsed+=Mathf.Clamp(delta,0,.1f);
        }
        private float NextAt=>page==2?Mathf.Max(.01f,art.appearanceSeconds)+Mathf.Max(.01f,art.swallowSeconds)+1:
            PageCounts[page];
        private bool NextReady=>PageElapsed>=NextAt;
        private void Advance()
        {
            if(!NextReady||!ConsumeInput())return;
            if(page==PageCounts.Length-1){Close(true);return;}
            page++;ResetPageClock();
        }
        private void Back()
        {if(!ConsumeInput()||page==0)return;page--;ResetPageClock();}
        private void Close(bool finish)
        {
            if(!open)return;open=false;
            var callback=completed;completed=null;
            Time.timeScale=oldTimeScale;Cursor.lockState=oldCursorLock;Cursor.visible=oldCursorVisible;
            PlayerInventoryUI.SuppressForFrame();
            if(finish)callback?.Invoke();
        }
        private void Skip(){if(ConsumeInput())Close(true);}
        private void Update()
        {
            if(!open||!Application.isFocused)return;
            AdvancePresentation(Time.unscaledDeltaTime);
            var keys=Keyboard.current;if(keys==null)return;
            if(keys.escapeKey.wasPressedThisFrame){Skip();return;}
            if(keys.leftArrowKey.wasPressedThisFrame||keys.backspaceKey.wasPressedThisFrame){Back();return;}
            if(keys.enterKey.wasPressedThisFrame||keys.spaceKey.wasPressedThisFrame||keys.rightArrowKey.wasPressedThisFrame)Advance();
        }
        private void OnGUI()
        {
            if(!open||art==null)return;
            if(Event.current.type==EventType.Repaint)pagePresented=true;
            var priorMatrix=GUI.matrix;var priorColor=GUI.color;int priorDepth=GUI.depth;bool priorEnabled=GUI.enabled;
            try
            {
                GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.depth=-1000;GUI.enabled=true;
                PixelUITheme.Fill(new Rect(0,0,Screen.width,Screen.height),Color.white);
                int count=PageCounts[page],first=PageStarts[page];
                bool monsterPage=page==2;
                float aspect=monsterPage?16f/9f:3f;
                float uiScale=Mathf.Clamp(Screen.height/720f,.65f,1.6f),margin=18*uiScale,gap=10*uiScale;
                var content=new Rect(margin,margin,Mathf.Max(1,Screen.width-margin*2),Mathf.Max(1,Screen.height-margin*2));
                float width=Mathf.Max(1,Mathf.Min(content.width,(content.height-gap*(count-1))*aspect/count));
                float height=width*count/aspect+gap*(count-1);
                var paper=new Rect(content.center.x-width*.5f,content.center.y-height*.5f,width,height);
                Rect lastFrame=new Rect();float elapsed=PageElapsed;
                for(int local=0;local<count;local++)
                {
                    if(local>=RevealedCount)break;
                    float appearedAt=monsterPage?0:local;
                    int index=monsterPage?(elapsed<Mathf.Max(.01f,art.appearanceSeconds)?6:7):first+local;
                    var frame=new Rect(paper.x,paper.y+local*(width/aspect+gap),width,width/aspect);
                    float pop=Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-appearedAt)/.2f));
                    float size=Mathf.Lerp(.94f,1,pop);
                    var draw=new Rect(frame.center.x-frame.width*size*.5f,frame.center.y-frame.height*size*.5f,frame.width*size,frame.height*size);
                    float motionElapsed=index==7?elapsed-Mathf.Max(.01f,art.appearanceSeconds):elapsed;
                    DrawBeat(draw,index,motionElapsed,pop);lastFrame=frame;
                }
                if(NextReady)
                {
                    float pop=Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-NextAt)/.2f));
                    float buttonWidth=Mathf.Min(132*uiScale,lastFrame.width*.3f),buttonHeight=Mathf.Min(42*uiScale,lastFrame.height*.25f);
                    var button=new Rect(lastFrame.xMax-buttonWidth-12*uiScale,lastFrame.yMax-buttonHeight-12*uiScale,buttonWidth,buttonHeight);
                    float size=Mathf.Lerp(.94f,1,pop);
                    button=new Rect(button.center.x-button.width*size*.5f,button.center.y-button.height*size*.5f,button.width*size,button.height*size);
                    PixelUITheme.Fill(button,new Color(0,0,0,pop));
                    PixelUITheme.Fill(new Rect(button.x+2,button.y+2,Mathf.Max(0,button.width-4),Mathf.Max(0,button.height-4)),new Color(1,1,1,pop*.96f));
                    var label=PixelUITheme.Label(Mathf.RoundToInt(17*uiScale),true,TextAnchor.MiddleCenter);label.wordWrap=false;
                    var color=GUI.color;GUI.color=new Color(1,1,1,pop);
                    if(GUI.Button(button,GameLocalization.Resolve(page==PageCounts.Length-1?"Finish ›":"Next ›"),label))Advance();GUI.color=color;
                }
            }
            finally{GUI.matrix=priorMatrix;GUI.color=priorColor;GUI.depth=priorDepth;GUI.enabled=priorEnabled;}
        }
        private static void Image(Rect rect,Texture2D texture,float opacity)
        {
            if(texture==null||opacity<=0)return;var old=GUI.color;GUI.color=new Color(1,1,1,opacity);
            GUI.DrawTexture(rect,texture,ScaleMode.ScaleToFit,true);GUI.color=old;
        }
        private static Rect ActorRect(Rect panel,Texture2D texture,float centerX,float height,float boxWidth,float scale=1,float sink=0)
        {
            float h=panel.height*height*scale,w=panel.width*boxWidth*scale;
            float fit=Mathf.Min(w/texture.width,h/texture.height);w=texture.width*fit;h=texture.height*fit;
            return new Rect(panel.x+panel.width*centerX-w*.5f,panel.yMax-h+panel.height*sink,w,h);
        }
        private static void Actor(Rect rect,Texture2D texture,float opacity,Material material)
        {
            if(opacity<=0)return;
            if(material==null){Image(rect,texture,opacity);return;}
            if(Event.current.type!=EventType.Repaint)return;
            material.SetFloat("_Opacity",opacity);Graphics.DrawTexture(rect,texture,material);
        }
        private void DrawBeat(Rect rect,int index,float elapsed,float opacity)
        {
            if(index!=6&&index!=7){Image(rect,art.illustrations[index],opacity);return;}
            var previousColor=GUI.color;GUI.color=new Color(1,1,1,opacity);
            GUI.DrawTexture(rect,art.background,ScaleMode.ScaleAndCrop,true);GUI.color=previousColor;
            float appear=index==6?Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/Mathf.Max(.01f,art.appearanceSeconds))):1;
            float swallow=index==7?Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/Mathf.Max(.01f,art.swallowSeconds))):0;
            var monster=ActorRect(rect,art.monster,.51f,.99f,.47f,1+swallow*.035f,(1-appear)*.06f);
            var man=ActorRect(rect,art.man,.54f,.76f,.24f,1-swallow*.15f,swallow*.09f);
            if(swallow<.3f)Actor(monster,art.monster,opacity*appear,monsterMaterial);
            Actor(man,art.man,opacity*(1-swallow),manMaterial);
            if(swallow>=.3f)Actor(monster,art.monster,opacity,monsterMaterial);
        }
        #if UNITY_EDITOR
        public static void CloseForVerification(){if(instance!=null)instance.Close(false);}
        #endif
        private void OnDisable(){if(open)Close(false);}
        private void OnDestroy()
        {
            SceneManager.sceneLoaded-=SceneLoaded;if(open)Close(false);if(instance==this)instance=null;
            if(manMaterial!=null)Destroy(manMaterial);if(monsterMaterial!=null)Destroy(monsterMaterial);
        }
    }
}
