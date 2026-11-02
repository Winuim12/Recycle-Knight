using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using RecycleKnight.Prototype;

// Focused regression for the serialized rig / late-added animation-source bug.
[InitializeOnLoad]
public static class Task23SceneVerification
{
    private const string Key="RecycleKnight.Task23SceneCheck";
    private const string Report="docs/art/task23-scene-fix-01/results.txt";
    private static readonly string[] Scenes={"PrototypeMap","PrototypeMap2","FinalBoss","HCMUTHome"};
    private static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    private static int sceneIndex,readyFrame,checks,renders;
    private static double deadline;
    private static bool entered;
    private static readonly StringBuilder log=new StringBuilder();
    static Task23SceneVerification()
    {
        EditorApplication.update+=Tick;
        EditorApplication.playModeStateChanged+=state=>
        {
            if(!SessionState.GetBool(Key,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                Application.runInBackground=true;
                entered=true;sceneIndex=checks=renders=0;log.Clear();deadline=EditorApplication.timeSinceStartup+120;
                log.AppendLine("Focused real-scene modular visibility regression. Isolated save.");Load();
            }
            if(state==PlayModeStateChange.EnteredEditMode)
            {
                Application.runInBackground=SessionState.GetBool(Key+".Background",false);
                SessionState.EraseBool(Key+".Background");
                SessionState.SetBool(Key,false);entered=false;
            }
        };
    }
    public static string Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
        if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save current scene edits before checking");
        Directory.CreateDirectory(Path.GetDirectoryName(Report));File.WriteAllText(Report,"Pending Play-mode scene checks\n");
        SessionState.SetBool(Key+".Background",Application.runInBackground);Application.runInBackground=true;
        RecyclingDebugTools.BeginIsolatedSession();SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();return "Started isolated real-scene visibility checks";
    }
    private static void Load()
    {
        GameFlowUI.PrepareVerification();SceneManager.LoadScene(Scenes[sceneIndex]);readyFrame=Time.frameCount+5;
    }
    private static void Require(bool condition,string reason)
    {if(!condition)throw new InvalidOperationException(Scenes[sceneIndex]+": "+reason);checks++;}
    private static void Invoke(object component,string method)=>component.GetType().GetMethod(method,Flags).Invoke(component,null);
    private static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!entered||!EditorApplication.isPlaying)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Scene check timed out");
            if(SceneManager.GetActiveScene().name!=Scenes[sceneIndex]||Time.frameCount<readyFrame){EditorApplication.QueuePlayerLoopUpdate();return;}
            GameFlowUI.PrepareVerification();Time.timeScale=0;
            typeof(QuestOneController).GetProperty("CinematicActive").SetValue(null,false);
            var player=UnityEngine.Object.FindAnyObjectByType<PlayerMovement2D>();Require(player!=null,"player missing");
            var rig=player.GetComponent<ModularStudentRig2D>();var source=player.GetComponent<SpriteRenderer>();
            var visuals=player.GetComponent<PrototypeVisuals2D>();
            Require(rig!=null&&visuals!=null,"rig/source component absent");
            Require(typeof(ModularStudentRig2D).GetField("visuals",Flags).GetValue(rig)==visuals,"Awake cached null animation source");
            Require(rig.IsDrawing&&source.forceRenderingOff,"normal gameplay still draws old whole-body model");
            var weapon=player.GetComponent<ModularWeaponRig2D>();var action=player.GetComponent<ModularPlayerAction2D>();
            var state=PrototypeRunState.GetOrCreate();var rootPosition=player.transform.position;var rootScale=player.transform.localScale;
            var female=FemaleStudentArt.Load();var body=Resources.Load<ModularStudentRigArt>("Characters/ModularStudentRigArt");
            var actionArt=Resources.Load<ModularPlayerActionArt>("Characters/ModularPlayerActionArt");
            var sheet=new Texture2D(1024,512,TextureFormat.RGBA32,false);
            try
            {
                for(int sex=0;sex<2;sex++)
                {
                    state.SetFemalePlayer(sex==1);rig.previewFreeHands=true;rig.freezePreview=true;rig.previewArmor=ModularStudentRig2D.PreviewArmor.None;
                    for(int d=0;d<4;d++)for(int a=1;a<=7;a++)for(int f=0;f<6;f++)
                    {
                        var face=(StudentFacing)d;rig.previewFacing=face;rig.previewAction=(ModularStudentRig2D.PreviewAction)a;rig.previewFrame=f;
                        rig.previewWeapon=a==4?ModularStudentRig2D.PreviewWeapon.MightySword:a==5?ModularStudentRig2D.PreviewWeapon.AirGun:ModularStudentRig2D.PreviewWeapon.None;
                        typeof(ModularStudentRig2D).GetField("clock",Flags).SetValue(rig,0f);
                        Invoke(rig,"LateUpdate");Invoke(weapon,"LateUpdate");Invoke(action,"LateUpdate");
                        Require(rig.IsDrawing&&source.forceRenderingOff,"old source visible in pose");
                        var expected=sex==1?female.Get(face).head:body.Get(face).head;
                        if(a==7&&f>0)expected=sex==1?female.Get(face).closedHead:actionArt.Get(face).closedHead;
                        Require(rig.BodyPart(1).sprite==expected,"incorrect character/defeat head");
                        Require(player.transform.position==rootPosition&&player.transform.localScale==rootScale,"visual animation moved/rescaled root");
                        if(a==1&&f==0){Capture(sheet,sex,d);renders++;}
                    }
                }
                sheet.Apply();File.WriteAllBytes("docs/art/task23-scene-fix-01/"+Scenes[sceneIndex]+".png",sheet.EncodeToPNG());
            }
            finally{UnityEngine.Object.DestroyImmediate(sheet);}
            log.AppendLine(Scenes[sceneIndex]+": actual player draws fresh modules, cached source valid; male/female x4directions x7actions x6phases checked. frame="+Time.frameCount);
            sceneIndex++;
            if(sceneIndex<Scenes.Length){Load();return;}
            log.AppendLine("PASS checks="+checks+", scene camera renders="+renders+", finalFrame="+Time.frameCount);
            File.WriteAllText(Report,log.ToString());entered=false;Time.timeScale=1;EditorApplication.isPlaying=false;
        }
        catch(Exception e)
        {
            log.AppendLine("FAIL "+e);File.WriteAllText(Report,log.ToString());entered=false;Time.timeScale=1;EditorApplication.isPlaying=false;
        }
    }
    private static void Capture(Texture2D sheet,int sex,int direction)
    {
        var player=UnityEngine.Object.FindAnyObjectByType<PlayerMovement2D>();
        var layers=new System.Collections.Generic.Dictionary<GameObject,int>();
        foreach(var r in player.GetComponentsInChildren<SpriteRenderer>()){layers[r.gameObject]=r.gameObject.layer;r.gameObject.layer=30;}
        var host=new GameObject("Temporary scene-player closeup camera");var camera=host.AddComponent<Camera>();
        camera.transform.position=player.transform.position+new Vector3(0,.06f,-10);camera.orthographic=true;camera.orthographicSize=.65f;
        camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.3f,.3f,.3f,1);
        var active=RenderTexture.active;var rt=new RenderTexture(256,256,24);
        var image=new Texture2D(256,256,TextureFormat.RGBA32,false);
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,256,256),0,0);image.Apply();sheet.SetPixels(direction*256,(1-sex)*256,256,256,image.GetPixels());}
        finally{camera.targetTexture=null;RenderTexture.active=active;foreach(var pair in layers)if(pair.Key!=null)pair.Key.layer=pair.Value;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(host);}
    }
}
