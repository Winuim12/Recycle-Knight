using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-950)]
    public sealed class QuestDialogueUI : MonoBehaviour
    {
        public struct Line
        {
            public string speaker,text;public bool frown;public int icon;
            public Line(string who,string words,bool concerned=false,int cue=-1){speaker=who;text=words;frown=concerned;icon=cue;}
        }
        private static QuestDialogueUI instance;
        private QuestOneArt art;
        private Line[] lines;private int index,openedFrame;
        private float started,previousTime;
        private bool oldCursor;private CursorLockMode oldLock;
        private Action complete;
        private GUIStyle textStyle;
        public static bool IsOpen=>instance!=null&&instance.lines!=null;
        public static int CurrentLine=>IsOpen?instance.index:-1;
        public static void Cancel()=>instance?.Close(false);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>instance=null;
        private void Awake(){instance=this;art=QuestOneArt.Load();SceneManager.sceneLoaded+=SceneLoaded;}
        private void SceneLoaded(Scene scene,LoadSceneMode mode)=>Close(false);
        public static bool Show(Line[] script,Action finished=null)
        {
            if(instance==null||IsOpen||script==null||script.Length==0)return false;
            var ui=instance;ui.lines=script;ui.complete=finished;ui.index=0;ui.started=Time.unscaledTime;ui.openedFrame=Time.frameCount;
            ui.previousTime=Time.timeScale;ui.oldCursor=Cursor.visible;ui.oldLock=Cursor.lockState;
            Time.timeScale=0;Cursor.visible=true;Cursor.lockState=CursorLockMode.None;PlayerInventoryUI.SuppressForFrame();return true;
        }
        private void Advance()
        {
            if(lines==null||Time.frameCount==openedFrame)return;
            openedFrame=Time.frameCount;PlayerInventoryUI.SuppressForFrame();
            int length=GameLocalization.Resolve(lines[index].text).Length;
            if((Time.unscaledTime-started)*38<length){started=Time.unscaledTime-length/38f;return;}
            if(++index>=lines.Length){Close(true);return;}started=Time.unscaledTime;
        }
        private void Close(bool finish)
        {
            if(lines==null)return;lines=null;
            Time.timeScale=previousTime;Cursor.visible=oldCursor;Cursor.lockState=oldLock;PlayerInventoryUI.SuppressForFrame();
            var callback=complete;complete=null;if(finish)callback?.Invoke();
        }
        private void Update()
        {
            if(!IsOpen||!Application.isFocused)return;
            var k=Keyboard.current;
            if(k!=null&&(k.enterKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame))Advance();
        }
        private void OnGUI()
        {
            if(lines==null)return;
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try
            {
                float scale=Mathf.Max(.01f,Mathf.Min(Screen.width/1280f,Screen.height/720f));
                GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);GUI.depth=-1100;GUI.color=Color.white;
                float w=Screen.width/scale,h=Screen.height/scale;
                var box=new Rect(24,h-190,w-48,166);var line=lines[index];
                int actor=line.speaker=="Player"?(PrototypeRunState.GetOrCreate().FemalePlayer?4:3):line.speaker=="Châu"?1:line.speaker=="Bình"?2:0;
                string words=GameLocalization.Resolve(line.text);
                int letters=Mathf.FloorToInt((Time.unscaledTime-started)*38);
                int mouth=letters<words.Length?new[]{0,1,2,1}[Mathf.FloorToInt((Time.unscaledTime-started)*7)%4]:0;
                art?.DrawPortrait(new Rect(w-390,box.y-350,350,370),actor,line.frown,mouth);
                PixelUITheme.Panel(box);
                GameLocalization.Label(new Rect(box.x+20,box.y+10,box.width-40,30),line.speaker,PixelUITheme.Label(23,true));
                if(textStyle==null){textStyle=new GUIStyle(PixelUITheme.Label(21));textStyle.wordWrap=true;}
                GUI.Label(new Rect(box.x+20,box.y+47,box.width-190,104),words.Substring(0,Mathf.Clamp(letters,0,words.Length)),textStyle);
                if(PixelUITheme.Button(new Rect(box.xMax-150,box.yMax-53,130,36),letters<words.Length?"Reveal":"Continue",18))Advance();
                if(line.icon>=0)art?.DrawIcon(new Rect(28,112,92,92),line.icon);
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }
        private void OnDisable()=>Close(false);
        private void OnDestroy(){SceneManager.sceneLoaded-=SceneLoaded;Close(false);if(instance==this)instance=null;}
    }
}
