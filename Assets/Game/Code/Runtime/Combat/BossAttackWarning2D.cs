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
        private static readonly Color Red=new Color(.95f,.15f,.25f,1);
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
        public void Slam(Vector2 centre,float radius,float phase)
        {
            Begin();phase=Mathf.Clamp01(phase);float pulse=.78f+.22f*Mathf.Sin(phase*Mathf.PI*4);
            const int segments=48;
            for(int i=0;i<segments;i++)
            {
                float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;
                var da=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var db=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                Triangle(centre,centre+da*radius,centre+db*radius,Alpha(Red,.12f+phase*.10f));
                // Fixed damage boundary; contrasting segments and interior cracks distinguish slam from a beam lane.
                Quad(centre+da*(radius-.14f),centre+da*radius,centre+db*radius,centre+db*(radius-.14f),Alpha(i%4==0?Color.white:Red,pulse));
                float inner=radius*(.82f-.55f*phase);
                Quad(centre+da*(inner-.035f),centre+da*inner,centre+db*inner,centre+db*(inner-.035f),Alpha(Color.white,.45f));
            }
            for(int i=0;i<6;i++)
            {
                float a=(i*60+15)*Mathf.Deg2Rad;var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var side=new Vector2(-direction.y,direction.x);
                var start=centre+direction*radius*.32f;var bend=centre+direction*radius*.62f+side*.16f;var end=centre+direction*radius*.9f;
                Strip(start,bend,.045f,Alpha(Red,.55f));Strip(bend,end,.045f,Alpha(Color.white,.45f));
            }
            Finish();
        }
        public void Lane(Vector2 origin,Vector2 end,float width,float phase,bool beam)
        {
            Begin();var offset=end-origin;float length=offset.magnitude;if(length<.01f){Hide();return;}
            var direction=offset/length;var side=new Vector2(-direction.y,direction.x);float half=width*.5f;
            phase=Mathf.Clamp01(phase);var accent=beam?Violet:Cyan;
            Strip(origin,end,width,Alpha(accent,.12f+.10f*phase));
            if(beam)
            {
                // Rails and striped fill remain inside the exact damaging beam width.
                float rail=.045f;
                Strip(origin+side*(half-rail*.5f),end+side*(half-rail*.5f),rail,Alpha(Color.white,.7f));
                Strip(origin-side*(half-rail*.5f),end-side*(half-rail*.5f),rail,Alpha(Violet,.9f));
                for(float d=.15f;d<length-.35f;d+=.7f)
                    Quad(origin+direction*d+side*half,origin+direction*(d+.12f)+side*half,
                        origin+direction*(d+.34f)-side*half,origin+direction*(d+.22f)-side*half,
                        Alpha(Color.white,.30f+.35f*phase));
            }
            else
            {
                // Cyan dashes show the committed straight flight paths; white arrowheads show travel direction.
                for(float d=0;d<length;d+=.7f)
                    Strip(origin+direction*d,origin+direction*Mathf.Min(length,d+.4f),width,Alpha(Cyan,.7f+.25f*phase));
                for(float d=.9f;d<length-.2f;d+=1.8f)
                {
                    var tip=origin+direction*d;
                    Triangle(tip,tip-direction*.25f+side*half*.85f,tip-direction*.25f-side*half*.85f,Alpha(Color.white,.95f));
                }
            }
            Strip(end-direction*Mathf.Min(.06f,length),end,width,Alpha(Color.white,.9f));
            Finish();
        }
        private void OnDisable()=>Hide();
        private void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
}
