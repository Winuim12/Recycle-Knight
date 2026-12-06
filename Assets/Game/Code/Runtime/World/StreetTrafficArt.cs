using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class StreetTrafficArt : ScriptableObject
    {
        public Sprite[] scooter=new Sprite[12],wheelie=new Sprite[12],bicycle=new Sprite[12];
        public Sprite[] car=new Sprite[12];
        public Sprite Frame(int kind,StudentFacing facing,int frame)
        {
            var frames=kind==0?scooter:kind==1?wheelie:kind==2?bicycle:car;
            int row=facing==StudentFacing.Left?2:(int)facing;
            int index=row*4+Mathf.Clamp(frame,0,3);
            return frames!=null&&index<frames.Length?frames[index]:null;
        }
    }
}
