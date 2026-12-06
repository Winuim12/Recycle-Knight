using System.Collections.Generic;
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
        internal const float Lifetime = 4f;
        private static readonly ContactFilter2D AcidFilter = new ContactFilter2D
            { useTriggers = false, useLayerMask = true, layerMask = Physics2D.DefaultRaycastLayers };
        private static readonly List<Collider2D> launchContacts = new List<Collider2D>();
        private static readonly List<RaycastHit2D> sweepContacts = new List<RaycastHit2D>();
        private bool resolved,acid,bossScrap;
        private float age;
        private Map2CleanupArt art;
        private Sprite[] scrapFrames;
        private SpriteRenderer visual;
        private Mesh[] outlineFrames;
        private MeshFilter outlineFilter;
        private MeshRenderer outlineVisual;
        public bool IsAcid=>acid;
        public Vector2 Direction=>velocity.normalized;

        internal static void SpawnFan(Transform source, PlayerHealth2D target, Vector2 direction,
            float speed, int damage, Mesh[] outlineFrames)
        {
            SpawnProjectile(source, target, source.GetComponent<BossEnemy2D>().Muzzle,
                direction, speed, damage, Color.white, false, true, outlineFrames);
        }

        public static void Spawn(Transform source, PlayerHealth2D target, Vector2 direction,
            float speed, int damage, Color color)
        {
            if (source.TryGetComponent<RangedMonsterVisual2D>(out var drum))
            {
                SpawnRanged(source, target, drum.Muzzle, direction, speed, damage);
                return;
            }
            var boss = source.GetComponent<BossEnemy2D>();
            Vector2 origin = boss != null ? boss.Muzzle : source.position;
            SpawnProjectile(source, target, origin, direction, speed, damage, color, false, boss != null);
        }

        internal static void SpawnRanged(Transform source, PlayerHealth2D target, Vector2 origin,
            Vector2 direction, float speed, int damage)
        {
            bool acidShot = source.GetComponent<RangedMonsterVisual2D>() != null;
            if (acidShot && MuzzleIsBlocked(source, origin, out var impact))
            {
                AcidEffect2D.Impact(impact);
                return;
            }
            SpawnProjectile(source, target, origin, direction, speed, damage, new Color(1f, .5f, .15f), acidShot, false);
        }

        internal static bool MuzzleIsBlocked(Transform source, Vector2 muzzle, out Vector2 impact)
        {
            Vector2 feet = source.position;
            Vector2 segment = muzzle - feet;
            impact = muzzle;
            return segment.sqrMagnitude > .0001f &&
                   TraceAcid(source, feet, segment.normalized, segment.magnitude, null, out _, out impact) != null;
        }

        // A null target gives the warning and muzzle checks a cover-only trace.
        // Initial overlaps are explicit; cover wins a distance tie with the target.
        internal static Collider2D TraceAcid(Transform source, Vector2 origin, Vector2 direction, float distance,
            PlayerHealth2D target, out float hitDistance, out Vector2 point)
        {
            hitDistance = distance;
            point = origin + direction * distance;
            Collider2D result = null;
            Physics2D.OverlapCircle(origin, Radius, AcidFilter, launchContacts);
            foreach (var contact in launchContacts)
            {
                if (!CanHit(source, contact, target, out bool hitsPlayer)) continue;
                hitDistance = 0f;
                point = contact.ClosestPoint(origin);
                if (!hitsPlayer) return contact;
                result = contact;
            }
            if (result != null) return result;

            Physics2D.CircleCast(origin, Radius, direction, AcidFilter, sweepContacts, distance);
            foreach (var hit in sweepContacts)
            {
                if (hit.distance > hitDistance || !CanHit(source, hit.collider, target, out bool hitsPlayer) ||
                    (hit.distance == hitDistance && result != null && hitsPlayer)) continue;
                hitDistance = hit.distance;
                point = hit.point;
                result = hit.collider;
            }
            return result;
        }

        private static bool CanHit(Transform source, Collider2D collider, PlayerHealth2D target, out bool hitsPlayer)
        {
            hitsPlayer = false;
            if (collider.transform.IsChildOf(source)) return false;
            var player = collider.GetComponentInParent<PlayerHealth2D>();
            hitsPlayer = player != null;
            return !hitsPlayer || player == target;
        }

        private static void SpawnProjectile(Transform source, PlayerHealth2D target, Vector2 origin, Vector2 direction,
            float speed, int damage, Color color, bool isAcid, bool isBoss, Mesh[] outlineFrames = null)
        {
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
            projectile.remainingLife = Lifetime;
            projectile.acid=isAcid;projectile.visual=visual;
            var scrapArt = isBoss ? BossArt.Load() : null;
            projectile.bossScrap = scrapArt != null;
            if(projectile.bossScrap)
            {
                projectile.scrapFrames = scrapArt.ScrapProjectileFrames;
                visual.sprite=projectile.scrapFrames[0];visual.color=Color.white;shot.transform.localScale=Vector3.one;
                shot.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            }
            if(isAcid)
            {
                projectile.art=Map2CleanupArt.Load();visual.sprite=projectile.art.Effect(0,0);
                shot.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
                outlineFrames = projectile.art.AcidProjectileOutlines;
            }
            if (outlineFrames != null) projectile.AddOutline(outlineFrames);
        }

        private void AddOutline(Mesh[] frames)
        {
            var material = GameAssets.Load<Material>("BossWarningGround");
            if (material == null) return;
            outlineFrames = frames;
            var outline = new GameObject(bossScrap ? "Fan projectile outline" : "Acid projectile outline");
            outline.transform.SetParent(transform, false);
            outlineFilter = outline.AddComponent<MeshFilter>();
            outlineVisual = outline.AddComponent<MeshRenderer>();
            outlineVisual.sharedMaterial = material;
            outlineVisual.sortingLayerID = visual.sortingLayerID;
            UpdateOutline(0);
        }

        private void UpdateOutline(int frame)
        {
            if (outlineVisual == null) return;
            var mesh = outlineFrames[frame];
            if (outlineFilter.sharedMesh != mesh) outlineFilter.sharedMesh = mesh;
            outlineVisual.sortingOrder = visual.sortingOrder - 1;
        }

        private void FixedUpdate()
        {
            if (resolved || GameFlowUI.IsBlockingGameplay) return;
            if (owner == null || player == null || player.IsDefeated || (acid && !player.isActiveAndEnabled) ||
                !owner.gameObject.activeInHierarchy || (remainingLife -= Time.fixedDeltaTime) <= 0f)
            {
                Discard();
                return;
            }
            var distance = velocity.magnitude * Time.fixedDeltaTime;
            if (acid)
            {
                var collider = TraceAcid(owner, transform.position, Direction, distance, player, out _, out var point);
                if (collider != null) { ResolveHit(collider, point); return; }
            }
            else
            {
                foreach (var hit in Physics2D.CircleCastAll(transform.position, Radius, Direction, distance))
                {
                    if (hit.collider.isTrigger || hit.collider.transform.IsChildOf(owner)) continue;
                    ResolveHit(hit.collider, hit.point);
                    return;
                }
            }
            transform.position += (Vector3)(velocity * Time.fixedDeltaTime);
        }

        private void ResolveHit(Collider2D collider, Vector2 point)
        {
            resolved = true;
            collider.GetComponentInParent<PlayerHealth2D>()?.TakeDamage(damage, owner.GetComponent<TargetHealth2D>());
            if (acid) AcidEffect2D.Impact(point);
            if (bossScrap) BossEffect2D.Spawn(point, 2);
            Discard();
        }
        private void Discard()
        {
            resolved = true;
            if (visual != null) visual.enabled = false;
            if (outlineVisual != null) outlineVisual.enabled = false;
            Destroy(gameObject);
        }
        private void Update()
        {
            if(resolved)return;
            // A defeat overlay may stop fixed ticks before in-flight acid is cleaned up.
            if (acid && (player == null || !player.isActiveAndEnabled || player.IsDefeated))
            {
                Discard();
                return;
            }
            if (!bossScrap && !acid) return;
            age += Time.deltaTime;
            int frame = (int)(age * 10) % (bossScrap ? scrapFrames.Length : Map2CleanupArt.AcidProjectileFrameCount);
            visual.sprite = bossScrap ? scrapFrames[frame] : art.Effect(0, frame);
            visual.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100) + 5;
            UpdateOutline(frame);
        }
        public static void CancelOwned(Transform source)
        {
            foreach(var shot in FindObjectsByType<EnemyProjectile2D>())
                if (shot.owner == source) shot.Discard();
        }
    }
}
