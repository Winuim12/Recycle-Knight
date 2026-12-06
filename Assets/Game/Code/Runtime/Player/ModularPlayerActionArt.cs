using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class ModularPlayerActionArt : ScriptableObject
    {
        [System.Serializable] public sealed class View
        {
            public Sprite[] pickup=new Sprite[6];
            public Vector2[] clawTips=new Vector2[6];
            public Sprite bag,closedHead;
            public float sleevePixels,bagSleevePixels;
            public Vector2 bagMouth=new Vector2(.5f,.40f);
            public float sleeveWidth=.14f;
        }
        public View[] views=new View[3];
        public View Get(StudentFacing facing)=>views[facing==StudentFacing.Left?2:(int)facing];
    }
}
