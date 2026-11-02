using System;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Presentation only; HomeBusStop2D owns proximity, input and actual travel.
    public static class BusDestinationMenu
    {
        private static Texture2D map;
        private static readonly string[] Titles = { "HCMUT — Home campus", "Polluted Park — Map 1", "Toxic Wetland — Map 2", "Landfill — Final boss" };
        private static readonly string[] Labels = { "HCMUT", "Polluted Park", "Toxic Wetland", "Landfill" };
        private static readonly string[] Objectives = {
            "Recycle trash, tend the golden tree and prepare for your next trip.",
            "Defeat the bag monsters and collect every item to restore the park.",
            "Clear the industrial wetland. Acid pools recover as pollution is removed.",
            "Face the giant trash pile in an open square arena." };
        private static readonly string[] Hazards = {
            "Your current bus stop.", "Hazards: biting trash-bag monsters.",
            "Hazards: bag monsters, drum spitters and acid pools.",
            "Hazards: slams, scrap projectiles and five-spoke beams." };
        private static readonly Vector2[] Positions = { new Vector2(.17f,.73f), new Vector2(.39f,.39f), new Vector2(.65f,.70f), new Vector2(.80f,.26f) };
        public static string SceneFor(int stop) => stop == 1 ? "PrototypeMap" : stop == 2 ? "PrototypeMap2" : stop == 3 ? "FinalBoss" : null;
        public static bool Available(int stop, PrototypeRunState state) => state != null &&
            state.Map1Available&&
            (stop == 1 || (stop == 2 && state.Map2Available) || (stop == 3 && state.Map2Completed && (!state.Guidance.Enabled||state.Guidance.bossUnlocked)));
        public static string LockedReason(int stop,PrototypeRunState state)=>!state.Map1Available?
            "Finish talking to An in Quest 1 to unlock Map 1.":stop==2?
            (!state.Map1Completed?"Clear Map 1 successfully to reach Map 2.":
                "Complete Quest 5 so Quest 6 appears to unlock Map 2."):
            stop==3&&state.Guidance.Enabled?(state.Map2Completed?"Talk to An after clearing Map 2 to unlock the boss destination.":
                "Clear Map 2 successfully, then talk to An."):
            state.Guidance.Enabled?"Follow your guide quests to unlock this destination.":"Clear Map 2 successfully to unlock the final boss.";
        private static bool Completed(int stop, PrototypeRunState state) => stop == 1 ? state.Map1Completed : stop == 2 ? state.Map2Completed : stop == 3 && state.BossDefeated;
        private static string Status(int stop, PrototypeRunState state) => stop == 0 ? "CURRENT LOCATION — You are here" :
            !Available(stop,state) ? "LOCKED — "+LockedReason(stop,state) :
            Completed(stop,state) ? "COMPLETED — Replay available" : "AVAILABLE";
        public static void Draw(PrototypeRunState state, int selected, Action<int> select, Action travel, Action close, string message)
        {
            if (state == null) return;
            selected = Mathf.Clamp(selected,0,3);
            float scale = Mathf.Max(.01f, Mathf.Min(Screen.width / 1280f, Screen.height / 800f));
            float width = Screen.width / scale, height = Screen.height / scale;
            var p = new Rect((width - 1180) / 2, (height - 752) / 2, 1180, 752);
            PixelUITheme.Fill(new Rect(0,0,width,height),new Color(0,0,0,.55f)); PixelUITheme.Panel(p);
            GUI.Label(new Rect(p.x+26,p.y+16,850,38),"BUS ROUTES",PixelUITheme.Label(29,true));
            GUI.Label(new Rect(p.x+26,p.y+56,970,28),"Choose your next cleanup destination.",PixelUITheme.Label(20));
            if(PixelUITheme.Button(new Rect(p.xMax-112,p.y+22,84,36),"Close")){close();return;}
            var frame = new Rect(p.x+26,p.y+100,p.width-52,384); PixelUITheme.Slot(frame);
            var area = new Rect(frame.x+5,frame.y+5,frame.width-10,frame.height-10);
            if(map==null)map=GameAssets.Load<Texture2D>("UI/BusRouteMap-v1");
            if(map!=null)
            {
                float factor=Mathf.Min(area.width/map.width,area.height/map.height);
                area=new Rect(area.center.x-map.width*factor/2,area.center.y-map.height*factor/2,map.width*factor,map.height*factor);
                GUI.DrawTexture(area,map,ScaleMode.StretchToFill,true);
            }
            for(int i=0;i<4;i++)
            {
                var centre=new Vector2(area.x+Positions[i].x*area.width,area.y+Positions[i].y*area.height);
                var pin=new Rect(centre.x-23,centre.y-23,46,46);
                if(selected==i)
                {
                    PixelUITheme.Fill(new Rect(pin.x-6,pin.y-6,58,58),new Color32(32,32,32,255));
                    PixelUITheme.Fill(new Rect(pin.x-3,pin.y-3,52,52),new Color32(255,221,112,255));
                }
                if(PixelUITheme.Button(pin,i==0?"H":i.ToString(),22))select(i);
                bool locked=i>0&&!Available(i,state);
                var caption=new Rect(centre.x-85,pin.yMax+6,170,locked||i==0?48:30);
                if(PixelUITheme.Button(caption,Labels[i]+(locked?"\nLOCKED":i==0?"\nYou are here":""),16))select(i);
                if(locked)DrawLock(new Rect(pin.xMax-8,pin.y-10,18,20));
            }
            GUI.Label(new Rect(p.x+30,p.y+491,p.width-60,24),"H  Current stop       1 / 2  Cleanup areas       3  Final boss       Lock  Follow destination requirements",PixelUITheme.Label(16));
            var details=new Rect(p.x+26,p.y+524,p.width-52,130); PixelUITheme.Slot(details);
            PixelUITheme.Fill(new Rect(details.x+4,details.y+4,details.width-8,details.height-8),new Color32(222,222,222,255));
            GUI.Label(new Rect(details.x+16,details.y+9,details.width-32,30),Titles[selected],PixelUITheme.Label(23,true));
            GUI.Label(new Rect(details.x+16,details.y+43,details.width-32,25),Objectives[selected],PixelUITheme.Label(19));
            GUI.Label(new Rect(details.x+16,details.y+70,details.width-32,24),Hazards[selected],PixelUITheme.Label(17));
            GUI.Label(new Rect(details.x+16,details.y+99,details.width-32,25),Status(selected,state),PixelUITheme.Label(18,true));
            GUI.Label(new Rect(p.x+28,p.y+672,750,27),string.IsNullOrEmpty(message)?"Click a stop or press 1 / 2 / 3 to select. Enter to travel.":message,PixelUITheme.Label(17));
            GUI.Label(new Rect(p.x+28,p.y+707,650,23),"E / Esc: close   |   Upgrades are optional.",PixelUITheme.Label(16));
            bool enabled=GUI.enabled;GUI.enabled=enabled&&Available(selected,state);
            string action=selected==0?"Already here":!Available(selected,state)?"Destination locked":selected==3?"Travel to boss":"Travel to Map "+selected;
            if(PixelUITheme.Button(new Rect(p.xMax-306,p.y+682,278,46),action,21))travel();
            GUI.enabled=enabled;
        }
        private static void DrawLock(Rect r)
        {
            PixelUITheme.Fill(new Rect(r.x+3,r.y,12,12),new Color32(32,32,32,255));
            PixelUITheme.Fill(new Rect(r.x+6,r.y+3,6,7),new Color32(221,221,221,255));
            PixelUITheme.Fill(new Rect(r.x,r.y+8,18,12),new Color32(32,32,32,255));
            PixelUITheme.Fill(new Rect(r.x+3,r.y+11,12,6),new Color32(238,205,108,255));
        }
    }
}
