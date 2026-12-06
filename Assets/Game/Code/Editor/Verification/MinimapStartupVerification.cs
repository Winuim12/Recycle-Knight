using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using RecycleKnight.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class MinimapStartupVerification
{
    const string Key="RecycleKnight.MinimapStartupCheck.";
    static readonly string[] Scenes={"PrototypeMap","PrototypeMap2","FinalBoss","HCMUTHome"};
    static double ready;
    static bool collecting;
    static bool neutralized;
    static MinimapStartupVerification(){EditorApplication.update+=Update;EditorApplication.playModeStateChanged+=Changed;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void PrepareIsolatedRuntime()
    {
        if(!SessionState.GetBool(Key+"Active",false))return;
        RecyclingDebugTools.BeginIsolatedSession();GameFlowUI.PrepareVerification();
        var guidance=PrototypeRunState.GetOrCreate().Guidance;
        guidance.tutorialDone=true;guidance.arrived=true;guidance.briefed=true;
    }
    public static string Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)return "Requires clean Edit mode.";
        SessionState.SetString(Key+"Original",SceneManager.GetActiveScene().path);
        SessionState.SetInt(Key+"Index",0);SessionState.SetBool(Key+"Active",true);
        Directory.CreateDirectory("tmp/minimap-startup/results");
        File.WriteAllText("tmp/minimap-startup/results/checks.txt","");
        return "Started four isolated production-scene direct-Play checks.";
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key+"Active",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {
            RecyclingDebugTools.BeginIsolatedSession();GameFlowUI.PrepareVerification();
            // This check isolates the HUD from intentional first-visit dialogue/cinematics.
            var guidance=PrototypeRunState.GetOrCreate().Guidance;
            guidance.tutorialDone=true;guidance.arrived=true;guidance.briefed=true;
            ready=EditorApplication.timeSinceStartup+1;collecting=true;neutralized=false;
        }
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetInt(Key+"Index",SessionState.GetInt(Key+"Index",0)+1);
            ready=EditorApplication.timeSinceStartup+.3;
        }
    }
    static void Update()
    {
        if(!SessionState.GetBool(Key+"Active",false)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        int index=SessionState.GetInt(Key+"Index",0);
        if(EditorApplication.isPlaying)
        {
            if(!collecting||EditorApplication.timeSinceStartup<ready)return;
            if(!neutralized)
            {
                // Some first-visit controllers begin before EnteredPlayMode is delivered.
                // Cancel them only in this disposable test, then allow a fresh repaint.
                neutralized=true;
                foreach(var tutorial in UnityEngine.Object.FindObjectsByType<MapOneTutorial2D>())
                {tutorial.StopAllCoroutines();tutorial.enabled=false;}
                foreach(var home in UnityEngine.Object.FindObjectsByType<QuestOneHome2D>())
                    UnityEngine.Object.Destroy(home);
                QuestDialogueUI.Cancel();GameFlowUI.PrepareVerification();
                ready=EditorApplication.timeSinceStartup+.5;return;
            }
            collecting=false;
            GameFlowUI.PrepareVerification();
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var maps=UnityEngine.Object.FindObjectsByType<MiniMapHUD2D>();
            var map=maps.Length==1?maps[0]:null;
            var terrain=map!=null?map.GetType().GetField("terrain",flags).GetValue(map) as Texture2D:null;
            var player=map!=null?map.GetType().GetField("player",flags).GetValue(map) as Component:null;
            var recorded=map!=null?(Scene)map.GetType().GetField("scene",flags).GetValue(map):default;
            int drawn=map!=null?(int)map.GetType().GetField("lastDrawnFrame",flags).GetValue(map):-1;
            bool ok=map!=null&&terrain!=null&&player!=null&&recorded==SceneManager.GetActiveScene()&&player.gameObject.scene==recorded&&!GameFlowUI.IsBlockingGameplay&&Time.timeScale>0&&drawn>0;
            string result=(ok?"PASS":"FAIL")+" "+Scenes[index]+" maps="+maps.Length+" terrain="+(terrain!=null?terrain.width+"x"+terrain.height:"null")+" player="+(player!=null?player.name:"null")+" blocking="+GameFlowUI.IsBlockingGameplay+" lastDrawnFrame="+drawn;
            File.AppendAllText("tmp/minimap-startup/results/checks.txt",result+Environment.NewLine);
            EditorApplication.isPlaying=false;
            return;
        }
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.timeSinceStartup<ready)return;
        if(index>=Scenes.Length)
        {
            SessionState.SetBool(Key+"Active",false);
            string original=SessionState.GetString(Key+"Original","");
            if(!string.IsNullOrEmpty(original))EditorSceneManager.OpenScene(original);
            File.WriteAllText("tmp/minimap-startup/results/done.txt","Finished; restored original Edit scene.");
            return;
        }
        EditorSceneManager.OpenScene("Assets/Game/Scenes/"+Scenes[index]+".unity");
        EditorApplication.isPlaying=true;
    }
}
