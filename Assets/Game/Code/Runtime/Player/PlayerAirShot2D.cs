using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class PlayerAirShot2D : MonoBehaviour
    {
        private Transform owner;
        private Vector2 direction;
        private int damage;
        private float remaining=8;
        private const float Speed=12,Radius=.1f;
        public static void Spawn(Transform owner,Vector2 direction,int damage)
        {
            var go=new GameObject("Compressed air impact");go.transform.position=owner.position;
            var shot=go.AddComponent<PlayerAirShot2D>();shot.owner=owner;shot.direction=direction.normalized;shot.damage=damage;
            var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=2;
            line.SetPosition(0,Vector3.zero);line.SetPosition(1,-(Vector3)shot.direction*.22f);line.startWidth=.12f;line.endWidth=.025f;
            line.sharedMaterial=owner.GetComponent<SpriteRenderer>().sharedMaterial;
            line.startColor=Color.white;line.endColor=new Color(.4f,.9f,1,.2f);line.sortingOrder=owner.GetComponent<SpriteRenderer>().sortingOrder+5;
        }
        private void FixedUpdate()
        {
            if(GameFlowUI.IsBlockingGameplay)return;
            if(owner==null||(owner.GetComponent<PlayerHealth2D>()?.IsDefeated??false)){Destroy(gameObject);return;}
            float distance=Mathf.Min(remaining,Speed*Time.fixedDeltaTime);
            foreach(var hit in Physics2D.CircleCastAll(transform.position,Radius,direction,distance))
            {
                var c=hit.collider;if(c.isTrigger||c.transform.IsChildOf(owner))continue;
                var target=c.GetComponentInParent<TargetHealth2D>();
                if(target!=null)target.TakeDamage(damage);
                WeaponSlashEffect2D.Puff(owner,hit.point);
                Destroy(gameObject);return;
            }
            transform.position+=(Vector3)(direction*distance);remaining-=distance;
            if(remaining<=0)Destroy(gameObject);
        }
    }
}
