using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(PlayerHealth2D))]
    public sealed class CleanupProgress2D : MonoBehaviour
    {
        public struct CollectedWaste
        {
            public readonly string ItemId;
            public readonly string DisplayName;
            public readonly WasteCategory Category;
            public readonly WasteSpriteVariant SpriteVariant;

            public CollectedWaste(string itemId, string displayName, WasteCategory category,
                WasteSpriteVariant spriteVariant = WasteSpriteVariant.Unspecified)
            {
                ItemId = itemId;
                DisplayName = displayName;
                Category = category;
                SpriteVariant = spriteVariant;
            }
        }

        private readonly HashSet<WasteItem2D> placedItems = new HashSet<WasteItem2D>();
        private readonly HashSet<WasteItem2D> collectedItems = new HashSet<WasteItem2D>();
        private readonly HashSet<TargetHealth2D> placedEnemies = new HashSet<TargetHealth2D>();
        private readonly HashSet<TargetHealth2D> defeatedEnemies = new HashSet<TargetHealth2D>();
        private readonly List<CollectedWaste> bag = new List<CollectedWaste>();
        private PlayerHealth2D health;
        private bool generationFinalized = true;
        private int reservedDrops;
        private bool visitBanked;
        public void ReserveDrop(){reservedDrops++;Changed?.Invoke();}
        public void BankVisit(bool successful)
        {
            if(visitBanked)return;visitBanked=true;
            var state=PrototypeRunState.GetOrCreate();
            if(successful)state.StoreCompletedRun(bag,gameObject.scene.name);
            else state.StoreDefeatedRun(bag,gameObject.scene.name);
        }
        public float EnemyRestorationWeight { get; set; } = 0.3f;
        public bool GenerationFinalized => generationFinalized;
        public int PendingDrops => reservedDrops;
        public float Restoration => IsMapComplete ? 1f : Mathf.Min(0.999f,
            Mathf.Clamp01(EnemyRestorationWeight) * defeatedEnemies.Count / Mathf.Max(1f, TotalEnemies) +
            (1f - Mathf.Clamp01(EnemyRestorationWeight)) * collectedItems.Count / Mathf.Max(1f, TotalCount));
        public event System.Action Changed;
        public event System.Action<Vector2> CleanupAt;

        public void BeginGeneration(int scheduledDrops)
        {
            generationFinalized = false;
            reservedDrops = Mathf.Max(0, scheduledDrops);
        }
        public void FinalizeGeneration() { generationFinalized = true; Changed?.Invoke(); }
        public void Register(WasteItem2D item) { if (item != null) placedItems.Add(item); }
        public void Register(TargetHealth2D enemy)
        {
            if (enemy != null && placedEnemies.Add(enemy)) enemy.Defeated += OnEnemyDefeated;
        }
        public void ResolveDrop(WasteItem2D item)
        {
            Register(item);
            reservedDrops = Mathf.Max(0, reservedDrops - 1);
            Changed?.Invoke();
        }

        public int TotalCount => placedItems.Count + reservedDrops;
        public int RemainingCount => TotalCount - collectedItems.Count;
        internal bool IsUncollected(WasteItem2D item) => placedItems.Contains(item) && !collectedItems.Contains(item);
        public int TotalEnemies => placedEnemies.Count;
        public int RemainingEnemies => TotalEnemies - defeatedEnemies.Count;
        public bool IsMapComplete => generationFinalized && reservedDrops == 0 && TotalCount > 0 && TotalEnemies > 0 && RemainingCount == 0 &&
            RemainingEnemies == 0 && health != null && !health.IsDefeated;
        public IReadOnlyList<CollectedWaste> Bag => bag;
        public string MapName => gameObject.scene.name == "PrototypeMap2" || gameObject.scene.name == "ProceduralMap2Preview" ? "MAP 2" : "MAP 1";

        private void Awake()
        {
            health = GetComponent<PlayerHealth2D>();
            foreach (var item in FindObjectsByType<WasteItem2D>())
                if (item.gameObject.scene == gameObject.scene) Register(item);
            foreach (var enemy in FindObjectsByType<TargetHealth2D>())
            {
                if (enemy.gameObject.scene != gameObject.scene) continue;
                var enemyHealth = enemy;
                if (enemyHealth == null || !placedEnemies.Add(enemyHealth)) continue;
                enemyHealth.Defeated += OnEnemyDefeated;
            }
        }

        private void OnEnemyDefeated(TargetHealth2D enemy)
        {
            if (placedEnemies.Contains(enemy) && defeatedEnemies.Add(enemy)) CleanupAt?.Invoke(enemy.transform.position);
            Changed?.Invoke();
        }

        private void OnDestroy()
        {
            foreach (var enemy in placedEnemies)
                if (enemy != null) enemy.Defeated -= OnEnemyDefeated;
        }

        public bool TryCollect(WasteItem2D item)
        {
            if (GameFlowUI.IsBlockingGameplay || item == null || health == null || health.IsDefeated || !placedItems.Contains(item) ||
                !collectedItems.Add(item)) return false;
            bag.Add(new CollectedWaste(item.ItemId, item.DisplayName, item.Category, item.SpriteVariant));
            CleanupAt?.Invoke(item.transform.position);
            Changed?.Invoke();
            return true;
        }


    }
}
