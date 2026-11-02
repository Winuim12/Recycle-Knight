if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)return "Direct-Play verification still running; check again.";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Game/Scenes/HCMUTHome.unity");
var logs=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.LogEntries");var method=logs.GetMethod("GetCountsByType",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);object[] counts={0,0,0};method.Invoke(null,counts);
var packages=new System.Collections.Generic.List<string>();foreach(var p in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages())if(p.name=="com.unity.ai.assistant"||p.name=="com.unity.pipeline"||p.name=="com.unity.ai.inference")packages.Add(p.name+"@"+p.version);
var report=new{playing=UnityEditor.EditorApplication.isPlaying,scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,dirty=UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty,errors=counts[0],warnings=counts[1],saveOverride=RecycleKnight.Prototype.GameSave.OverridePath,packages=packages};
System.IO.File.WriteAllText("docs/reports/project-refactor-2026-11-02/final-editor-state.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
return report;
