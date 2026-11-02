var scenes=new System.Collections.Generic.List<string>();foreach(var s in UnityEditor.EditorBuildSettings.scenes)if(s.enabled)scenes.Add(s.path);
var options=new UnityEditor.BuildPlayerOptions{scenes=scenes.ToArray(),locationPathName="Builds/Refactored/Windows-LZ4HC/RecycleKnight.exe",target=UnityEditor.BuildTarget.StandaloneWindows64,options=UnityEditor.BuildOptions.CompressWithLz4HC};
var report=UnityEditor.BuildPipeline.BuildPlayer(options);var summary=report.summary;
var result=new{result=summary.result.ToString(),bytes=summary.totalSize,mb=summary.totalSize/1000000.0,errors=summary.totalErrors,warnings=summary.totalWarnings,seconds=summary.totalTime.TotalSeconds,output=summary.outputPath,scenes=scenes};
System.IO.File.WriteAllText("docs/reports/project-refactor-2026-11-02/build.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
return result;
