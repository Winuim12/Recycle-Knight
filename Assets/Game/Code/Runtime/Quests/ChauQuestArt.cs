using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class ChauQuestArt : ScriptableObject
    {
        public Sprite[] walk=new Sprite[18],build=new Sprite[18];
        public static ChauQuestArt Load()=>GameAssets.Load<ChauQuestArt>("Quests/QuestSix/ChauQuestArt");
        public Sprite Pose(bool building,StudentFacing direction,int frame)
        {
            int row=direction==StudentFacing.Left?2:(int)direction;
            var poses=building?build:walk;int index=row*6+Mathf.Clamp(frame,0,5);
            return poses!=null&&poses.Length>index?poses[index]:null;
        }
    }
}
