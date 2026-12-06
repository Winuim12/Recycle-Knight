using System;
using System.IO;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    [Serializable]
    public sealed class SavedWaste
    {
        public string id;
        public string name;
        public int category;
        public WasteSpriteVariant spriteVariant;
    }

    [Serializable]
    public sealed class CampaignSave
    {
        public QuestOneProgress guidance;
        public int version = 1;
        public int points, material, heals, protectiveProgress, armor, sortedCount;
        public bool healthUpgrade, attackUpgrade, map1, map2, victory;
        public bool femalePlayer;
        public SavedWaste[] bag = new SavedWaste[0];
        public int[] recyclingFill = new int[4];
        public int[] recyclingPending = new int[4];
        public int recyclingRewardState;
        public int[] recyclingQueuedMaterials = new int[4];
        public bool treeRestored;
        public bool autosorterBuilt;
        public int fertilizer, goldenApples, appleHealthBonus;
        public int treeFertilizerApplications, diamondApples;
        public BackpackItem[] backpack = new BackpackItem[0];
        public string equippedWeapon, equippedArmor;
        public string[] knownRecipes = new string[0];
        public bool equipmentRunActive;
        public ArmorWear[] armorWear = new ArmorWear[0];
    }

    public static class GameSave
    {
        // Verification uses a workspace path, leaving the player's real slot untouched.
        public static string OverridePath;
        public static string LastError { get; private set; }
        public static string SavePath => OverridePath ?? Path.Combine(Application.persistentDataPath, "campaign-v1.json");
        public static bool HasSave => TryLoad(out _, out _);

        public static bool Write(CampaignSave save)
        {
            try
            {
                Validate(save);
                var path = SavePath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path + ".tmp", JsonUtility.ToJson(save, true));
                if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
                else File.Move(path + ".tmp", path);
                LastError = null;
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                LastError = "Could not save progress: " + error.Message;
                Debug.LogWarning(LastError);
                return false;
            }
        }

        public static bool TryLoad(out CampaignSave save, out string error)
        {
            save = null;
            error = null;
            if (!File.Exists(SavePath)) return false;
            if (Read(SavePath, out save, out error)) return true;
            if (Read(SavePath + ".bak", out save, out _))
            {
                error = "Recovered the previous safe save.";
                return true;
            }
            return false;
        }

        private static bool Read(string path, out CampaignSave save, out string error)
        {
            save = null;
            error = null;
            try
            {
                if (!File.Exists(path)) return false;
                if (new FileInfo(path).Length > 32 * 1024 * 1024) throw new ArgumentException("Save is too large.");
                save = JsonUtility.FromJson<CampaignSave>(File.ReadAllText(path));
                Validate(save);
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                save = null;
                error = "The saved game could not be read. New Game will create a fresh save.";
                return false;
            }
        }

        public static void Validate(CampaignSave save)
        {
            if(save!=null&&save.guidance!=null&&(save.guidance.version<0||save.guidance.version>1||save.guidance.map1Runs<0||save.guidance.map1Runs>1000000))
                throw new ArgumentException("Invalid guide quest data.");
            if(save!=null&&save.guidance!=null&&(save.guidance.recyclingQuestStep<0||save.guidance.recyclingQuestStep>6||save.guidance.recyclingSortedBaseline<0||save.guidance.recyclingSortedBaseline>1000000))
                throw new ArgumentException("Invalid recycling guide data.");
            if(save!=null&&save.guidance!=null&&(save.guidance.specialistQuestStep<0||save.guidance.specialistQuestStep>6))
                throw new ArgumentException("Invalid specialist guide data.");
            if(save!=null&&save.guidance!=null&&(save.guidance.treeQuestStep<0||save.guidance.treeQuestStep>4))
                throw new ArgumentException("Invalid magical tree guide data.");
            if(save!=null&&save.guidance!=null&&(save.guidance.craftingQuestStep<0||save.guidance.craftingQuestStep>4))
                throw new ArgumentException("Invalid crafting guide data.");
            if(save!=null&&save.guidance!=null&&(save.guidance.autosorterQuestStep<0||save.guidance.autosorterQuestStep>6))
                throw new ArgumentException("Invalid autosorter guide data.");
            if (save == null || save.version != 1 || save.bag == null || save.bag.Length > 100000)
                throw new ArgumentException("Unsupported save data.");
            if (save.backpack == null) save.backpack = new BackpackItem[0];
            if (save.knownRecipes == null) save.knownRecipes = new string[0];
            if (save.armorWear == null) save.armorWear = new ArmorWear[0];
            if (save.armorWear.Length > 10000) throw new ArgumentException("Invalid armor wear.");
            var wearKeys = new System.Collections.Generic.HashSet<string>();
            foreach (var wear in save.armorWear)
                if (wear == null || string.IsNullOrEmpty(wear.key) || wear.spent < 0 || wear.spent > 3 || !wearKeys.Add(wear.key))
                    throw new ArgumentException("Invalid armor wear.");
            if (save.knownRecipes.Length > 64) throw new ArgumentException("Invalid recipe knowledge.");
            var recipeKeys = new System.Collections.Generic.HashSet<string>();
            foreach (var recipe in save.knownRecipes)
                if (string.IsNullOrEmpty(recipe) || recipe.Length > 128 || !recipeKeys.Add(recipe))
                    throw new ArgumentException("Invalid recipe knowledge.");
            if (save.backpack.Length > 10000) throw new ArgumentException("Invalid backpack size.");
            var keys = new System.Collections.Generic.HashSet<string>();
            foreach (var item in save.backpack)
            {
                if (item == null || string.IsNullOrEmpty(item.id) || string.IsNullOrEmpty(item.name) ||
                    item.id.Length > 128 || item.name.Length > 256 || (item.variant?.Length ?? 0) > 256 ||
                    (item.kind != "material" && item.kind != "weapon" && item.kind != "armor" && item.kind != "item") ||
                    item.quantity <= 0 || item.quantity > 1000000 || !keys.Add(item.Key))
                    throw new ArgumentException("Invalid backpack item.");
            }
            foreach (var value in new[] { save.points, save.material, save.heals, save.protectiveProgress, save.armor, save.sortedCount,
                save.fertilizer, save.goldenApples, save.diamondApples, save.appleHealthBonus })
                if (value < 0 || value > 1000000) throw new ArgumentException("Invalid resource count.");
            if(save.treeFertilizerApplications<0||save.treeFertilizerApplications>10)
                throw new ArgumentException("Invalid tree upgrade progress.");
            if ((save.map2 && !save.map1) || (save.victory && !save.map2))
                throw new ArgumentException("Invalid destination progress.");
            // Optional additions to the existing v1 format: old saves keep their earned
            // resources and start with empty new bins, without retroactive rewards.
            if (save.recyclingFill == null) save.recyclingFill = new int[4];
            if (save.recyclingRewardState < 0) throw new ArgumentException("Invalid recycling reward state.");
            if (save.recyclingPending == null) save.recyclingPending = new int[4];
            if (save.recyclingQueuedMaterials == null) save.recyclingQueuedMaterials = new int[4];
            if (save.recyclingQueuedMaterials.Length != 4) throw new ArgumentException("Invalid queued recycling materials.");
            for(int i=0;i<4;i++)
            {
                int queued=save.recyclingQueuedMaterials[i];
                if(queued!=0&&(i==1?(queued!=1&&queued!=2):i==3?(queued!=3&&queued!=4):true))
                    throw new ArgumentException("Invalid queued recycling material.");
            }
            if (save.recyclingFill.Length != 4 || save.recyclingPending.Length != 4)
                throw new ArgumentException("Invalid recycling data.");
            for (int i = 0; i < 4; i++)
                if (save.recyclingFill[i] < 0 || save.recyclingFill[i] >= PrototypeRunState.RecyclingBinCapacity ||
                    save.recyclingPending[i] < 0 || save.recyclingPending[i] > 1000000)
                    throw new ArgumentException("Invalid recycling count.");
            foreach (var item in save.bag)
                if (item == null || string.IsNullOrEmpty(item.id) || string.IsNullOrEmpty(item.name) ||
                    item.category < 0 || item.category > 3) throw new ArgumentException("Invalid bag entry.");
        }
    }
}
