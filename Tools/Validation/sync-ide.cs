if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)return "Stop Play before syncing IDE files.";
object editor=null;
foreach(var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
{
 var type=assembly.GetType("Unity.CodeEditor.CodeEditor");if(type==null)continue;
 var property=type.GetProperty("CurrentEditor",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public);
 if(property!=null)editor=property.GetValue(null);break;
}
if(editor==null)return "External code editor integration not available; Unity can regenerate project files from Preferences.";
editor.GetType().GetMethod("SyncAll").Invoke(editor,null);
return "Regenerated IDE project files for the new code paths without opening an editor window.";
