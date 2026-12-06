using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class BossBeam2D : MonoBehaviour
    {
        public const float Width=0.8f;
        public bool Active {get;private set;}
        public bool Damaging {get;private set;}
        public float Angle {get;private set;}
        public Vector2 Origin {get;private set;}
        private Rect bounds;private PlayerHealth2D player;private BossArt art;
        private float nextHit,age;
        private float warningStroke, warningOpacity;
        private readonly SpriteRenderer[] bodies=new SpriteRenderer[5],tips=new SpriteRenderer[5];
        private readonly BossAttackWarning2D[] warnings=new BossAttackWarning2D[5];
        private SpriteRenderer source;
        public static Vector2 RayEnd(Rect rect,Vector2 origin,float degrees)
        {
            var d=new Vector2(Mathf.Cos(degrees*Mathf.Deg2Rad),Mathf.Sin(degrees*Mathf.Deg2Rad));
            float tx=Mathf.Abs(d.x)<0.00001f?float.PositiveInfinity:((d.x>0?rect.xMax:rect.xMin)-origin.x)/d.x;
            float ty=Mathf.Abs(d.y)<0.00001f?float.PositiveInfinity:((d.y>0?rect.yMax:rect.yMin)-origin.y)/d.y;
            return origin+d*Mathf.Max(0,Mathf.Min(tx,ty));
        }
        public void Begin(PlayerHealth2D target, Rect arena, Vector2 origin, float angle,
            float stroke = .06f, float opacity = .40f)
        {
            warningStroke = stroke;
            warningOpacity = opacity;
            if(source==null)CreateVisuals();player=target;bounds=arena;Origin=origin;Angle=angle;age=0;nextHit=0;Active=true;Damaging=false;Render();
        }
        private SpriteRenderer Visual(string label)
        {
            var go=new GameObject(label);go.transform.SetParent(transform,false);var sr=go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial=art.shared.material;sr.sortingOrder=-1500;return sr;
        }
        private void CreateVisuals()
        {
            art=BossArt.Load();source=Visual("Wheel source");
            for(int i=0;i<5;i++)
            {
                bodies[i]=Visual("Beam body "+i);bodies[i].drawMode=SpriteDrawMode.Tiled;
                tips[i]=Visual("Beam tip "+i);warnings[i]=BossAttackWarning2D.Create(transform,"Wheel warning rails "+i,-1499);
            }
        }
        public void Tick(float delta,bool damaging,float angle)
        {
            if(!Active||GameFlowUI.IsBlockingGameplay||delta<=0)return;
            if(player==null||player.IsDefeated){Stop();return;}
            Damaging=damaging;Angle=angle;age+=delta;nextHit-=delta;Render();
            if(!Damaging||nextHit>0)return;
            var collider=player.GetComponent<Collider2D>();
            for(int i=0;i<5;i++)if(Touches(collider,i))
            {nextHit=0.75f;player.TakeDamage(10,GetComponent<TargetHealth2D>());break;}
        }
        public bool Touches(Collider2D collider,int ray)
        {
            if(collider==null)return false;
            // Collider2D.Cast tests the actual player shape against a thin segment box.
            var end=RayEnd(bounds,Origin,Angle+ray*72f);var d=end-Origin;float length=d.magnitude;
            var hits=Physics2D.OverlapBoxAll((Origin+end)*0.5f,new Vector2(length,Width),Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            foreach(var hit in hits)if(hit==collider)return true;return false;
        }
        private void Render()
        {
            int pulse=(int)(age*10)%2;source.enabled=Active&&Damaging;source.sprite=art.Effect(3,pulse);source.transform.position=Origin;
            source.color=Color.white;
            for(int i=0;i<5;i++)
            {
                float angle=Angle+i*72;var end=RayEnd(bounds,Origin,angle);float length=Vector2.Distance(Origin,end);
                var body=bodies[i];body.enabled=Active&&Damaging;body.sprite=art.Effect(3,2+pulse);
                body.transform.SetPositionAndRotation((Origin+end)*0.5f,Quaternion.Euler(0,0,angle));body.size=new Vector2(length,Width);
                tips[i].enabled=Active&&Damaging;tips[i].sprite=art.Effect(3,4+pulse);
                tips[i].transform.SetPositionAndRotation(end-(end-Origin).normalized*(Width*.5f),Quaternion.Euler(0,0,angle));
                if(Active&&!Damaging)warnings[i].BeamEdges(Origin,end,Width,warningStroke,warningOpacity);
                else warnings[i].Hide();
            }
        }
        public void Stop()
        {
            Active=Damaging=false;if(source!=null)source.enabled=false;
            for(int i=0;i<5;i++){if(bodies[i]!=null)bodies[i].enabled=false;if(tips[i]!=null)tips[i].enabled=false;if(warnings[i]!=null)warnings[i].Hide();}
        }
        private void OnDisable()=>Stop();
    }
}
