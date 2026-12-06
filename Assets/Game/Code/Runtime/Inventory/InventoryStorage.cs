using System;
using System.Collections.Generic;

namespace RecycleKnight.Prototype
{
    [Serializable]
    public sealed class BackpackItem
    {
        public string id, name, kind, variant;
        public int quantity;
        public BackpackItem Copy() => new BackpackItem { id=id, name=name, kind=kind, variant=variant, quantity=quantity };
        public string Key => id + "\u001f" + kind + "\u001f" + (variant ?? "");
    }

    // Equipment selection reserves one owned item; it never removes it from storage.
    // Combat effects and visible equipment overlays belong to Task9.
    public sealed class InventoryStorage
    {
        private readonly List<BackpackItem> items = new List<BackpackItem>();
        public IReadOnlyList<BackpackItem> Items => items;
        public string WeaponKey { get; private set; }
        public string ArmorKey { get; private set; }
        public BackpackItem Equipped(string kind)
        {
            string key=kind=="weapon"?WeaponKey:ArmorKey;
            return items.Find(x=>x.Key==key&&x.kind==kind&&x.quantity>0);
        }
        public bool Equip(string key,string kind)
        {
            if(kind!="weapon"&&kind!="armor")return false;
            if(!items.Exists(x=>x.Key==key&&x.kind==kind&&x.quantity>0))return false;
            if(kind=="weapon")WeaponKey=key;else ArmorKey=key;
            return true;
        }
        public void Unequip(string kind) { if(kind=="weapon")WeaponKey=null;else if(kind=="armor")ArmorKey=null; }
        public int Quantity(string id,string kind,string variant="")
        {var item=items.Find(x=>x.id==id&&x.kind==kind&&(x.variant??"")==variant);return item?.quantity??0;}
        public bool Consume(string id,string kind,int quantity)
        {
            if(quantity<0)return false;if(quantity==0)return true;
            var item=items.Find(x=>x.id==id&&x.kind==kind&&string.IsNullOrEmpty(x.variant));
            if(item==null||item.quantity<quantity)return false;
            item.quantity-=quantity;if(item.quantity==0)items.Remove(item);return true;
        }
        public bool Add(string id,string name,string kind,int quantity,string variant="")
        {
            if(string.IsNullOrEmpty(id)||string.IsNullOrEmpty(name)||quantity<=0||quantity>1000000||
                (kind!="material"&&kind!="weapon"&&kind!="armor"&&kind!="item"))return false;
            var added=new BackpackItem{id=id,name=name,kind=kind,variant=variant??"",quantity=quantity};
            var existing=items.Find(x=>x.Key==added.Key);
            if(existing!=null){if(existing.quantity>1000000-quantity)return false;existing.quantity+=quantity;}
            else items.Add(added);
            return true;
        }
        public BackpackItem[] Capture()
        {
            var result=new BackpackItem[items.Count];for(int i=0;i<items.Count;i++)result[i]=items[i].Copy();return result;
        }
        public void Restore(BackpackItem[] saved,string weapon,string armor)
        {
            items.Clear();WeaponKey=ArmorKey=null;
            if(saved!=null)foreach(var item in saved)Add(item.id,item.name,item.kind,item.quantity,item.variant);
            Equip(weapon,"weapon");Equip(armor,"armor");
        }
    }
}
