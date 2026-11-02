using UnityEngine;

namespace RecycleKnight.Prototype
{
    // A swept projectile: walls are tested before damage, even at low frame rates.
    public sealed class EnemyProjectile2D : MonoBehaviour
    {
        private Transform owner;
        private PlayerHealth2D player;
        private Vector2 velocity;
        private int damage;
        private float remainingLife;
        public const float Radius = 0.14f;
        private bool resolved,acid,bossScrap;
        private float age;
        private Map2CleanupArt art;
        private SpriteRenderer visual;
        public bool IsAcid=>acid;
        public Vector2 Direction=>velocity.normalized;

        public static void Spawn(Transform source, PlayerHealth2D target, Vector2 direction,
            float speed, int damage, Color color)
        {
            bool isAcid=source.GetComponent<RangedMonsterVisual2D>()!=null;
            var boss=source.GetComponent<BossEnemy2D>();
            Vector2 origin=isAcid?source.GetComponent<RangedMonsterVisual2D>().Muzzle:boss!=null?boss.Muzzle:(Vector2)source.position;
            if(isAcid)
                foreach(var hit in Physics2D.LinecastAll(source.position,origin))
                {
                    if(hit.collider.isTrigger||hit.transform.IsChildOf(source))continue;
                    hit.collider.GetComponentInParent<PlayerHealth2D>()?.TakeDamage(damage,source.GetComponent<TargetHealth2D>());
                    AcidEffect2D.Impact(hit.point);return;
                }
            var shot = new GameObject(isAcid?"Enemy Acid Projectile":"Enemy Scrap Projectile");
            shot.transform.position = origin;
            var visual = shot.AddComponent<SpriteRenderer>();
            var sourceVisual = source.GetComponent<SpriteRenderer>();
            if (sourceVisual != null)
            {
                visual.sprite = sourceVisual.sprite;
                visual.sharedMaterial = sourceVisual.sharedMaterial;
                visual.sortingLayerID = sourceVisual.sortingLayerID;
                visual.sortingOrder = sourceVisual.sortingOrder + 2;
            }
            shot.transform.localScale = Vector3.one * (isAcid?1f:0.28f);
            visual.color = isAcid?Color.white:color;
            var projectile = shot.AddComponent<EnemyProjectile2D>();
            projectile.owner = source;
            projectile.player = target;
            projectile.velocity = direction.normalized * speed;
            projectile.damage = damage;
            projectile.remainingLife = 4f;
            projectile.acid=isAcid;projectile.visual=visual;
            projectile.bossScrap=boss!=null&&BossArt.Load()!=null;
            if(projectile.bossScrap)
            {
                visual.sprite=BossArt.Load().Effect(1,0);visual.color=Color.white;shot.transform.localScale=Vector3.one;
                shot.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            }
            if(isAcid)
            {
                projectile.art=Map2CleanupArt.Load();visual.sprite=projectile.art.Effect(0,0);
                shot.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            }
        }

        private void FixedUpdate()
        {
            if (resolved || GameFlowUI.IsBlockingGameplay) return;
            if (owner == null || player == null || player.IsDefeated ||
                !owner.gameObject.activeInHierarchy || (remainingLife -= Time.fixedDeltaTime) <= 0f)
            {
                resolved=true;Destroy(gameObject);
                return;
            }
            var distance = velocity.magnitude * Time.fixedDeltaTime;
            foreach (var hit in Physics2D.CircleCastAll(transform.position, Radius, velocity.normalized, distance))
            {
                if (hit.collider.isTrigger || hit.collider.transform.IsChildOf(owner)) continue;
                var hitPlayer = hit.collider.GetComponentInParent<PlayerHealth2D>();
                if (hitPlayer != null) hitPlayer.TakeDamage(damage,owner.GetComponent<TargetHealth2D>());
                resolved=true;
                if(acid)AcidEffect2D.Impact(hit.point);
                if(bossScrap)BossEffect2D.Spawn(hit.point,2);
                if(visual!=null)visual.enabled=false;
                Destroy(gameObject);
                return;
            }
            transform.position += (Vector3)(velocity * Time.fixedDeltaTime);
        }
        private void Update()
        {
            if(resolved)return;
            if(bossScrap)
            {
                age+=Time.deltaTime;visual.sprite=BossArt.Load().Effect(1,(int)(age*10)%6);
                visual.sortingOrder=Mathf.RoundToInt(-transform.position.y*100)+5;return;
            }
            if(!acid)return;
            age+=Time.deltaTime;visual.sprite=art.Effect(0,(int)(age*10)%4);
            visual.sortingOrder=Mathf.RoundToInt(-transform.position.y*100)+5;
        }
        public static void CancelOwned(Transform source)
        {
            foreach(var shot in FindObjectsByType<EnemyProjectile2D>())
                if(shot.owner==source){shot.resolved=true;if(shot.visual!=null)shot.visual.enabled=false;Destroy(shot.gameObject);}
        }
    }
}
