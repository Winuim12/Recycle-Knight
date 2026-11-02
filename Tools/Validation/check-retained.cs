if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)throw new System.Exception("Stop Play first.");
var rows=Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText("docs/reports/project-refactor-2026-11-02/migration.json"));
var archived=Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText("ReviewForDeletion/manifest.json"));
var archivedGuids=new System.Collections.Generic.HashSet<string>();foreach(var r in archived)archivedGuids.Add((string)r["guid"]);
int retained=0,retired=0,objects=0;var errors=new System.Collections.Generic.List<string>();
foreach(var row in rows)
{
 string guid=(string)row["guid"],path=(string)row["newPath"],actual=UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
 if(archivedGuids.Contains(guid)){retired++;if(!string.IsNullOrEmpty(actual)&&!string.IsNullOrEmpty(UnityEditor.AssetDatabase.AssetPathToGUID(actual,UnityEditor.AssetPathToGUIDOptions.OnlyExistingAssets)))errors.Add("Retired GUID still imported: "+actual);}
 else{retained++;if(actual!=path)errors.Add("Retained GUID/path mismatch: "+path+" -> "+actual);}
}
foreach(var s in UnityEditor.EditorBuildSettings.scenes)
{
 if(!s.enabled)continue;
 var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(s.path);
 foreach(var root in scene.GetRootGameObjects())foreach(var tr in root.GetComponentsInChildren<Transform>(true))
 {
  objects++;int missing=UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
  if(missing>0)errors.Add(scene.name+"/"+tr.name+": "+missing+" missing scripts");
  foreach(var component in tr.GetComponents<Component>())
  {
   if(component==null)continue;var so=new UnityEditor.SerializedObject(component);var property=so.GetIterator();
   while(property.NextVisible(true))if(property.propertyType==UnityEditor.SerializedPropertyType.ObjectReference&&property.objectReferenceValue==null&&property.objectReferenceInstanceIDValue!=0)
    errors.Add(scene.name+"/"+tr.name+"."+property.propertyPath+": unresolved reference");
  }
 }
}
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Game/Scenes/HCMUTHome.unity");
var report=new{retainedOriginalGuids=retained,archivedOriginalGuids=retired,sceneObjectsChecked=objects,errors=errors};
System.IO.File.WriteAllText("docs/reports/project-refactor-2026-11-02/final-reference-check.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
return report;
