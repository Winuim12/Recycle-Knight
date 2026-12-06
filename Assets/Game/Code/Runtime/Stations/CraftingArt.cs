using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class CraftingArt : ScriptableObject
    {
        public Texture2D materials,components;
        [System.NonSerialized] private Rect[] materialUV,componentUV;
        private void OnEnable(){materialUV=null;componentUV=null;}
        public static CraftingArt Load()=>GameAssets.Load<CraftingArt>("CraftingArt");
        private Rect Tight(Texture2D texture,Rect uv)
        {
            if(texture==null||!texture.isReadable)return uv;
            var pixels=texture.GetPixels32();
            int x0=Mathf.RoundToInt(uv.x*texture.width),y0=Mathf.RoundToInt(uv.y*texture.height);
            int x1=Mathf.RoundToInt(uv.xMax*texture.width),y1=Mathf.RoundToInt(uv.yMax*texture.height);
            int left=x1,right=x0,bottom=y1,top=y0;
            for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)
                if(pixels[y*texture.width+x].a>192)
                {left=Mathf.Min(left,x);right=Mathf.Max(right,x+1);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y+1);}
            return right>left&&top>bottom?new Rect(left/(float)texture.width,bottom/(float)texture.height,(right-left)/(float)texture.width,(top-bottom)/(float)texture.height):uv;
        }
        public void DrawMaterial(Rect rect,int index)
        {
            // Unity reloads can restore transient arrays as empty rather than null.
            if(materialUV==null||materialUV.Length!=4)
            {
                materialUV=new Rect[4];for(int i=0;i<4;i++)
                    materialUV[i]=Tight(materials,new Rect(i%2*.5f,i<2?.5f:0,.5f,.5f));
            }
            RecyclingStationArt.Draw(rect,materials,materialUV[Mathf.Clamp(index,0,3)]);
        }
        public void DrawComponent(Rect rect,int index)
        {
            if(componentUV==null||componentUV.Length!=4)
            {
                // Derived component atlas has a taller table/bag row and narrower right column.
                componentUV=new[]{Tight(components,new Rect(0,.38f,.54f,.62f)),
                    Tight(components,new Rect(.54f,.38f,.46f,.62f)),
                    Tight(components,new Rect(0,0,.54f,.38f)),
                    Tight(components,new Rect(.54f,0,.46f,.38f))};
            }
            RecyclingStationArt.Draw(rect,components,componentUV[Mathf.Clamp(index,0,3)]);
        }
    }
}
