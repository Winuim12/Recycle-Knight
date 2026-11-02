using UnityEngine;

namespace RecycleKnight.Prototype
{
    public static class QuestNavigation
    {
        private static GUIStyle compactQuestStyle;
        public static void Draw(string objective,Vector3 target,QuestOneArt art,string prompt=null)
        {
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try
            {
                GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.depth=-70;
                float scale=Mathf.Clamp(Screen.height/720f,.65f,1.5f);
                // Home quest text is drawn once below the compact resource counters by GameStatusHUD.
                if(!string.IsNullOrEmpty(objective)&&UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="HCMUTHome")
                {
                    float hudScale=Mathf.Clamp(Mathf.Min(Screen.width/960f,Screen.height/720f),.65f,1.15f);
                    var area=new Rect(12*hudScale,168*hudScale,Mathf.Min(248*hudScale,Screen.width-24*hudScale),86*hudScale);
                    PixelUITheme.Panel(area);
                    if(compactQuestStyle==null){compactQuestStyle=new GUIStyle(PixelUITheme.Label(15,true));compactQuestStyle.wordWrap=true;}
                    compactQuestStyle.fontSize=Mathf.RoundToInt(15*hudScale);
                    GUI.Label(new Rect(area.x+10*hudScale,area.y+8*hudScale,area.width-20*hudScale,area.height-16*hudScale),objective,compactQuestStyle);
                }
                if(Camera.main!=null)
                {
                    var point=Camera.main.WorldToScreenPoint(target+Vector3.up*.7f);
                    float x=Mathf.Clamp(point.x,28,Screen.width-28),y=Mathf.Clamp(Screen.height-point.y,200*scale,Screen.height-85*scale);
                    var icon=new Rect(x-22*scale,y-25*scale+Mathf.Sin(Time.unscaledTime*3)*4,44*scale,44*scale);
                    if(art!=null)art.DrawIcon(icon,7);
                    if(prompt!=null){var p=new Rect(x-100*scale,y+25*scale,200*scale,32*scale);PixelUITheme.Panel(p);GUI.Label(p,prompt,PixelUITheme.Label(Mathf.RoundToInt(15*scale),true,TextAnchor.MiddleCenter));}
                }
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }
    }
}
