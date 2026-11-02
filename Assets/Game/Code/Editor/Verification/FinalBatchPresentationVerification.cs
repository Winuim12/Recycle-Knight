using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using RecycleKnight.Prototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class FinalBatchPresentationVerification
{
 const string Key="RK.FinalPresentation",Dir="docs/reports/final-batch-2026-11-02/";
 const BindingFlags F=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
 static Stack<IEnumerator> stack;static bool running;static int frame,checks,renders,oldSize,customCount;static object group;static EditorWindow view;
 static readonly List<string> log=new List<string>();
 static PrototypeRunState S=>PrototypeRunState.GetOrCreate();static PlayerMovement2D P=>Object.FindAnyObjectByType<PlayerMovement2D>();
 static T Find<T>()where T:Component=>Object.FindAnyObjectByType<T>();
 static T Get<T>(object o,string f)=>(T)o.GetType().GetField(f,F).GetValue(o);static void Set(object o,string f,object v)=>o.GetType().GetField(f,F).SetValue(o,v);
 static object Call(object o,string m,params object[] a)=>o.GetType().GetMethod(m,F).Invoke(o,a);
 static FinalBatchPresentationVerification(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(!SessionState.GetBool(Key,false))return;if(s==PlayModeStateChange.EnteredPlayMode){stack=new Stack<IEnumerator>();stack.Push(All());running=true;frame=-1;}if(s==PlayModeStateChange.EnteredEditMode){SessionState.SetBool(Key,false);running=false;Application.runInBackground=SessionState.GetBool(Key+"bg",false);}};}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Isolate(){if(SessionState.GetBool(Key,false)){RecyclingDebugTools.BeginIsolatedSession();GameFlowUI.PrepareVerification();}}
 public static string Run(){if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first");log.Clear();checks=renders=customCount=0;SessionState.SetBool(Key+"bg",Application.runInBackground);SessionState.SetBool(Key,true);Application.runInBackground=true;Directory.CreateDirectory(Dir+"renders");EditorApplication.isPlaying=true;return "Started presentation matrix";}
 static void Tick(){if(!running||!EditorApplication.isPlaying)return;EditorApplication.QueuePlayerLoopUpdate();if(frame==Time.frameCount)return;frame=Time.frameCount;try{if(stack.Count==0){Finish("PASS");return;}var i=stack.Peek();if(!i.MoveNext()){stack.Pop();return;}if(i.Current is IEnumerator child)stack.Push(child);}catch(Exception e){Finish("FAIL "+e);}}
 static void Finish(string status){log.Add(status+" assertions="+checks+" captures="+renders);File.WriteAllLines(Dir+"presentation.txt",log);if(view!=null)view.GetType().GetProperty("selectedSizeIndex",F).SetValue(view,oldSize);if(group!=null)for(int i=0;i<customCount;i++)Call(group,"RemoveCustomSize",(int)Call(group,"GetCustomCount")-1);running=false;Time.timeScale=1;EditorApplication.isPlaying=false;}
 static void Check(bool v,string m){checks++;if(!v)throw new Exception(m);}
 static IEnumerator Delay(float s){float end=Time.realtimeSinceStartup+s;while(Time.realtimeSinceStartup<end)yield return null;}
 static IEnumerator Load(string s){GameFlowUI.PrepareVerification();QuestDialogueUI.Cancel();SceneManager.LoadScene(s);yield return Delay(.35f);}
 static void Move(Vector3 pos){P.transform.position=pos;var b=P.GetComponent<Rigidbody2D>();b.position=pos;b.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
 static IEnumerator Capture(string name){yield return Delay(.12f);ScreenCapture.CaptureScreenshot(Dir+"renders/"+name+".png");renders++;yield return null;yield return null;log.Add("CAPTURE "+name+" "+Screen.width+"x"+Screen.height);File.WriteAllLines(Dir+"presentation.txt",log);}
 static void Size(int w,int h)
 {
  var a=typeof(Editor).Assembly;var st=a.GetType("UnityEditor.GameViewSizes");var singleton=typeof(ScriptableSingleton<>).MakeGenericType(st).GetProperty("instance",F).GetValue(null);
  group=Call(singleton,"GetGroup",Enum.Parse(a.GetType("UnityEditor.GameViewSizeGroupType"),"Standalone"));
  var size=Activator.CreateInstance(a.GetType("UnityEditor.GameViewSize"),F,null,new object[]{Enum.Parse(a.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),w,h,"Final verification temporary"},null);
  Call(group,"AddCustomSize",size);customCount++;view.GetType().GetProperty("selectedSizeIndex",F).SetValue(view,(int)Call(group,"GetTotalCount")-1);view.Focus();view.Repaint();
 }
 static IEnumerator All()
 {
  view=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));oldSize=(int)view.GetType().GetProperty("selectedSizeIndex",F).GetValue(view);
  S.Restore(new CampaignSave{map1=true,map2=true,points=100,guidance=new QuestOneProgress(),bag=new[]{new SavedWaste{id="render",name="Plastic bottle",category=1}}});
  foreach(var resolution in new[]{new Vector2Int(960,540),new Vector2Int(1280,720),new Vector2Int(1920,1080)})
  {
   Size(resolution.x,resolution.y);yield return Delay(.3f);Check(Screen.width==resolution.x&&Screen.height==resolution.y,"requested render resolution");var label=resolution.x+"x"+resolution.y+"-";
   yield return Load("TitleMenu");var app=Find<GameFlowUI>();Set(app,"page","main");yield return Capture(label+"title");
   Set(app,"page","character");yield return Capture(label+"character");Set(app,"page","settings");yield return Capture(label+"settings");Set(app,"page","controls");yield return Capture(label+"controls");
   yield return Load("HCMUTHome");var map=Find<MiniMapHUD2D>();Check(map!=null&&Get<Texture2D>(map,"terrain")!=null,"home minimap terrain");
   yield return Capture(label+"home");
   var recycling=Find<HomeStation2D>();Check(recycling.OpenForGuide(),"recycle menu");yield return Capture(label+"recycling");recycling.CloseForGuide();yield return null;
   var forge=Find<CraftingStation2D>();Move(forge.InteractionPoint+Vector2.down*.85f);yield return Delay(.1f);Call(forge,"Open");Check(forge.IsOpen,"forge menu");yield return Capture(label+"forge");forge.CloseForGuide();yield return null;
   var inventory=Find<PlayerInventoryUI>();Set(inventory,"player",P);Call(inventory,"Open");Check(PlayerInventoryUI.IsOpen,"inventory opens");yield return Capture(label+"inventory-male");Call(inventory,"Close");
   var save=S.Capture();save.femalePlayer=true;S.Restore(save);yield return null;Set(inventory,"player",P);Call(inventory,"Open");yield return Capture(label+"inventory-female");Call(inventory,"Close");save=S.Capture();save.femalePlayer=false;S.Restore(save);
   var bus=Find<HomeBusStop2D>();Move(bus.transform.position);yield return Delay(.5f);Call(bus,"OpenMenu");Check(bus.IsMenuOpen,"bus menu");yield return Capture(label+"bus");Call(bus,"CloseMenu");
   foreach(var scene in new[]{"PrototypeMap","PrototypeMap2","FinalBoss"})
   {
    yield return Load(scene);map=Find<MiniMapHUD2D>();Check(Get<Texture2D>(map,"terrain")!=null,"combat minimap "+scene);
    int live=Get<List<TargetHealth2D>>(map,"enemies").Count;Check(live==Object.FindObjectsByType<TargetHealth2D>().Length,"minimap actors "+scene);
    yield return Capture(label+scene);
   }
  }
  yield return Load("TitleMenu");OpeningComicUI.Show();var comic=Find<OpeningComicUI>();Check(OpeningComicUI.IsOpen,"opening comic resources ready");
  Set(comic,"pageElapsed",0f);Set(comic,"pagePresented",false);Call(comic,"AdvancePresentation",5f);Check(Get<float>(comic,"pageElapsed")==0,"startup delay excluded");
  Set(comic,"pagePresented",true);Call(comic,"AdvancePresentation",5f);Check(Get<float>(comic,"pageElapsed")<=.101f,"stalled frame delta capped");
  Set(comic,"pageElapsed",0f);yield return Capture("opening-first-frame");yield return Delay(1.1f);Check((int)comic.GetType().GetProperty("RevealedCount",F).GetValue(comic)==2,"second frame after one second");yield return Capture("opening-second-frame");
  yield return Delay(1.05f);Check((int)comic.GetType().GetProperty("RevealedCount",F).GetValue(comic)==3,"third frame after two seconds");yield return Capture("opening-third-frame");OpeningComicUI.CloseForVerification();
  yield return Load("HCMUTHome");Check(!GameplayDebugOverlay.ShowBottomNotifications&&!GameplayDebugOverlay.ShowMapStatistics,"debug overlays default hidden");
  var traffic=Find<StreetTraffic2D>();Check(traffic!=null,"traffic controller");var riders=Object.FindObjectsByType<StreetTrafficRider2D>();Check(riders.Length>0,"traffic alive");
  var rider=riders[0];float distance=rider.Distance;yield return Delay(.3f);Check(rider!=null&&rider.Distance>distance,"traffic actually advances");
  Check(Object.FindObjectsByType<ObstacleOcclusion2D>().Length>0,"conditional obstacle fade registered");
  foreach(var prop in Object.FindObjectsByType<CampusProp2D>())Check(prop.GetComponentInParent<ObstacleOcclusion2D>()!=null,"campus prop fade registration "+prop.name);
  var logs=typeof(Editor).Assembly.GetType("UnityEditor.LogEntries");object[] counts={0,0,0};logs.GetMethod("GetCountsByType").Invoke(null,counts);log.Add("Console errors="+counts[0]+" warnings="+counts[1]);Check((int)counts[0]==0,"clean runtime console");
 }
}
