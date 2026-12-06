using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Session-only data carried from a completed cleanup visit to the home station.
    public sealed class PrototypeRunState : MonoBehaviour
    {
        private static PrototypeRunState instance;
        private readonly List<CleanupProgress2D.CollectedWaste> unsortedItems =
            new List<CleanupProgress2D.CollectedWaste>();
        private readonly List<CleanupProgress2D.CollectedWaste> sortedItems =
            new List<CleanupProgress2D.CollectedWaste>();
        private int previouslySorted;
        public const int RecyclingBinCapacity = 10;
        private int[] recyclingFill = new int[4];
        private int[] recyclingPending = new int[4];
        private int recyclingRewardState=123456789;
        private int[] recyclingQueuedMaterials=new int[4];
        public string LastRecyclingMessage { get; private set; }
        public string LastRecyclingOutput { get; private set; }
        private RecyclingRewardRules recyclingRules;
        private RecyclingRewardRules RewardRules=>recyclingRules!=null?recyclingRules:(recyclingRules=RecyclingRewardRules.Load());
        public int PointsPerOtherItem=>Mathf.Clamp(RewardRules!=null?RewardRules.pointsPerOtherItem:1,1,1000000);
        public int FertilizerPerFullBin=>Mathf.Clamp(RewardRules!=null?RewardRules.fertilizerPerFullBin:1,1,1000000);
        public int MaterialsPerFullBin=>Mathf.Clamp(RewardRules!=null?RewardRules.materialsPerFullBin:1,1,1000000);
        public int RecyclingFill(WasteCategory category) => recyclingFill[(int)category];
        public int PendingRecyclingRewards(WasteCategory category) => recyclingPending[(int)category];
        public int PendingOtherWasteItems => recyclingPending[0]*RecyclingBinCapacity+recyclingFill[0];

        public int UnsortedCount => unsortedItems.Count;
        public IReadOnlyList<CleanupProgress2D.CollectedWaste> UnsortedItems => unsortedItems;
        public int SortedCount => previouslySorted + sortedItems.Count;
        public int CleanupPoints { get; private set; }
        public int RecyclableMaterial { get; private set; }
        public int OrganicTreatment { get; private set; }
        public int HealCharges => OrganicTreatment;
        public int ProtectiveProgress { get; private set; }
        public int VirtualArmor { get; private set; }
        public bool HealthUpgradePurchased { get; private set; }
        public bool FemalePlayer { get; private set; }
        public QuestOneProgress Guidance { get; private set; } = new QuestOneProgress { version=1 };
        public void SetFemalePlayer(bool value){FemalePlayer=value;Save();}
        public int MaximumHealthBonus => (HealthUpgradePurchased ? 2 : 0) + AppleHealthBonus;
        public bool TreeRestored { get; private set; }
        public bool AutosorterBuilt { get; private set; }
        public bool TryBuildAutosorter()
        {
            // Châu's construction transaction: materials only, no recipe-point purchase.
            if(AutosorterBuilt)return false;
            var recipe=CraftingRecipes.Find("autosorting-machine");
            if(!MaterialTransactions.HasIngredients(Inventory,recipe))return false;
            MaterialTransactions.ConsumeIngredients(Inventory,recipe);
            AutosorterBuilt=true;Save();return true;
        }
        public bool TryAcceptAutosorterQuestMaterials()
        {
            if(!Guidance.Enabled||Guidance.craftingQuestStep<4||!Map1Completed||
                Guidance.autosorterQuestStep!=1||AutosorterBuilt)return false;
            var recipe=CraftingRecipes.Find("autosorting-machine");
            if(!MaterialTransactions.HasIngredients(Inventory,recipe))return false;
            MaterialTransactions.ConsumeIngredients(Inventory,recipe);
            Guidance.autosorterQuestStep=2;Save();return true;
        }
        public bool CompleteAutosorterQuestConstruction()
        {
            if(!Guidance.Enabled||Guidance.autosorterQuestStep!=3)return false;
            AutosorterBuilt=true;Guidance.autosorterUnlocked=true;Guidance.autosorterQuestStep=4;
            Save();return true;
        }
        public int Fertilizer { get; private set; }
        public int GoldenApples { get; private set; }
        public int DiamondApples { get; private set; }
        public int TreeFertilizerApplications { get; private set; }
        public bool DiamondTree=>TreeRestored&&TreeFertilizerApplications>=10;
        public bool NextTreeAppleIsDiamond=>TreeFertilizerApplications>=9;
        public bool CanStoreTreeApple=>(NextTreeAppleIsDiamond?DiamondApples:GoldenApples)<1000000;
        public int AppleHealthBonus { get; private set; }
        public bool AttackUpgradeCrafted { get; private set; }
        public int AttackDamageBonus => AttackUpgradeCrafted ? 1 : 0;
        public int BaseAttackDamage { get; private set; } = 1;
        public InventoryStorage Inventory { get; } = new InventoryStorage();
        private readonly Dictionary<string,int> armorSpent = new Dictionary<string,int>();
        private bool equipmentRunActive;
        public int EquippedWeaponDamage => EquipmentRules.Damage(Inventory.Equipped("weapon")?.id);
        public int EquippedArmorCapacity => EquipmentRules.Armor(Inventory.Equipped("armor")?.id);
        public int EquippedArmorRemaining
        {
            get { string key=Inventory.ArmorKey;return Mathf.Max(0,EquippedArmorCapacity-
                (equipmentRunActive&&key!=null&&armorSpent.TryGetValue(key,out int spent)?spent:0)); }
        }
        public void BeginEquipmentRun()
        {if(equipmentRunActive)return;armorSpent.Clear();equipmentRunActive=true;Save();}
        public void EndEquipmentRun()
        {equipmentRunActive=false;armorSpent.Clear();Save();}
        public bool TryBlockWithEquipment()
        {
            if(!equipmentRunActive||EquippedArmorRemaining<=0||Inventory.ArmorKey==null)return false;
            string key=Inventory.ArmorKey;armorSpent.TryGetValue(key,out int spent);armorSpent[key]=spent+1;Save();return true;
        }
        private readonly HashSet<string> knownRecipes = new HashSet<string>();
        public bool KnowsRecipe(string id)
        {
            var recipe=CraftingRecipes.Find(id);
            return recipe!=null&&recipe.kind!="machine"&&(recipe.knowledgeCost==0||knownRecipes.Contains(id));
        }
        public bool TryLearnRecipe(string id)
        {
            var recipe=CraftingRecipes.Find(id);
            if (recipe == null || recipe.kind=="machine" || KnowsRecipe(id) || CleanupPoints < recipe.knowledgeCost) return false;
            CleanupPoints -= recipe.knowledgeCost; knownRecipes.Add(id); Save(); return true;
        }
        public bool TryForgeRecipe(string id)
        {
            var recipe = CraftingRecipes.Find(id);
            if (recipe == null || recipe.kind == "machine" || !KnowsRecipe(id) || Inventory.Quantity(id, recipe.kind) >= 1000000) return false;
            if(!MaterialTransactions.HasIngredients(Inventory,recipe))return false;
            // Add first after preflight so a rejected output cannot consume ingredients.
            if (!Inventory.Add(recipe.id, recipe.name, recipe.kind, 1)) return false;
            MaterialTransactions.ConsumeIngredients(Inventory,recipe);
            if(Guidance.Enabled&&Guidance.specialistQuestStep>=5&&Guidance.craftingQuestStep==2)
                Guidance.craftingQuestStep=3;
            Save(); return true;
        }
        public bool TryEquipItem(string key, string kind)
        {
            if (!Inventory.Equip(key, kind)) return false;
            Save(); return true;
        }
        public void UnequipItem(string kind) { Inventory.Unequip(kind); Save(); }
        public bool AddBackpackItem(string id, string name, string kind, int quantity, string variant = "")
        {
            if (!Inventory.Add(id, name, kind, quantity, variant)) return false;
            Save(); return true;
        }
        public bool Map1Completed { get; private set; }
        public void StoreDefeatedRun(IReadOnlyList<CleanupProgress2D.CollectedWaste> items,string sceneName)
        {
            if(items!=null)foreach(var item in items)unsortedItems.Add(item);
            if(sceneName=="PrototypeMap"&&Guidance.Enabled)Guidance.map1Runs++;
            EndEquipmentRun();Save();
        }
        public bool Map2Completed { get; private set; }
        public bool AutosorterQuestAvailable=>Guidance.Enabled&&Guidance.specialistQuestStep>=5&&
            Guidance.craftingQuestStep>=4&&Map1Completed;
        public bool Map1Available=>Guidance.briefed||(!Guidance.Enabled&&(Map1Completed||Map2Completed||BossDefeated));
        public bool Map2Available=>Map1Completed&&(!Guidance.Enabled||Guidance.map2Unlocked||
            AutosorterQuestAvailable||Map2Completed);
        private void RefreshGuidanceUnlocks()
        {
            if(Guidance.Enabled&&(AutosorterQuestAvailable||Map2Completed))Guidance.map2Unlocked=true;
            if(Guidance.Enabled&&(Guidance.bossBriefed||BossDefeated))Guidance.bossUnlocked=true;
        }
        public bool BossDefeated { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => instance = null;

        public static PrototypeRunState GetOrCreate()
        {
            if (instance != null) return instance;
            instance = FindAnyObjectByType<PrototypeRunState>();
            if (instance != null) return instance;
            return new GameObject("Prototype Run State").AddComponent<PrototypeRunState>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void StoreCompletedRun(IReadOnlyList<CleanupProgress2D.CollectedWaste> items,
            string sceneName = "PrototypeMap")
        {
            if (items == null) return;
            foreach (var item in items) unsortedItems.Add(item);
            if (sceneName == "PrototypeMap") Map1Completed = true;
            if (sceneName == "PrototypeMap2") Map2Completed = true;
            if(sceneName=="PrototypeMap"&&Guidance.Enabled)Guidance.map1Runs++;
            EndEquipmentRun();
            Save();
        }

        public bool TrySortItem(int index, WasteCategory bin)
        {
            LastRecyclingMessage=null;
            if (index < 0 || index >= unsortedItems.Count || unsortedItems[index].Category != bin)
                return false;
            var item = unsortedItems[index];
            int category = (int)item.Category;
            if(bin==WasteCategory.Other&&CleanupPoints>1000000-PointsPerOtherItem)
            {LastRecyclingMessage="Recycling points are full. Item kept in your bag.";return false;}
            if(bin!=WasteCategory.Other&&recyclingFill[category]==RecyclingBinCapacity-1&&recyclingPending[category]>=1000000)
            {LastRecyclingMessage="Reward queue is full. Item kept in your bag.";return false;}
            sortedItems.Add(item);
            unsortedItems.RemoveAt(index);
            if(bin==WasteCategory.Other)
            {
                CleanupPoints+=PointsPerOtherItem;
                LastRecyclingMessage="+"+PointsPerOtherItem+" recycling point(s). Total: "+CleanupPoints+".";
            }
            else
            {
                recyclingFill[category]++;
                if(recyclingFill[category]>=RecyclingBinCapacity)
                {
                    recyclingFill[category]-=RecyclingBinCapacity;recyclingPending[category]++;
                    if(TryPayRecyclingOutput(category,out var output))LastRecyclingMessage="Bin filled! +"+output+".";
                    else LastRecyclingMessage="Bin filled! Output queued until there is room in your inventory.";
                }
                else LastRecyclingMessage=item.DisplayName+" sorted. "+recyclingFill[category]+" / "+RecyclingBinCapacity+" toward the next output.";
            }
            Save();
            return true;
        }

        private bool TryPayRecyclingOutput(int category,out string output)
        {
            output=null;if(category<=0||category>=4||recyclingPending[category]<=0)return false;
            if(category==(int)WasteCategory.Organic)
            {
                int amount=FertilizerPerFullBin;if(Fertilizer>1000000-amount)return false;
                Fertilizer+=amount;output=amount+" fertilizer";
            }
            else
            {
                if(recyclingQueuedMaterials[category]==0)
                {
                    int next=(int)(((long)(recyclingRewardState==0?123456789:recyclingRewardState)*1103515245+12345)&0x7fffffff);
                    float roll=(next>>8)/8388608f;
                    float chance=category==(int)WasteCategory.Recyclable?(RewardRules!=null?RewardRules.recycledPlasticChance:.5f):
                        (RewardRules!=null?RewardRules.batteryChance:.5f);
                    int picked=category==(int)WasteCategory.Recyclable?(roll<Mathf.Clamp01(chance)?0:1):(roll<Mathf.Clamp01(chance)?2:3);
                    recyclingQueuedMaterials[category]=picked+1;recyclingRewardState=next;
                }
                int material=recyclingQueuedMaterials[category]-1;
                int amount=MaterialsPerFullBin;
                if(!Inventory.Add(CraftingRecipes.MaterialIds[material],CraftingRecipes.MaterialNames[material],"material",amount))return false;
                recyclingQueuedMaterials[category]=0;output=amount+" "+CraftingRecipes.MaterialNames[material];
            }
            recyclingPending[category]--;LastRecyclingOutput=output;return true;
        }

        public int SettlePendingRecyclingOutputs(int budget=64)
        {
            int settled=0;bool changed=false;int previousRandomState=recyclingRewardState;
            // Other Waste receipts represented10 correctly sorted items, not one material.
            long owed=(long)recyclingPending[(int)WasteCategory.Other]*RecyclingBinCapacity+recyclingFill[(int)WasteCategory.Other];
            int credited=(int)System.Math.Min(owed,(1000000-CleanupPoints)/PointsPerOtherItem);
            if(credited>0)
            {
                CleanupPoints+=credited*PointsPerOtherItem;owed-=credited;
                recyclingPending[0]=(int)(owed/RecyclingBinCapacity);recyclingFill[0]=(int)(owed%RecyclingBinCapacity);
                changed=true;settled+=credited;LastRecyclingOutput=(credited*PointsPerOtherItem)+" recycling points";
            }
            int paid=0;bool progress=true;
            while(paid<Mathf.Clamp(budget,1,256)&&progress)
            {
                progress=false;
                for(int category=1;category<4&&paid<Mathf.Clamp(budget,1,256);category++)
                {
                    if(!TryPayRecyclingOutput(category,out _))continue;
                    progress=true;changed=true;paid++;settled++;
                }
            }
            if(changed||previousRandomState!=recyclingRewardState)Save();return settled;
        }

        public bool TryPurchaseHealthUpgrade()
        {
            if (HealthUpgradePurchased || CleanupPoints < 1) return false;
            CleanupPoints--;
            HealthUpgradePurchased = true;
            Save();
            return true;
        }

        public bool RestoreMagicalTree()
        {
            if (TreeRestored) return false;
            TreeRestored = true;
            Save();
            return true;
        }

        public bool TryFertilizeTree()
        {
            if (!TreeRestored || Fertilizer <= 0 || !CanStoreTreeApple) return false;
            Fertilizer--;
            TreeFertilizerApplications=Mathf.Min(10,TreeFertilizerApplications+1);
            if(DiamondTree)DiamondApples++;else GoldenApples++;
            // Commit the tutorial milestone together with the real inventory exchange.
            // Interrupted/cancelled animations never reach this transaction.
            if(Guidance.Enabled&&Guidance.specialistQuestStep>=5&&Guidance.treeQuestStep==2)
                Guidance.treeQuestStep=3;
            Save();
            return true;
        }

        public bool TryConsumeGoldenApple()
        {
            if (GoldenApples <= 0 || AppleHealthBonus >= 1000000) return false;
            GoldenApples--;
            AppleHealthBonus++;
            Save();
            return true;
        }

        public bool TryConsumeDiamondApple()
        {
            if(DiamondApples<=0||AppleHealthBonus>1000000-5)return false;
            DiamondApples--;AppleHealthBonus+=5;Save();return true;
        }

        public bool TryCraftAttackUpgrade()
        {
            if (AttackUpgradeCrafted || RecyclableMaterial < 1) return false;
            RecyclableMaterial--;
            AttackUpgradeCrafted = true;
            Save();
            return true;
        }

        public void RecordBaseAttackDamage(int damage) => BaseAttackDamage = Mathf.Max(1, damage);

        public bool TryConsumeHealCharge()
        {
            if (OrganicTreatment < 1) return false;
            OrganicTreatment--;
            Save();
            return true;
        }

        public int AbsorbDamage(int damage)
        {
            var absorbed = Mathf.Min(Mathf.Max(0, damage), VirtualArmor);
            VirtualArmor -= absorbed;
            if (absorbed > 0) Save();
            return absorbed;
        }

        public void CompleteBoss()
        {
            EndEquipmentRun();
            Map1Completed = Map2Completed = true;
            BossDefeated = true;
            Save();
            GameFlowUI.MarkVictory();
        }

        public CampaignSave Capture()
        {
            var wear = new List<ArmorWear>();foreach(var pair in armorSpent)wear.Add(new ArmorWear{key=pair.Key,spent=pair.Value});
            var bag = new SavedWaste[unsortedItems.Count];
            for (var index = 0; index < bag.Length; index++)
                bag[index] = new SavedWaste { id = unsortedItems[index].ItemId,
                    name = unsortedItems[index].DisplayName, category = (int)unsortedItems[index].Category,
                    spriteVariant = unsortedItems[index].SpriteVariant };
            return new CampaignSave { guidance=Guidance, femalePlayer=FemalePlayer, points = CleanupPoints, material = RecyclableMaterial,
                heals = OrganicTreatment, protectiveProgress = ProtectiveProgress, armor = VirtualArmor,
                sortedCount = SortedCount, healthUpgrade = HealthUpgradePurchased,
                attackUpgrade = AttackUpgradeCrafted, map1 = Map1Completed, map2 = Map2Completed,
                victory = BossDefeated, bag = bag,
                backpack = Inventory.Capture(), equippedWeapon = Inventory.WeaponKey, equippedArmor = Inventory.ArmorKey,
                knownRecipes = new List<string>(knownRecipes).ToArray(),
                armorWear=wear.ToArray(),equipmentRunActive=equipmentRunActive,
                treeRestored = TreeRestored, fertilizer = Fertilizer,
                autosorterBuilt=AutosorterBuilt,
                goldenApples = GoldenApples, appleHealthBonus = AppleHealthBonus,
                diamondApples=DiamondApples,treeFertilizerApplications=TreeFertilizerApplications,
                recyclingRewardState=recyclingRewardState,recyclingQueuedMaterials=(int[])recyclingQueuedMaterials.Clone(),
                recyclingFill = (int[])recyclingFill.Clone(), recyclingPending = (int[])recyclingPending.Clone() };
        }

        public void Restore(CampaignSave save)
        {
            GameSave.Validate(save);
            Guidance=save.guidance??new QuestOneProgress();
            // Unstarted legacy saves need a reachable Quest 1 instead of bypassing its briefing.
            // Keep earned destination access for campaigns that predate guide quests.
            if(!Guidance.Enabled&&!save.map1&&!save.map2&&!save.victory)Guidance.version=1;
            FemalePlayer=save.femalePlayer;
            unsortedItems.Clear();
            sortedItems.Clear();
            foreach (var item in save.bag)
                unsortedItems.Add(new CleanupProgress2D.CollectedWaste(item.id, item.name,
                    (WasteCategory)item.category, item.spriteVariant));
            previouslySorted = save.sortedCount;
            CleanupPoints = save.points;
            RecyclableMaterial = save.material;
            OrganicTreatment = save.heals;
            ProtectiveProgress = save.protectiveProgress;
            VirtualArmor = save.armor;
            HealthUpgradePurchased = save.healthUpgrade;
            AttackUpgradeCrafted = save.attackUpgrade;
            Map1Completed = save.map1;
            Map2Completed = save.map2;
            BossDefeated = save.victory;
            TreeRestored = save.treeRestored;
            AutosorterBuilt=save.autosorterBuilt;
            Fertilizer = save.fertilizer;
            GoldenApples = save.goldenApples;
            DiamondApples=save.diamondApples;TreeFertilizerApplications=save.treeFertilizerApplications;
            AppleHealthBonus = save.appleHealthBonus;
            BaseAttackDamage = 1;
            Inventory.Restore(save.backpack, save.equippedWeapon, save.equippedArmor);
            armorSpent.Clear();foreach(var wear in save.armorWear)armorSpent[wear.key]=wear.spent;equipmentRunActive=save.equipmentRunActive;
            knownRecipes.Clear(); foreach (var recipe in save.knownRecipes) knownRecipes.Add(recipe);
            recyclingFill = (int[])save.recyclingFill.Clone();
            recyclingPending = (int[])save.recyclingPending.Clone();
            recyclingRewardState=save.recyclingRewardState==0?123456789:save.recyclingRewardState;
            recyclingQueuedMaterials=(int[])save.recyclingQueuedMaterials.Clone();
            RefreshGuidanceUnlocks();
        }

        public void NewCampaign(bool femalePlayer=false)
        {
            Restore(new CampaignSave{femalePlayer=femalePlayer,guidance=new QuestOneProgress{version=1}});
            recyclingRewardState=System.Math.Max(1,System.Guid.NewGuid().GetHashCode()&0x7fffffff);
            Save();
        }

        public void Save(){RefreshGuidanceUnlocks();GameSave.Write(Capture());}
    }
}
