using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class EquipmentArt : ScriptableObject
    {
        public Texture2D tube,weapons,plasticArmor,metalArmor,energyArmor,meleeBody,gunBody;
        public Texture2D tubeFrames,broomFrames,swordFrames,gunFrames;
        public Material overlayMaterial;
        private readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        private readonly Dictionary<Texture2D,Color32[]> pixels=new Dictionary<Texture2D,Color32[]>();
        private readonly Dictionary<Sprite,float> visibleTops=new Dictionary<Sprite,float>();
        public static EquipmentArt Load()=>GameAssets.Load<EquipmentArt>("EquipmentArt");
        public float VisibleTop(Sprite sprite)
        {
            if(sprite==null)return .7f;if(visibleTops.TryGetValue(sprite,out float top))return top;
            var tight=Tight(sprite.texture,sprite.rect);
            top=(tight.yMax-sprite.rect.y-sprite.pivot.y)/sprite.pixelsPerUnit;
            visibleTops[sprite]=top;return top;
        }
        private Rect Tight(Texture2D t,Rect r)
        {
            if(!pixels.TryGetValue(t,out var data))pixels[t]=data=t.GetPixels32();
            int l=(int)r.xMax,b=(int)r.yMax,rr=(int)r.x,ymax=(int)r.y;
            for(int y=(int)r.y;y<(int)r.yMax;y++)for(int x=(int)r.x;x<(int)r.xMax;x++)
                if(data[y*t.width+x].a>192){l=Mathf.Min(l,x);b=Mathf.Min(b,y);rr=Mathf.Max(rr,x+1);ymax=Mathf.Max(ymax,y+1);}
            return rr>l&&ymax>b?Rect.MinMaxRect(l,b,rr,ymax):r;
        }
        private Sprite Part(Texture2D t,Rect uv,string key,float height,Vector2 pivot)
        {
            if(t==null)return null;if(cache.TryGetValue(key,out var s))return s;
            var r=Tight(t,new Rect(Mathf.Round(uv.x*t.width),Mathf.Round(uv.y*t.height),Mathf.Round(uv.width*t.width),Mathf.Round(uv.height*t.height)));
            return cache[key]=Sprite.Create(t,r,pivot,r.height/height,0,SpriteMeshType.FullRect);
        }
        public Sprite Icon(string id)
        {
            // Reuse the approved lower-detail modular artwork; armor items remain chestplate-only.
            var modular=GameAssets.Load<ModularWeaponArt>("Characters/ModularWeaponArt")?.Find(id);
            if(modular?.views!=null&&modular.views.Length>2&&modular.views[2]!=null)return modular.views[2];
            int armorIndex=id=="plastic-armor"?0:id=="metal-armor"?1:id=="energy-armor"?2:-1;
            if(armorIndex>=0)
            {
                var body=GameAssets.Load<ModularStudentRigArt>("Characters/ModularStudentRigArt");
                var chest=body?.Get(StudentFacing.Down).armorTorso;
                if(chest!=null&&chest.Length>armorIndex&&chest[armorIndex]!=null)return chest[armorIndex];
            }
            if(EquipmentRules.Armor(id)>0)return Part(ArmorTexture(id),new Rect(.5f,.55f,.5f,.45f),id+"-icon",.5f,Vector2.one*.5f);
            if(id=="plastic-tube")return Part(tube,new Rect(0,0,1,1),id+"-icon",1,Vector2.one*.5f);
            int col=id=="recycle-broom"?0:id=="mighty-sword"?1:id=="air-gun"?2:-1;
            return col<0?null:Part(weapons,new Rect(col/3f,.54f,1/3f,.46f),id+"-icon",1,Vector2.one*.5f);
        }
        public Sprite Weapon(string id)
        {
            var icon=Icon(id);if(icon==null)return null;string key=id+"-held";
            if(cache.TryGetValue(key,out var s))return s;
            var pivot=id=="recycle-broom"?new Vector2(.82f,.83f):id=="air-gun"?new Vector2(.25f,.2f):new Vector2(.16f,.15f);
            float length=id=="recycle-broom"?1.25f:id=="air-gun"?.85f:1.1f;
            return cache[key]=Sprite.Create(icon.texture,icon.rect,pivot,Mathf.Max(icon.rect.width,icon.rect.height)/length,0,SpriteMeshType.FullRect);
        }
        public Sprite ToolFrame(string id,StudentFacing facing,int frame)
        {
            var texture=id=="plastic-tube"?tubeFrames:id=="recycle-broom"?broomFrames:id=="mighty-sword"?swordFrames:id=="air-gun"?gunFrames:null;
            if(texture==null)return Weapon(id);
            int view=facing==StudentFacing.Left?2:(int)facing;frame=Mathf.Clamp(frame,0,3);
            string key=id+"-pose"+view+frame;if(cache.TryGetValue(key,out var found))return found;
            int w=texture.width/4,h=texture.height/3;
            var cell=new Rect(frame*w,(2-view)*h,w,h);
            if(id=="air-gun")
            {
                // Generated gun rows have uneven gutters: a uniform third-row cut
                // included the bottom of the preceding row's grip.
                float[] low={.665f,.305f,0},high={1,.665f,.305f};
                int bottom=Mathf.RoundToInt(low[view]*texture.height),top=Mathf.RoundToInt(high[view]*texture.height);
                cell=new Rect(frame*w,bottom,w,top-bottom);
            }
            var r=Tight(texture,cell);
            var reference=Tight(texture,new Rect(0,2*h,w,h));
            float length=id=="plastic-tube"?.72f:id=="recycle-broom"?1.05f:id=="mighty-sword"?1f:.55f;
            float ppu=new Vector2(reference.width,reference.height).magnitude/length;
            Vector2 pivot;
            if(id=="air-gun")
            {
                pivot=view==2?new Vector2(.18f,.20f):new Vector2(.50f,.18f);
                var profile=Tight(texture,new Rect(0,0,w,Mathf.RoundToInt(texture.height*.305f)));ppu=profile.width/length;
            }
            else
            {
                var corners=new[]{new Vector2(.14f,.86f),new Vector2(.14f,.14f),new Vector2(.86f,.86f),new Vector2(.14f,.86f),
                    new Vector2(.14f,.14f),new Vector2(.14f,.86f),new Vector2(.86f,.14f),new Vector2(.14f,.14f),
                    new Vector2(.14f,.86f),new Vector2(.86f,.14f),new Vector2(.14f,.5f),new Vector2(.14f,.86f)};
                pivot=corners[view*4+frame];
                if(id=="mighty-sword")pivot=new Vector2(Mathf.Lerp(.5f,pivot.x,.8f),Mathf.Lerp(.5f,pivot.y,.8f));
            }
            return cache[key]=Sprite.Create(texture,r,pivot,ppu,0,SpriteMeshType.FullRect);
        }
        private Texture2D ArmorTexture(string id)=>id=="plastic-armor"?plasticArmor:id=="metal-armor"?metalArmor:energyArmor;
        public Sprite Armor(string id,StudentFacing facing,bool helmet)
        {
            if(EquipmentRules.Armor(id)==0)return null;
            int view=facing==StudentFacing.Left?2:(int)facing;
            return Part(ArmorTexture(id),new Rect(view/3f,helmet?.315f:0,1/3f,helmet?.22f:.30f),id+view+helmet,helmet?.50f:.46f,Vector2.one*.5f);
        }
        public Sprite Body(bool gun,StudentFacing facing,int frame)
        {
            int view=facing==StudentFacing.Left?2:(int)facing;frame=Mathf.Clamp(frame,0,3);
            string key="body"+gun+view+frame;if(cache.TryGetValue(key,out var s))return s;
            var t=gun?gunBody:meleeBody;if(t==null)return null;
            int w=t.width/4,h=t.height/3;var reference=Tight(t,new Rect(0,(2-view)*h,w,h));
            float ppu=reference.height/1.25f;
            var r=new Rect(frame*w,(2-view)*h,w,h);var bounds=Tight(t,r);
            var pivot=new Vector2(reference.center.x/w,(bounds.yMin-r.y+.55f*ppu)/h);
            return cache[key]=Sprite.Create(t,r,pivot,ppu,0,SpriteMeshType.FullRect);
        }
        public void DrawIcon(Rect rect,string id)
        {
            var s=Icon(id);if(s==null)return;var r=s.rect;var t=s.texture;
            float fit=Mathf.Min(rect.width/r.width,rect.height/r.height);
            rect=new Rect(rect.center.x-r.width*fit*.5f,rect.center.y-r.height*fit*.5f,r.width*fit,r.height*fit);
            RecyclingStationArt.Draw(rect,t,new Rect(r.x/t.width,r.y/t.height,r.width/t.width,r.height/t.height));
        }
    }
}
