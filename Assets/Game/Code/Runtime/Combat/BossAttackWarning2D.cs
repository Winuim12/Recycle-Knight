using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Ground anticipation artwork only. All dimensions/origins come from the committed attack.
    public sealed class BossAttackWarning2D : MonoBehaviour
    {
        private readonly List<Vector3> vertices=new List<Vector3>(2048);
        private readonly List<Color> colors=new List<Color>(2048);
        private readonly List<int> triangles=new List<int>(3072);
        private Mesh mesh;
        private MeshRenderer visual;
        private static readonly Color Red=new Color(1f,.44f,.48f,1);
        private static readonly Color Cyan=new Color(.12f,.88f,1,1);
        private static readonly Color Violet=new Color(.72f,.35f,1,1);
        public static BossAttackWarning2D Create(Transform owner,string label,int order)
        {
            var go=new GameObject(label);go.transform.SetParent(owner,false);
            var warning=go.AddComponent<BossAttackWarning2D>();
            warning.mesh=new Mesh{name=label+" geometry"};warning.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=warning.mesh;
            warning.visual=go.AddComponent<MeshRenderer>();
            warning.visual.sharedMaterial=GameAssets.Load<Material>("BossWarningGround");
            var source=owner.GetComponent<SpriteRenderer>();
            if(source!=null)warning.visual.sortingLayerID=source.sortingLayerID;
            warning.visual.sortingOrder=order;warning.visual.enabled=false;return warning;
        }
        private static Color Alpha(Color color,float alpha){color.a=alpha;return color;}
        private void Begin(){vertices.Clear();colors.Clear();triangles.Clear();}
        private void Triangle(Vector2 a,Vector2 b,Vector2 c,Color color)
        {
            int start=vertices.Count;
            vertices.Add(transform.InverseTransformPoint(a));vertices.Add(transform.InverseTransformPoint(b));vertices.Add(transform.InverseTransformPoint(c));
            colors.Add(color);colors.Add(color);colors.Add(color);triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
        }
        private void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {Triangle(a,b,c,color);Triangle(a,c,d,color);}
        private void Strip(Vector2 a,Vector2 b,float width,Color color)
        {
            var direction=(b-a).normalized;var normal=new Vector2(-direction.y,direction.x)*width*.5f;
            Quad(a+normal,b+normal,b-normal,a-normal,color);
        }
        private void Finish()
        {
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0,true);
            visual.enabled=vertices.Count>0;
        }
        public void Hide(){if(visual!=null)visual.enabled=false;}
        public void Slam(Vector2 centre, float radius, float stroke, float opacity)
        {
            Begin();
            const int segments = 96;
            float innerRadius = Mathf.Max(0f, radius - stroke);
            var color = Alpha(Red, opacity);
            for (int i = 0; i < segments; i++)
            {
                float a = i * 2f * Mathf.PI / segments;
                float b = (i + 1) * 2f * Mathf.PI / segments;
                var da = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var db = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                Quad(centre + da * innerRadius, centre + da * radius,
                    centre + db * radius, centre + db * innerRadius, color);
            }
            Finish();
        }

        public void Fan(Vector2 origin, Vector2 aim, Rect bounds, float spread, float reach,
            float stroke, float fillOpacity, float boundaryOpacity)
        {
            Begin();
            float startAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg - spread * .5f;
            int segments = Mathf.Max(1, Mathf.CeilToInt(spread / 3f));
            var first = FanEnd(origin, bounds, startAngle, reach);
            var previous = first;
            var fill = Alpha(Cyan, fillOpacity);
            for (int i = 1; i <= segments; i++)
            {
                var next = FanEnd(origin, bounds, startAngle + spread * i / segments, reach);
                Triangle(origin, previous, next, fill);
                previous = next;
            }

            var boundary = Alpha(Cyan, boundaryOpacity);
            AddDashes(origin, first, stroke, boundary);
            if (spread > 0f) AddDashes(origin, previous, stroke, boundary);
            Finish();
        }

        private static Vector2 FanEnd(Vector2 origin, Rect bounds, float angle, float reach) =>
            origin + Vector2.ClampMagnitude(BossBeam2D.RayEnd(bounds, origin, angle) - origin, reach);

        private void AddDashes(Vector2 origin, Vector2 end, float stroke, Color color)
        {
            var offset = end - origin;
            float length = offset.magnitude;
            if (length < .01f) return;
            var direction = offset / length;
            for (float distance = 0f; distance < length; distance += .7f)
                Strip(origin + direction * distance,
                    origin + direction * Mathf.Min(length, distance + .4f), stroke, color);
        }

        public void BeamEdges(Vector2 origin, Vector2 end, float beamWidth, float stroke, float opacity)
        {
            Begin();
            var offset = end - origin;
            if (offset.sqrMagnitude < .0001f) { Hide(); return; }
            stroke = Mathf.Min(stroke, beamWidth * .5f);
            var direction = offset.normalized;
            var edge = new Vector2(-direction.y, direction.x) * ((beamWidth - stroke) * .5f);
            var color = Alpha(Violet, opacity);
            Strip(origin + edge, end + edge, stroke, color);
            Strip(origin - edge, end - edge, stroke, color);
            Finish();
        }
        private void OnDisable()=>Hide();
        private void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
}
