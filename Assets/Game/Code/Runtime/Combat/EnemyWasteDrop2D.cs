using UnityEngine;
namespace RecycleKnight.Prototype
{
    public sealed class EnemyWasteDrop2D : MonoBehaviour
    {
        private ProceduralCleanupMap2D map;
        private int index;
        private WasteCategory[] categories;
        private bool resolved;
        public void Initialize(ProceduralCleanupMap2D owner, int id, WasteCategory kind)
            =>Initialize(owner,id,new[]{kind});
        public void Initialize(ProceduralCleanupMap2D owner, int id, WasteCategory[] kinds)
        {
            map = owner; index = id; categories = (WasteCategory[])kinds.Clone();
            GetComponent<TargetHealth2D>().Defeated += Drop;
        }
        private void Drop(TargetHealth2D health)
        {
            if (resolved || map == null) return;
            resolved = true;
            CleanupRecoveryEffect2D.Spawn(transform.position);
            for(int i=0;i<categories.Length;i++)
                map.CreateWaste("enemy-"+index+"-drop-"+i,categories[i],map.DropPosition(transform.position),i%2,true);
        }
    }
}
