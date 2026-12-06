using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class ModularStudentRigArt : ScriptableObject
    {
        [System.Serializable] public sealed class View
        {
            public Sprite hair,head,torso,leftArm,rightArm,legs;
            public Sprite[] punch=new Sprite[6];
            public Sprite[] walk=new Sprite[4];
            // Normalized shoulder locations within each trimmed punch sprite.
            public Vector2[] punchShoulders=new Vector2[6];
            public float hairHeight=.42f;
            public Vector2 hairAnchor=new Vector2(0,.70f);
            public Vector2 headAnchor=new Vector2(0,.14f);
            public float shoulderY=.13f;
            public float torsoHeight=.44f,headHeight=.43f,legHeight=.42f,armHeight=.37f;
            public float shoulderX=.20f,sideShoulderX=-.04f;
            public Vector2 waistAnchor=new Vector2(0,-.13f),torsoAnchor=new Vector2(0,-.20f);
            public Sprite[] armorTorso=new Sprite[3];
            public Sprite[] armorHelmet=new Sprite[3];
        }
        public View[] views=new View[3];
        public Material material;
        public View Get(StudentFacing facing)=>views[(int)facing==3?2:(int)facing];
    }
}
