using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class QuestOneArt : ScriptableObject
    {
        // An, Châu, Bình, male player, female player. All portraits face camera, never flipped.
        public Texture2D[] happy=new Texture2D[5];
        public Texture2D[] concerned=new Texture2D[5];
        public Texture2D icons;
        public Sprite[] anWalk=new Sprite[18];
        public static QuestOneArt Load()=>GameAssets.Load<QuestOneArt>("Quests/QuestOne/QuestOneArt");
        public Sprite Walk(StudentFacing facing,int frame)=>anWalk[(facing==StudentFacing.Left?2:(int)facing)*6+Mathf.Clamp(frame,0,5)];
        public void DrawPortrait(Rect area,int actor,bool frown,int mouth)
        {
            var texture=frown&&concerned[actor]!=null?concerned[actor]:happy[actor];
            if(texture==null)return;
            float aspect=(texture.width/3f)/texture.height;
            float h=Mathf.Min(area.height,area.width/aspect),w=h*aspect;
            var rect=new Rect(area.center.x-w*.5f,area.yMax-h,w,h);
            GUI.DrawTextureWithTexCoords(rect,texture,new Rect(Mathf.Clamp(mouth,0,2)/3f,0,1f/3,1),true);
        }
        public void DrawIcon(Rect area,int cell)
        {
            if(icons==null)return;
            GUI.DrawTextureWithTexCoords(area,icons,new Rect((cell%4)/4f,1-(cell/4+1)/2f,.25f,.5f),true);
        }
    }
}
