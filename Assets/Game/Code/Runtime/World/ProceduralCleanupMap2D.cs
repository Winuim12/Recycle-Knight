using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-500)]
    public sealed class ProceduralCleanupMap2D : MonoBehaviour
    {
        public CleanupArt art;
        public GameObject player;
        public GameObject[] propPrefabs;
        public ProceduralCleanupConfig config = new ProceduralCleanupConfig();
        public string destinationId = "PrototypeMap";
        public GameObject[] poolPrefabs;
        public ProceduralCleanupLayout Layout { get; private set; }
        public CleanupProgress2D Progress { get; private set; }
        public Tilemap Dirty { get; private set; }
        public Tilemap Clean { get; private set; }
        private readonly Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();
        private WastelandBoundaryArt boundaryArt;
        private bool tutorialRun;
        private void Awake()
        {
            if (art == null) art = CleanupArt.Load();
            boundaryArt = WastelandBoundaryArt.Load();
            bool tutorial=destinationId=="PrototypeMap"&&PrototypeRunState.GetOrCreate().Guidance.Enabled&&!PrototypeRunState.GetOrCreate().Guidance.tutorialDone;
            tutorialRun=tutorial;config??=new ProceduralCleanupConfig();config.ApplyDistribution(destinationId);
            try { Layout = ProceduralCleanupLayout.Generate(tutorial?1701:CleanupRunSeed.For(destinationId), config); }
            catch (System.InvalidOperationException)
            { Debug.LogWarning("Using validated fallback cleanup layout."); Layout = ProceduralCleanupLayout.Generate(destinationId=="PrototypeMap2"?2701:1701,config); }
            Progress = player.GetComponent<CleanupProgress2D>();
            Progress.EnemyRestorationWeight = config.enemyWeight;
            Progress.BeginGeneration(Layout.TotalDrops);
            player.transform.position = ProceduralCleanupLayout.World(Layout.Spawn);
            BuildGround();
            // The guided first pickup and practice enemy replace one scheduled spawn each.
            for (int i = tutorial?1:0; i < Layout.Waste.Count; i++)
                CreateWaste("ground-" + i, Layout.GroundCategories[i], ProceduralCleanupLayout.World(Layout.Waste[i]), i / 4 % 2);
            for (int i = tutorial?1:0; i < Layout.Enemies.Count; i++) CreateEnemy(i);
            BuildProps();
            var boundary = new GameObject("Dry wasteland fence boundary"); boundary.transform.SetParent(transform,false);
            boundary.AddComponent<WastelandBoundary2D>().Initialize(this);
            var restoration = gameObject.AddComponent<CleanupRestoration2D>();
            restoration.Initialize(this);
            foreach(var pool in Layout.Pools)
            {
                var host=Instantiate(poolPrefabs[pool.Shape],ProceduralCleanupLayout.World(pool.Cell),Quaternion.identity,transform);
                host.GetComponent<AcidPool2D>().Configure(restoration);
            }
            if(Layout.Pools.Count>0&&player.GetComponent<PlayerAcidExposure2D>()==null)player.AddComponent<PlayerAcidExposure2D>();
            gameObject.AddComponent<CleanupAtmosphere2D>();
            Progress.FinalizeGeneration();
            Physics2D.SyncTransforms();
        }
        private void Start()
        {
            var follow = Camera.main.GetComponent<CameraFollow2D>();
            follow.SetMapBounds(new Rect(-18, -14, 36, 28)); follow.SetTarget(player.transform);
            GameFeedback.Notify(destinationId=="PrototypeMap2"?"Avoid bubbling acid and dashed aim lines. Pools turn safe as the area recovers.":"Right-click nearby trash. Dodge the bag monsters' orange bite warning.");
        }
        private void BuildGround()
        {
            var grid = new GameObject("Editable procedural ground"); grid.transform.SetParent(transform);
            grid.AddComponent<Grid>();
            Clean = Layer(grid.transform, "Restored ground", -10001);
            Dirty = Layer(grid.transform, "Pollution overlay", -10000);
            for (int y = 0; y < ProceduralCleanupLayout.Height; y++) for (int x = 0; x < ProceduralCleanupLayout.Width; x++)
            {
                var cell = new Vector3Int(x - 18, y - 14, 0);
                bool walk = Layout.Walk[x, y];
                int kind = walk && y % 7 == 0 ? 2 : 1;
                int variant = (x * 13 + y * 7 + (Layout.Seed & 255)) % 9;
                Clean.SetTile(cell, GroundTile(true, kind, variant));
                Dirty.SetTile(cell, GroundTile(false, kind, variant));
                if (!walk)
                {
                    // Preserve the exact blocked-ground footprint. Its exposed faces are fenced.
                    var wall = new GameObject("Fenced dry ground " + x + "," + y);
                    wall.transform.SetParent(grid.transform); wall.transform.position = ProceduralCleanupLayout.World(new Vector2Int(x, y));
                    wall.AddComponent<BoxCollider2D>().size = Vector2.one;
                }
            }
        }
        private Tilemap Layer(Transform parent, string name, int order)
        {
            var host = new GameObject(name); host.transform.SetParent(parent, false);
            var map = host.AddComponent<Tilemap>();
            var render = host.AddComponent<TilemapRenderer>(); render.sortingOrder = order; render.sharedMaterial = art.material;
            return map;
        }
        private Tile GroundTile(bool clean, int kind, int variant)
        {
            var key = clean + ":" + kind + ":" + variant;
            if (tiles.TryGetValue(key, out var tile)) return tile;
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = boundaryArt != null && kind != 2 ? boundaryArt.Ground(clean,destinationId == "PrototypeMap2",variant) :
                art.Ground(clean,clean && kind == 1 ? 0 : kind,variant);
            tile.flags = TileFlags.None; return tiles[key] = tile;
        }
        public WasteItem2D CreateWaste(string id, WasteCategory category, Vector2 position, int variant = 0, bool drop = false)
        {
            var host = new GameObject("Collectible " + category + " " + id); host.transform.SetParent(transform); host.transform.position = position;
            host.AddComponent<CleanupArtSprite2D>();
            int spriteRow = variant % 2;
            var sr = host.AddComponent<SpriteRenderer>(); sr.sprite = art.Cell(art.trash, 4, 2, (int)category, spriteRow, 0.32f);
            sr.sharedMaterial = art.material; sr.sortingOrder = Mathf.RoundToInt(-position.y * 100);
            host.AddComponent<CircleCollider2D>().isTrigger = true;
            host.GetComponent<CircleCollider2D>().radius = 0.24f;
            var waste = host.AddComponent<WasteItem2D>();
            var names = new[] { "Discarded mask", "Plastic bottle", "Food scraps", "Used battery" };
            waste.Configure(Layout.Seed + ":" + id, names[(int)category], category,
                spriteRow == 0 ? WasteSpriteVariant.TopRow : WasteSpriteVariant.BottomRow);
            if (drop){Progress.ResolveDrop(waste);Physics2D.SyncTransforms();} else Progress.Register(waste);
            return waste;
        }
        public TargetHealth2D CreateTutorialEnemy(Vector2 position)=>CreateEnemy(0,position,true);
        private TargetHealth2D CreateEnemy(int index,Vector2? position=null,bool practice=false)
        {
            bool ranged=!practice&&Layout.EnemyKinds[index]==CleanupEnemyKind.Ranged;
            var host = new GameObject((ranged?"Toxic drum spitter ":"Trash bag monster ") + index); host.transform.SetParent(transform);
            host.transform.position = position??ProceduralCleanupLayout.World(Layout.Enemies[index]);
            host.AddComponent<CleanupArtSprite2D>();
            var sr = host.AddComponent<SpriteRenderer>(); sr.sprite = ranged?Map2CleanupArt.Load().Drum(StudentFacing.Down,0,0):art.Monster(StudentFacing.Down, 0, 0); sr.sharedMaterial = art.material;
            var collider = host.AddComponent<BoxCollider2D>(); collider.size = new Vector2(0.55f, 0.5f); collider.offset = Vector2.up * 0.25f;
            var body = host.AddComponent<Rigidbody2D>(); body.gravityScale = 0; body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var health = host.AddComponent<TargetHealth2D>();
            health.Configure(practice?1:ranged?config.rangedHealth:config.meleeHealth);
            if(ranged)
            {
                var rangedEnemy=host.AddComponent<RangedEnemy2D>();
                rangedEnemy.SetPlayer(player.GetComponent<PlayerHealth2D>());rangedEnemy.SetDamage(config.rangedDamage);
                host.AddComponent<RangedMonsterVisual2D>();
            }
            else
            {
                var melee = host.AddComponent<MeleeEnemy2D>(); melee.SetPlayer(player.GetComponent<PlayerHealth2D>());melee.SetDamage(config.meleeDamage);
                host.AddComponent<BagMonsterVisual2D>();
            }
            var drops=Layout.EnemyDrops[index];
            if(practice&&!tutorialRun)foreach(var ignored in drops)Progress.ReserveDrop();
            host.AddComponent<EnemyWasteDrop2D>().Initialize(this, practice?-1:index,drops);
            Progress.Register(health);
            return health;
        }
        private void BuildProps()
        {
            var random = new System.Random(Layout.Seed ^ 91817);
            for (int y = 1; y < 27; y += 2) for (int x = 1; x < 35; x += 2)
            {
                var cell = new Vector2Int(x, y);
                var position = ProceduralCleanupLayout.World(cell);
                if (!Layout.Clear(cell) && random.NextDouble() < 0.58)
                {
                    var prop = Instantiate(propPrefabs[random.Next(propPrefabs.Length)], position, Quaternion.identity, transform);
                    prop.name = "Recovering " + prop.name.Replace("(Clone)", "");
                    // Props and their complete physical footprints stand on continuous dry terrain.
                    var tileCell = new Vector3Int(x - 18, y - 14, 0);
                    Clean.SetTile(tileCell, GroundTile(true, 0, (x + y) % 9));
                    Dirty.SetTile(tileCell, GroundTile(false, 1, (x + y) % 9));
                }
                else if (Layout.Clear(cell) && Vector2.Distance(position, player.transform.position) > 2 && random.NextDouble() < 0.7)
                {
                    var patch = new GameObject("Cosmetic litter"); patch.transform.SetParent(transform); patch.transform.position = position;
                    var sr = patch.AddComponent<SpriteRenderer>(); int index = random.Next(6);
                    sr.sprite = art.Cell(art.litter, 3, 2, index % 3, index / 3, 0.8f); sr.sharedMaterial = art.material; sr.sortingOrder = -9999;
                    patch.AddComponent<CleanupPollutionDecoration2D>();
                }
            }
        }
        public Vector2 DropPosition(Vector2 desired)
        {
            // Search only connected walkable cells, clear of all solid footprints and living actors.
            var candidates = new List<Vector2>();
            for (int y = 1; y < 27; y++) for (int x = 1; x < 35; x++)
                if (Layout.DryClear(new Vector2Int(x, y))) candidates.Add(ProceduralCleanupLayout.World(new Vector2Int(x, y)));
            candidates.Sort((a, b) => (a - desired).sqrMagnitude.CompareTo((b - desired).sqrMagnitude));
            foreach (var candidate in candidates)
            {
                bool blocked = false;
                foreach (var hit in Physics2D.OverlapCircleAll(candidate, 0.25f))
                    if (hit.GetComponent<WasteItem2D>() != null || (!hit.isTrigger && hit.GetComponentInParent<TargetHealth2D>() == null && hit.GetComponentInParent<PlayerHealth2D>() == null)) blocked = true;
                if (!blocked) return candidate;
            }
            return ProceduralCleanupLayout.World(Layout.Spawn);
        }
        private void OnDestroy()
        {
            foreach (var tile in tiles.Values) if (tile != null) Destroy(tile);
        }
    }
}
