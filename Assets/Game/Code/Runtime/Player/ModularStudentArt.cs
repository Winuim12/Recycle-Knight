using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class ModularStudentArt : ScriptableObject
    {
        public int formatVersion;
        public enum BodyPart { Hair,Head,Torso,LeftArm,RightArm,Legs }
        [System.Serializable]public sealed class Pose
        {
            public string label;
            public Texture2D texture;
            public Rect sourceRect;
            public float pixelsPerUnit;
            public StudentFacing facing;
            public Sprite[] parts=new Sprite[6];
        }
        public Pose[] poses;
        public GameObject bodyPrefab;
        public Pose Find(Sprite source)
        {
            if(source==null||poses==null)return null;
            foreach(var pose in poses)
                if(pose.texture==source.texture&&pose.sourceRect==source.rect&&Mathf.Approximately(pose.pixelsPerUnit,source.pixelsPerUnit))return pose;
            return null;
        }
    }
}
