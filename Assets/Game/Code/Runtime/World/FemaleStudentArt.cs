using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class FemaleStudentArt : ScriptableObject
    {
        [System.Serializable] public sealed class View
        {
            public Sprite hair,head,closedHead;
            public float hairHeight=.62f;
            public Vector2 hairAnchor=new Vector2(0,.85f);
        }
        public View[] views=new View[3];
        public View Get(StudentFacing face)=>views[face==StudentFacing.Left?2:(int)face];
        public static FemaleStudentArt Load()=>GameAssets.Load<FemaleStudentArt>("Characters/FemaleStudentArt");
    }
}
