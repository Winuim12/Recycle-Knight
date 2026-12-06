var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var stations=new System.Collections.Generic.List<object>();
foreach(var station in UnityEngine.Object.FindObjectsByType<RecycleKnight.Prototype.HomeStation2D>(UnityEngine.FindObjectsInactive.Include))
{
 var player=station.GetType().GetField("player",flags).GetValue(station) as UnityEngine.Component;
 stations.Add(new{kind="recycling",name=station.name,enabled=station.enabled,active=station.gameObject.activeInHierarchy,scene=station.gameObject.scene.name,position=station.transform.position.ToString(),player=player?.name,playerPosition=player!=null?(object)player.transform.position.ToString():null,priority=UnityEditor.EditorApplication.isPlaying?(object)station.HasInteractionPriority:null,art=station.GetType().GetField("art",flags).GetValue(station)!=null,components=System.Array.ConvertAll(station.GetComponents<UnityEngine.Component>(),c=>c!=null?c.GetType().Name:"MISSING")});
}
foreach(var station in UnityEngine.Object.FindObjectsByType<RecycleKnight.Prototype.CraftingStation2D>(UnityEngine.FindObjectsInactive.Include))
{
 var player=station.GetType().GetField("player",flags).GetValue(station) as UnityEngine.Component;
 stations.Add(new{kind="crafting",name=station.name,enabled=station.enabled,active=station.gameObject.activeInHierarchy,scene=station.gameObject.scene.name,position=station.transform.position.ToString(),interaction=station.InteractionPoint.ToString(),player=player?.name,playerPosition=player!=null?(object)player.transform.position.ToString():null,priority=UnityEditor.EditorApplication.isPlaying?(object)station.HasInteractionPriority:null,art=station.GetType().GetField("art",flags).GetValue(station)!=null,components=System.Array.ConvertAll(station.GetComponents<UnityEngine.Component>(),c=>c!=null?c.GetType().Name:"MISSING")});
}
var art=RecycleKnight.Prototype.RecyclingStationArt.Load();var craft=RecycleKnight.Prototype.CraftingArt.Load();
var visuals=new System.Collections.Generic.List<object>();foreach(var station in UnityEngine.Object.FindObjectsByType<RecycleKnight.Prototype.CraftingStationVisual2D>(UnityEngine.FindObjectsInactive.Include))visuals.Add(new{name=station.name,artwork=station.artwork?.name,sprite=station.artwork?.sprite?.name,openSprite=station.openSprite?.name,closedSprite=station.closedSprite?.name});
var result=new{playing=UnityEditor.EditorApplication.isPlaying,scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,blocking=RecycleKnight.Prototype.GameFlowUI.IsBlockingGameplay,stations=stations,worldForge=visuals,recycleArt=art!=null,binTexture=art?.bins?.name,bagTexture=art?.bag?.name,trashTexture=art?.trash?.name,craftArt=craft!=null,materials=craft?.materials?.name,components=craft?.components?.name};
System.IO.Directory.CreateDirectory("docs/reports/station-regression-2026-11-02");System.IO.File.WriteAllText("docs/reports/station-regression-2026-11-02/initial.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;

