using System.Collections.Generic;

namespace RecycleKnight.Prototype
{
    public sealed class InventorySlotView
    {
        public string key, name, kind, icon;
        public WasteCategory category;
        public int count;
        public bool trash;
    }

    // Read-only projection: grouping never edits live visit/banked trash records.
    public static class InventoryViewData
    {
        public const int StackLimit = 999;
        public static List<InventorySlotView> Trash(PrototypeRunState state, CleanupProgress2D visit)
        {
            var slots=new List<InventorySlotView>();
            var groups=new Dictionary<string,InventorySlotView>();
            var ordered=new List<InventorySlotView>();
            void Append(IReadOnlyList<CleanupProgress2D.CollectedWaste> items)
            {
                foreach(var item in items)
                {
                    // ItemId identifies a spawned record, not its kind. Keep records
                    // untouched while stacking identical display kinds/categories.
                    string key="trash:"+(int)item.Category+":"+item.DisplayName;
                    if(groups.TryGetValue(key,out var group))group.count++;
                    else
                    {
                        group=new InventorySlotView{key=key,name=item.DisplayName,kind="trash",icon=item.ItemId,
                            category=item.Category,trash=true,count=1};
                        groups.Add(key,group);ordered.Add(group);
                    }
                }
            }
            Append(state.UnsortedItems);if(visit!=null)Append(visit.Bag);
            foreach(var group in ordered)Add(slots,group.key,group.name,group.kind,group.icon,group.count,true,group.category);
            return slots;
        }
        public static List<InventorySlotView> Backpack(PrototypeRunState state)
        {
            var slots=new List<InventorySlotView>();
            foreach(var item in state.Inventory.Items)
                Add(slots,item.Key,item.name,item.kind,item.id,item.quantity);
            Add(slots,"fertilizer","Fertilizer","item","fertilizer",state.Fertilizer);
            Add(slots,"golden-apple","Golden apple","item","golden-apple",state.GoldenApples);
            Add(slots,"diamond-apple","Diamond apple","item","diamond-apple",state.DiamondApples);
            // Preserve/display older earned resources without relabelling them as new materials.
            Add(slots,"legacy-material","Legacy recyclable material","item","legacy-material",state.RecyclableMaterial);
            Add(slots,"legacy-treatment","Organic healing charge","item","legacy-treatment",state.HealCharges);
            return slots;
        }
        private static void Add(List<InventorySlotView> slots,string key,string name,string kind,string icon,
            int count,bool trash=false,WasteCategory category=WasteCategory.Other)
        {
            if(count<=0)return;
            // Each source is already grouped by a unique key; append overflow stacks.
            while(count>0)
            {
                int add=System.Math.Min(count,StackLimit);
                slots.Add(new InventorySlotView{key=key,name=name,kind=kind,icon=icon,count=add,trash=trash,category=category});
                count-=add;
            }
        }
    }
}
