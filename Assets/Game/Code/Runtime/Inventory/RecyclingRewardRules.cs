using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Initial tuning, not final economy balance. Existing10-item bin capacity is retained.
    public sealed class RecyclingRewardRules : ScriptableObject
    {
        [Min(1)]public int pointsPerOtherItem=1;
        [Min(1)]public int fertilizerPerFullBin=1;
        [Min(1)]public int materialsPerFullBin=1;
        [Range(0,1)]public float recycledPlasticChance=.5f;
        [Range(0,1)]public float batteryChance=.5f;
        public static RecyclingRewardRules Load()=>GameAssets.Load<RecyclingRewardRules>("RecyclingRewardRules");
    }
}
