using UnityEngine;
namespace RecycleKnight.Prototype
{
    public sealed class TreeCareArt : ScriptableObject
    {
        public Sprite[] trees=new Sprite[2];
        public Sprite[] arms=new Sprite[18];
        public float[] sleevePixels=new float[3];
        public static TreeCareArt Load()=>GameAssets.Load<TreeCareArt>("TreeCare/TreeCareArt");
        public Sprite Arm(StudentFacing face,int frame)=>arms[(face==StudentFacing.Left?2:(int)face)*6+Mathf.Clamp(frame,0,5)];
    }
}
