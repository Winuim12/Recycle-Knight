using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Encounter-only actors: no cleanup objectives or trash drops in the boss arena.
    public sealed class BossReinforcements2D : MonoBehaviour
    {
        private const int Map2Health=20,Map2Damage=5;
        public const float MeleeWaveHealthFraction=.75f,RangedWaveHealthFraction=.25f;
        private readonly List<GameObject> spawned=new List<GameObject>();
        private readonly System.Random random=new System.Random();
        private int meleeSpawned,rangedSpawned;

        public void Tick(TargetHealth2D boss,PlayerHealth2D player,Rect bounds)
        {
            if(boss.CurrentHealth<=0||player==null||player.IsDefeated)return;
            // Independent counters also handle a hit crossing both thresholds at once.
            if(boss.CurrentHealth<=boss.MaximumHealth*MeleeWaveHealthFraction)SpawnWave(false,ref meleeSpawned,player,bounds);
            if(boss.CurrentHealth<=boss.MaximumHealth*RangedWaveHealthFraction)SpawnWave(true,ref rangedSpawned,player,bounds);
        }

        private void SpawnWave(bool ranged,ref int count,PlayerHealth2D player,Rect bounds)
        {
            while(count<2)
            {
                if(!FindPosition(player,bounds,out var position))return; // Retry next tick if temporarily crowded.
                Spawn(ranged,position,player);
                count++;
                Physics2D.SyncTransforms();
            }
        }

        private bool FindPosition(PlayerHealth2D player,Rect bounds,out Vector2 position)
        {
            Physics2D.SyncTransforms();
            var playerCollider=player.GetComponent<Collider2D>();
            for(int attempt=0;attempt<128;attempt++)
            {
                position=new Vector2(Mathf.Lerp(bounds.xMin+1f,bounds.xMax-1f,(float)random.NextDouble()),
                    Mathf.Lerp(bounds.yMin+1f,bounds.yMax-1f,(float)random.NextDouble()));
                var centre=position+Vector2.up*.25f;
                if(Vector2.Distance(centre,playerCollider!=null?(Vector2)playerCollider.bounds.center:(Vector2)player.transform.position)<3f)continue;
                bool blocked=false;
                foreach(var hit in Physics2D.OverlapBoxAll(centre,new Vector2(1.1f,1f),0))
                    if(!hit.isTrigger){blocked=true;break;}
                if(!blocked)return true;
            }
            position=default;return false;
        }

        private void Spawn(bool ranged,Vector2 position,PlayerHealth2D player)
        {
            var art=CleanupArt.Load();
            var host=new GameObject(ranged?"Boss reinforcement — drum spitter":"Boss reinforcement — bag monster");
            // Keep independent world scale and movement; boss motion must not move its summons.
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host,gameObject.scene);
            spawned.Add(host);host.transform.position=position;
            host.AddComponent<CleanupArtSprite2D>();
            var visual=host.AddComponent<SpriteRenderer>();visual.sharedMaterial=art.material;
            visual.sprite=ranged?Map2CleanupArt.Load().Drum(StudentFacing.Down,0,0):art.Monster(StudentFacing.Down,0,0);
            var collider=host.AddComponent<BoxCollider2D>();collider.size=new Vector2(.55f,.5f);collider.offset=Vector2.up*.25f;
            var body=host.AddComponent<Rigidbody2D>();body.gravityScale=0;body.freezeRotation=true;
            body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            host.AddComponent<TargetHealth2D>().Configure(Map2Health);
            if(ranged)
            {
                var enemy=host.AddComponent<RangedEnemy2D>();enemy.SetPlayer(player);enemy.SetDamage(Map2Damage);
                enemy.EnableArenaTracking();
                host.AddComponent<RangedMonsterVisual2D>();
            }
            else
            {
                var enemy=host.AddComponent<MeleeEnemy2D>();enemy.SetPlayer(player);enemy.SetDamage(Map2Damage);
                enemy.EnableArenaTracking();
                host.AddComponent<BagMonsterVisual2D>();
            }
        }

        public void Clear()
        {
            foreach(var host in spawned)
            {
                if(host==null)continue;
                EnemyProjectile2D.CancelOwned(host.transform);
                host.SetActive(false);Destroy(host);
            }
            spawned.Clear();
        }
        private void OnDestroy()=>Clear();
    }
}
