using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class CleanupRestoration2D : MonoBehaviour
    {
        private ProceduralCleanupMap2D map;
        public float Displayed { get; private set; }
        private readonly List<Vector2> cleaned = new List<Vector2>();
        private CleanupRestorableProp2D[] props;
        private CleanupPollutionDecoration2D[] litter;
        private float nextRefresh;
        public void Initialize(ProceduralCleanupMap2D owner)
        {
            map = owner;
            props = owner.GetComponentsInChildren<CleanupRestorableProp2D>();
            litter = owner.GetComponentsInChildren<CleanupPollutionDecoration2D>();
            owner.Progress.CleanupAt += Cleaned;
        }
        private void Cleaned(Vector2 position) => cleaned.Add(position);
        private void OnDestroy() { if (map != null && map.Progress != null) map.Progress.CleanupAt -= Cleaned; }
        private void Update()
        {
            if (map == null || map.Progress == null || map.Layout == null) return;
            Displayed = Mathf.MoveTowards(Displayed, map.Progress.Restoration, Time.deltaTime * 0.22f);
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + 0.1f;
            for (int y = 0; y < 28; y++) for (int x = 0; x < 36; x++)
            {
                var cell = new Vector3Int(x - 18, y - 14, 0);
                var value = Local(new Vector2(cell.x + 0.5f, cell.y + 0.5f));
                var color = map.Dirty.GetColor(cell); color.a = 1 - value; map.Dirty.SetColor(cell, color);
            }
            foreach (var prop in props) prop.SetRestoration(Local(prop.transform.position));
            foreach (var patch in litter)
            {
                var sr = patch.GetComponent<SpriteRenderer>(); sr.color = new Color(1, 1, 1, 1 - Local(patch.transform.position));
            }
        }
        private float Local(Vector2 position)
        {
            if (Displayed >= 0.999f) return 1;
            float local = Displayed;
            foreach (var point in cleaned)
                local = Mathf.Max(local, Displayed + Mathf.Clamp01(1 - Vector2.Distance(point, position) / 3f) * Mathf.Min(0.35f, Displayed));
            return Mathf.Clamp(local, 0, 0.97f);
        }
        private void OnGUI()
        {
            if (!GameplayDebugOverlay.ShowMapStatistics||GameFlowUI.IsBlockingGameplay||map == null || map.Layout == null) return;
            var scale = Mathf.Max(0.01f, Mathf.Min(Screen.width / 960f, Screen.height / 540f));
            var old = GUI.matrix; GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            var panel=new Rect(12,Screen.height/scale-72,248,60);PixelUITheme.Panel(panel);
            GameLocalization.Label(new Rect(panel.x+10,panel.y+8,panel.width-20,panel.height-16),"Restored " + Mathf.FloorToInt(Displayed * 100) + "%\nSeed " + map.Layout.Seed,PixelUITheme.Label(14,true));
            GUI.matrix = old;
        }
    }
    public sealed class CleanupPollutionDecoration2D : MonoBehaviour { }
}
