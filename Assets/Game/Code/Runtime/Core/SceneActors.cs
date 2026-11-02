using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Explicit lifecycle registration includes tutorial suspensions and runtime boss summons.
    public static class SceneActors
    {
        private static readonly HashSet<TargetHealth2D> enemies=new HashSet<TargetHealth2D>();
        private static readonly HashSet<WasteItem2D> waste=new HashSet<WasteItem2D>();
        private static readonly HashSet<StationGuideNPC2D> guides=new HashSet<StationGuideNPC2D>();
        public static IEnumerable<TargetHealth2D> Enemies=>enemies;
        public static IEnumerable<WasteItem2D> Waste=>waste;
        public static IEnumerable<StationGuideNPC2D> Guides=>guides;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset(){enemies.Clear();waste.Clear();guides.Clear();}
        public static void Register(TargetHealth2D item)=>enemies.Add(item);
        public static void Remove(TargetHealth2D item)=>enemies.Remove(item);
        public static void Register(WasteItem2D item)=>waste.Add(item);
        public static void Remove(WasteItem2D item)=>waste.Remove(item);
        public static void Register(StationGuideNPC2D item)=>guides.Add(item);
        public static void Remove(StationGuideNPC2D item)=>guides.Remove(item);
    }
}
