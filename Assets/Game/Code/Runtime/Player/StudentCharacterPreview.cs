using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Same independent module proportions as gameplay; no male full-body fallback in inventory.
    public static class StudentCharacterPreview
    {
        public static void Draw(Rect area,bool female,bool showArmor=false)
        {
            var art=GameAssets.Load<ModularStudentRigArt>("Characters/ModularStudentRigArt");if(art==null)return;
            var v=art.Get(StudentFacing.Down);var girl=female?FemaleStudentArt.Load()?.Get(StudentFacing.Down):null;
            float scale=Mathf.Min(area.width/1.1f,area.height/1.5f);var centre=new Vector2(area.center.x,area.yMax-.55f*scale);
            void Part(Sprite s,Vector2 anchor,float height)
            {
                if(s==null)return;float fit=height/Mathf.Max(.001f,s.rect.height/s.pixelsPerUnit);
                float unit=fit/s.pixelsPerUnit;float left=anchor.x-s.pivot.x*unit,top=anchor.y+(s.rect.height-s.pivot.y)*unit;
                var r=new Rect(centre.x+left*scale,centre.y-top*scale,s.rect.width*unit*scale,s.rect.height*unit*scale);
                var uv=s.rect;RecyclingStationArt.Draw(r,s.texture,new Rect(uv.x/s.texture.width,uv.y/s.texture.height,uv.width/s.texture.width,uv.height/s.texture.height));
            }
            string armor=showArmor?PrototypeRunState.GetOrCreate().Inventory.Equipped("armor")?.id:null;
            int set=armor=="plastic-armor"?0:armor=="metal-armor"?1:armor=="energy-armor"?2:-1;
            Part(v.legs,v.waistAnchor,v.legHeight);
            Part(v.leftArm,new Vector2(v.shoulderX,v.shoulderY),v.armHeight);
            Part(set>=0?v.armorTorso[set]:v.torso,v.torsoAnchor,v.torsoHeight);
            Part(girl!=null?girl.head:v.head,v.headAnchor,v.headHeight);
            Part(set>=0?v.armorHelmet[set]:girl!=null?girl.hair:v.hair,
                set>=0||girl==null?v.hairAnchor:girl.hairAnchor,set>=0||girl==null?v.hairHeight:girl.hairHeight);
            Part(v.rightArm,new Vector2(-v.shoulderX,v.shoulderY),v.armHeight);
        }
    }
}
