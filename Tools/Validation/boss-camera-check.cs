// Focused, reversible Edit-mode regression. Uses the compiled BossArena2D camera logic.
// No campaign state, production scene edits or gameplay objects are retained.
var originalCameras = new System.Collections.Generic.List<Camera>();
foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>())
    if (c.enabled && c.CompareTag("MainCamera")) originalCameras.Add(c);
var root = new GameObject("Temporary boss camera regression");
var results = new System.Collections.Generic.List<object>();
bool passed = true;
try
{
    foreach (var c in originalCameras) c.enabled = false;
    var camera = root.AddComponent<Camera>();
    root.tag = "MainCamera";
    camera.orthographic = true;
    root.transform.position = new Vector3(0, 0, -10);
    var target = new GameObject("Target"); target.transform.SetParent(root.transform, false);
    var arena = root.AddComponent<RecycleKnight.Prototype.BossArena2D>();
    arena.cameraTarget = target.transform;
    arena.cameraSmoothTime = 0;
    var tick = typeof(RecycleKnight.Prototype.BossArena2D).GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    foreach (float aspect in new[] {16f / 9f, 1f, 9f / 16f})
    foreach (var position in new[] {Vector3.zero, new Vector3(-12,-12,0),new Vector3(12,-12,0),new Vector3(-12,12,0),new Vector3(12,12,0)})
    {
        camera.aspect = aspect;
        target.transform.position = position;
        tick.Invoke(arena, null);
        bool full = camera.rect == new Rect(0,0,1,1);
        float halfY=camera.orthographicSize, halfX=halfY*camera.aspect;
        var p=camera.transform.position; var b=arena.Bounds;
        bool inside = p.x-halfX>=b.xMin-.001f && p.x+halfX<=b.xMax+.001f &&
                      p.y-halfY>=b.yMin-.001f && p.y+halfY<=b.yMax+.001f;
        bool zoom = Mathf.Abs(halfY-Mathf.Max(arena.cameraHalfHeight,4.5f/aspect))<.001f;
        passed &= full && inside && zoom;
        results.Add(new {aspect, target=position.ToString(), fullViewport=full, insideArena=inside, preservedZoom=zoom});
    }
}
finally
{
    UnityEngine.Object.DestroyImmediate(root);
    foreach (var c in originalCameras) if(c!=null)c.enabled=true;
}
return new {passed, scenarios=results.Count, results};

