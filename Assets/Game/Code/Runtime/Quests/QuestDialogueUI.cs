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
        private string lastSpeaker;private float speakerSince;
        private int blipLine=-1,blipLetter;
        private static readonly Color[] SpeakerColors={new Color32(118,200,112,255),new Color32(240,160,80,255),
            new Color32(250,210,102,255),new Color32(110,200,240,255),new Color32(110,200,240,255)};
        private static readonly float[] SpeakerPitch={1f,1.12f,.88f,.92f,1.18f};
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
            var ui=instance;ui.lines=script;ui.complete=finished;ui.index=0;ui.blipLine=-1;ui.lastSpeaker=null;ui.started=Time.unscaledTime;ui.openedFrame=Time.frameCount;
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
                var box=new Rect(24,h-182,w-48,158);var line=lines[index];
                int actor=line.speaker=="Player"?(PrototypeRunState.GetOrCreate().FemalePlayer?4:3):line.speaker=="Châu"?1:line.speaker=="Bình"?2:0;
                string words=GameLocalization.Resolve(line.text)??"";
                float now=Time.unscaledTime,elapsed=now-started;
                int letters=Mathf.Clamp(Mathf.FloorToInt(elapsed*38),0,words.Length);
                bool talking=letters<words.Length;
                if(line.speaker!=lastSpeaker){lastSpeaker=line.speaker;speakerSince=now;}
                PlayBlips(words,letters,actor);

                // Portrait: slides in for a new speaker, bobs with the syllables while talking, breathes when idle.
                float enter=Mathf.Clamp01((now-speakerSince)/.2f),ease=1-(1-enter)*(1-enter);
                float beat=Mathf.Abs(Mathf.Sin(elapsed*Mathf.PI*4.5f));
                float lift=talking?beat*7f:Mathf.Sin(now*2f)*1.5f;
                float grow=talking?1f+.014f*beat:1f+.006f*Mathf.Sin(now*2f);
                int mouth=talking?(beat>.66f?2:beat>.25f?1:0):0;
                var portrait=new Rect(w-390,box.y-350,350,370);
                float pw=portrait.width*grow,ph=portrait.height*grow;
                portrait=new Rect(portrait.center.x-pw*.5f,portrait.yMax-ph-lift+(1-ease)*36f,pw,ph);
                GUI.color=new Color(1,1,1,ease);
                art?.DrawPortrait(portrait,actor,line.frown,mouth);
                GUI.color=Color.white;

                HudSkin.Panel(box,1.5f,false);
                var accent=SpeakerColors[Mathf.Clamp(actor,0,SpeakerColors.Length-1)];
                // Name plate on the box edge, tinted per speaker.
                float nameWidth=Mathf.Max(120,HudSkin.TextWidth(line.speaker,22,true)+44);
                var plate=new Rect(box.x+26,box.y-30,nameWidth,42);
                HudSkin.Panel(plate,1.5f,false);
                HudSkin.Box(new Rect(plate.x+5,plate.y+4,plate.width-10,3),accent);
                HudSkin.Label(new Rect(plate.x,plate.y+3,plate.width,plate.height-4),line.speaker,22,accent,true,TextAnchor.MiddleCenter,false,1.5f);
                HudSkin.LabelRaw(new Rect(box.x+30,box.y+26,box.width-240,box.height-40),words.Substring(0,letters),21,HudSkin.Text,
                    false,TextAnchor.UpperLeft,true,1.5f);
                var button=new Rect(box.xMax-176,box.yMax-58,150,40);
                if(!talking)
                {
                    // Bouncing arrow beside Continue once the line is fully shown.
                    float y=button.center.y-4+Mathf.Abs(Mathf.Sin(now*5f))*-5f,x=button.x-26;
                    for(int row=0;row<5;row++)HudSkin.Box(new Rect(x+row*1.5f,y+row*2f,12-row*3f,2f),HudSkin.Gold);
                }
                if(HudSkin.Button(button,talking?"Reveal":"Continue",18,1.5f))Advance();
                if(line.icon>=0)art?.DrawIcon(new Rect(28,112,92,92),line.icon);
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;PixelUITheme.Opacity=1f;}
        }
        // Soft voice blips while the text types out, pitched per speaker.
        private void PlayBlips(string words,int letters,int actor)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(blipLine!=index){blipLine=index;blipLetter=0;}
            if(letters>=words.Length||letters-blipLetter<2)return;
            blipLetter=letters;
            char c=words[Mathf.Clamp(letters-1,0,words.Length-1)];
            if(char.IsWhiteSpace(c)||char.IsPunctuation(c))return;
            GameFeedback.Blip(SpeakerPitch[Mathf.Clamp(actor,0,SpeakerPitch.Length-1)]*UnityEngine.Random.Range(.95f,1.05f));
        }
        private void OnDisable()=>Close(false);
        private void OnDestroy(){SceneManager.sceneLoaded-=SceneLoaded;Close(false);if(instance==this)instance=null;}
    }
}
