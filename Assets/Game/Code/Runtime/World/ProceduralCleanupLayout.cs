using System;
using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    [Serializable]
    public sealed class ProceduralCleanupConfig
    {
        public int groundWaste = 10;
        public int groundWasteMax = 15;
        public int enemies = 5;
        public int dropMinimum=1,dropMaximum=2;
        public bool hazardousWaste;
        public int rangedEnemies;
        public int acidPools;
        public int meleeHealth = 10;
        public int rangedHealth = 10;
        public int meleeDamage = 3;
        public int rangedDamage = 3;
        public float enemyWeight = 0.3f;
        public void ApplyDistribution(string destination)
        {
            bool second=destination=="PrototypeMap2";
            groundWaste=second?15:10;groundWasteMax=second?20:15;
            enemies=second?3:5;rangedEnemies=second?3:0;
            dropMinimum=second?2:1;dropMaximum=second?4:2;hazardousWaste=second;
        }
    }
    public static class CleanupRunSeed
    {
        private static readonly Dictionary<string, int> Seeds = new Dictionary<string, int>();
        public static int Current => For("PrototypeMap");
        public static int For(string destination) => Seeds.TryGetValue(destination, out var seed) ? seed : destination == "PrototypeMap2" ? 2701 : 1701;
        public static void NewVisit() => NewVisit("PrototypeMap");
        public static void NewVisit(string destination)
        {
            int previous = For(destination);
            int next = unchecked(Environment.TickCount ^ (previous * 1664525 + 1013904223));
            Seeds[destination] = next == previous ? unchecked(next + 1) : next;
        }
        public static void Set(int seed) => Set("PrototypeMap", seed);
        public static void Set(string destination, int seed) => Seeds[destination] = seed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Seeds.Clear();
    }
    public enum CleanupEnemyKind { Melee, Ranged }
    public readonly struct CleanupPoolSpawn
    {
        public readonly Vector2Int Cell;
        public readonly int Shape;
        public CleanupPoolSpawn(Vector2Int cell, int shape) { Cell = cell; Shape = shape; }
    }
    // Pure seeded manifest: no Physics, GameObjects, frame order, or global Random dependencies.
    public sealed class ProceduralCleanupLayout
    {
        public const int Width = 36, Height = 28;
        public readonly bool[,] Walk = new bool[Width, Height];
        public readonly List<Vector2Int> Waste = new List<Vector2Int>();
        public readonly List<Vector2Int> Enemies = new List<Vector2Int>();
        public readonly List<CleanupEnemyKind> EnemyKinds = new List<CleanupEnemyKind>();
        public readonly List<CleanupPoolSpawn> Pools = new List<CleanupPoolSpawn>();
        private bool[,] dryReachable;
        public readonly List<WasteCategory> Drops = new List<WasteCategory>();
        public readonly List<WasteCategory[]> EnemyDrops=new List<WasteCategory[]>();
        public readonly List<WasteCategory> GroundCategories=new List<WasteCategory>();
        public int TotalDrops {get {int count=0;foreach(var batch in EnemyDrops)count+=batch.Length;return count;} }
        public readonly List<Vector2Int> Centres = new List<Vector2Int>();
        public Vector2Int Spawn => Centres[0];
        public int Seed { get; private set; }
        public static Vector2 World(Vector2Int cell) => new Vector2(cell.x - Width / 2f + 0.5f, cell.y - Height / 2f + 0.5f);
        public bool Clear(Vector2Int cell) => cell.x > 0 && cell.x < Width - 1 && cell.y > 0 && cell.y < Height - 1 && Walk[cell.x, cell.y];
        public bool PoolUnsafe(Vector2 point)
        {
            foreach (var pool in Pools) if (Vector2.Distance(point, World(pool.Cell)) <= 1.9f) return true;
            return false;
        }
        public bool DryClear(Vector2Int cell) => Clear(cell) && dryReachable[cell.x, cell.y];

        public static ProceduralCleanupLayout Generate(int seed, ProceduralCleanupConfig config = null)
        {
            config ??= new ProceduralCleanupConfig();
            var random = new System.Random(seed);
            var map = new ProceduralCleanupLayout { Seed = seed };
            for (int row = 0; row < 2; row++) for (int col = 0; col < 3; col++)
            {
                var centre = new Vector2Int(6 + col * 11 + random.Next(-1, 2), 7 + row * 13 + random.Next(-1, 2));
                map.Centres.Add(centre);
                map.Carve(centre, random.Next(3, 5), random.Next(3, 5));
            }
            // Randomized spanning tree: six rooms always connect with three-tile corridors.
            var visited = new HashSet<int> { 0 };
            while (visited.Count < 6)
            {
                var edges = new List<Vector2Int>();
                foreach (int from in visited) for (int to = 0; to < 6; to++)
                    if (!visited.Contains(to) && ((from / 3 == to / 3 && Mathf.Abs(from - to) == 1) || Mathf.Abs(from - to) == 3))
                        edges.Add(new Vector2Int(from, to));
                var edge = edges[random.Next(edges.Count)];
                map.Connect(map.Centres[edge.x], map.Centres[edge.y], random.Next(2) == 0);
                visited.Add(edge.y);
            }
            if (random.Next(2) == 0) map.Connect(map.Centres[1], map.Centres[4], true);
            if (config.acidPools > 0) map.ReservePools(seed, Mathf.Clamp(config.acidPools, 0, 3));
            map.dryReachable = map.DryFlood();
            var spawns = new System.Random(seed ^ 0x315791);
            var drops = new System.Random(seed ^ 0x734181);
            var quantities=new System.Random(seed^0x219481);
            var groundKinds=new System.Random(seed^0x451a37);
            int groundMin=Mathf.Clamp(config.groundWaste,1,40),groundMax=Mathf.Clamp(config.groundWasteMax,groundMin,40);
            int groundCount=quantities.Next(groundMin,groundMax+1);
            int meleeCount=Mathf.Clamp(config.enemies,0,8),rangedCount=Mathf.Clamp(config.rangedEnemies,0,8);
            int categoryCount=config.hazardousWaste?4:3;
            int dropMin=Mathf.Clamp(config.dropMinimum,1,4),dropMax=Mathf.Clamp(config.dropMaximum,dropMin,4);
            var candidates = new List<Vector2Int>();
            for (int y = 2; y < Height - 2; y++) for (int x = 2; x < Width - 2; x++)
            {
                var cell = new Vector2Int(x, y);
                if (map.DryClear(cell) && map.Clear(cell + Vector2Int.left) && map.Clear(cell + Vector2Int.right) &&
                    map.Clear(cell + Vector2Int.up) && map.Clear(cell + Vector2Int.down) && Vector2Int.Distance(cell, map.Spawn) > 2.5f) candidates.Add(cell);
            }
            for (int i = candidates.Count - 1; i > 0; i--)
            { int j = spawns.Next(i + 1); (candidates[i], candidates[j]) = (candidates[j], candidates[i]); }
            foreach (var cell in candidates)
            {
                bool near = false;
                foreach (var other in map.Enemies) if (Vector2Int.Distance(cell, other) < 3f) near = true;
                bool ranged = map.Enemies.Count >= meleeCount;
                if (!near && Vector2Int.Distance(cell, map.Spawn) > (ranged ? 10.5f : 8f) &&
                    map.Enemies.Count < meleeCount + rangedCount)
                {
                    map.Enemies.Add(cell);
                    var batch=new WasteCategory[drops.Next(dropMin,dropMax+1)];
                    for(int d=0;d<batch.Length;d++)batch[d]=(WasteCategory)drops.Next(categoryCount);
                    map.EnemyDrops.Add(batch);map.Drops.Add(batch[0]);
                    map.EnemyKinds.Add(ranged ? CleanupEnemyKind.Ranged : CleanupEnemyKind.Melee);
                }
            }
            foreach (var cell in candidates)
            {
                bool near = false;
                foreach (var enemy in map.Enemies) if (Vector2Int.Distance(cell, enemy) < 1.5f) near = true;
                foreach (var other in map.Waste) if (Vector2Int.Distance(cell, other) < 1.5f) near = true;
                if (!near && map.Waste.Count < groundCount)
                {map.Waste.Add(cell);map.GroundCategories.Add((WasteCategory)groundKinds.Next(categoryCount));}
            }
            if (map.Enemies.Count != meleeCount+rangedCount || map.Waste.Count != groundCount)
                throw new InvalidOperationException("Insufficient procedural spawn clearance for seed " + seed);
            return map;
        }
        private void ReservePools(int seed, int count)
        {
            var random = new System.Random(seed ^ 0x683771);
            var choices = new List<Vector2Int>();
            for (int room = 1; room < Centres.Count; room++)
                foreach (int dx in new[] { -2, 2 }) foreach (int dy in new[] { -2, 2 }) choices.Add(Centres[room] + new Vector2Int(dx, dy));
            for (int i = choices.Count - 1; i > 0; i--)
            { int j = random.Next(i + 1); (choices[i], choices[j]) = (choices[j], choices[i]); }
            foreach (var cell in choices)
            {
                if (Pools.Count >= count) break;
                bool valid = Vector2Int.Distance(cell, Spawn) > 6f;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) if (!Clear(cell + new Vector2Int(x, y))) valid = false;
                foreach (var existing in Pools) if (Vector2Int.Distance(cell, existing.Cell) < 4.5f) valid = false;
                if (!valid) continue;
                Pools.Add(new CleanupPoolSpawn(cell, Pools.Count % 3));
                var reachable = DryFlood();
                foreach (var centre in Centres) if (!reachable[centre.x, centre.y]) valid = false;
                if (!valid) Pools.RemoveAt(Pools.Count - 1);
            }
            if (Pools.Count != count) throw new InvalidOperationException("Insufficient safe pool placement for seed " + seed);
        }
        private bool[,] DryFlood()
        {
            var seen = new bool[Width, Height];
            var queue = new Queue<Vector2Int>(); queue.Enqueue(Spawn); seen[Spawn.x, Spawn.y] = true;
            var dirs = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var direction in dirs)
                {
                    var next = cell + direction;
                    if (!Clear(next) || seen[next.x, next.y] || PoolUnsafe(World(next))) continue;
                    seen[next.x, next.y] = true; queue.Enqueue(next);
                }
            }
            return seen;
        }
        private void Carve(Vector2Int centre, int rx, int ry)
        {
            for (int y = centre.y - ry; y <= centre.y + ry; y++) for (int x = centre.x - rx; x <= centre.x + rx; x++)
                if (x > 0 && x < Width - 1 && y > 0 && y < Height - 1) Walk[x, y] = true;
        }
        private void Connect(Vector2Int a, Vector2Int b, bool horizontalFirst)
        {
            var p = a;
            while (p != b)
            {
                Carve(p, 1, 1);
                if (horizontalFirst ? p.x != b.x : p.y == b.y) p.x += Math.Sign(b.x - p.x);
                else p.y += Math.Sign(b.y - p.y);
            }
            Carve(b, 1, 1);
        }
        public int ReachableCount()
        {
            var seen = new HashSet<Vector2Int> { Spawn };
            var queue = new Queue<Vector2Int>(); queue.Enqueue(Spawn);
            var dirs = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var d in dirs) if (Clear(c + d) && seen.Add(c + d)) queue.Enqueue(c + d);
            }
            return seen.Count;
        }
    }
}
