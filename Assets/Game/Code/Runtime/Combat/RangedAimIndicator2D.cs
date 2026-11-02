using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class RangedAimIndicator2D : MonoBehaviour
    {
        private const float Dash=.18f, Step=.30f;
        private readonly LineRenderer[] dashes=new LineRenderer[64];
        private readonly LineRenderer[] endpoint=new LineRenderer[2];
        public void Initialize(SpriteRenderer source)
        {
            for(int i=0;i<dashes.Length;i++)
            {
                var line=RangedEnemy2D.CreateWarning(transform,source,"Cyan aim dash "+i);
                line.startWidth=line.endWidth=.065f;
                line.startColor=line.endColor=new Color(.1f,.85f,1f,.9f);dashes[i]=line;
            }
            for(int i=0;i<2;i++)
            {
                var line=RangedEnemy2D.CreateWarning(transform,source,"White aim endpoint "+i);
                line.startWidth=line.endWidth=.045f;line.startColor=line.endColor=Color.white;endpoint[i]=line;
            }
        }
        public void Show(Vector2 origin,Vector2 direction,float range,int sortingOrder)
        {
            direction=direction.normalized;float distance=range;
            // Same swept radius as acid shots; cover clips the visible path.
            foreach(var hit in Physics2D.CircleCastAll(origin,.14f,direction,range))
            {
                if(hit.collider.isTrigger||hit.transform.IsChildOf(transform)||hit.collider.GetComponentInParent<PlayerHealth2D>()!=null)continue;
                distance=Mathf.Min(distance,hit.distance);
            }
            for(int i=0;i<dashes.Length;i++)
            {
                var line=dashes[i];if(line==null)continue;
                float from=i*Step;line.enabled=from<distance;
                if(!line.enabled)continue;
                line.sortingOrder=sortingOrder;
                line.SetPosition(0,origin+direction*from);line.SetPosition(1,origin+direction*Mathf.Min(distance,from+Dash));
            }
            var point=origin+direction*distance;
            for(int i=0;i<2;i++)
            {
                var line=endpoint[i];if(line==null)continue;
                line.enabled=distance>.05f;line.sortingOrder=sortingOrder+1;
                var offset=i==0?Vector2.right*.095f:Vector2.up*.095f;
                line.SetPosition(0,point-offset);line.SetPosition(1,point+offset);
            }
        }
        public void Hide()
        {
            foreach(var line in dashes)if(line!=null)line.enabled=false;
            foreach(var line in endpoint)if(line!=null)line.enabled=false;
        }
        private void OnDisable()=>Hide();
    }
}
