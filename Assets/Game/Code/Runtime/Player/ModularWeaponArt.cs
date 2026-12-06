using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class ModularWeaponArt : ScriptableObject
    {
        [System.Serializable] public sealed class HandView
        {
            public Sprite[] arms=new Sprite[5];
            public Vector2[] grips=new Vector2[5];
        }
        [System.Serializable] public sealed class Weapon
        {
            public string id;
            public Sprite[] views=new Sprite[3];
            public float[] forwardAngles=new float[3];
            public float span=.6f;
            public ActionView[] actions;
        }
        [System.Serializable] public sealed class ActionView
        {
            public Sprite[] frames=new Sprite[6];
            // Local scale relative to imported PPU, measured at the authored sleeve cap.
            public float[] scales=new float[6];
        }
        public HandView[] hands=new HandView[3];
        public Weapon[] weapons=new Weapon[4];
        public Weapon Find(string id)
        {
            if(string.IsNullOrEmpty(id)||weapons==null)return null;
            foreach(var weapon in weapons)if(weapon!=null&&weapon.id==id)return weapon;
            return null;
        }
    }
}
