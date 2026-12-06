using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Original texture alpha and real triangles avoid fading through courtyard holes
    // or merely entering a tree sprite's transparent rectangle.
    internal static class OcclusionGeometry2D
    {
        private sealed class Shape
        {
            public Vector2[] points, uv;
            public Color[] colours;
            public int[][] triangles;
        }
        private sealed class Mask { public int width,height; public byte[] alpha; }
        private static readonly Dictionary<Sprite,Shape> spriteShapes=new Dictionary<Sprite,Shape>();
        private static readonly Dictionary<Mesh,Shape> meshShapes=new Dictionary<Mesh,Shape>();
        private static readonly Dictionary<Texture,Mask> masks=new Dictionary<Texture,Mask>();
        public static void Clear(){spriteShapes.Clear();meshShapes.Clear();masks.Clear();}
        private static Shape SpriteShape(Sprite sprite)
        {
            if(spriteShapes.TryGetValue(sprite,out var shape))return shape;
            var indices=sprite.triangles;var triangle=new int[indices.Length];
            for(int i=0;i<indices.Length;i++)triangle[i]=indices[i];
            shape=new Shape{points=sprite.vertices,uv=sprite.uv,triangles=new[]{triangle}};
            return spriteShapes[sprite]=shape;
        }
        private static Shape MeshShape(Mesh mesh)
        {
            if(mesh==null||!mesh.isReadable)return null;
            if(meshShapes.TryGetValue(mesh,out var shape))return shape;
            var vertices=mesh.vertices;var points=new Vector2[vertices.Length];
            for(int i=0;i<vertices.Length;i++)points[i]=vertices[i];
            var triangles=new int[mesh.subMeshCount][];
            for(int i=0;i<triangles.Length;i++)triangles[i]=mesh.GetTriangles(i);
            shape=new Shape{points=points,uv=mesh.uv,colours=mesh.colors,triangles=triangles};
            return meshShapes[mesh]=shape;
        }
        public static Vector2 SpritePoint(SpriteRenderer renderer,Vector2 point)
        {
            if(renderer.flipX)point.x=-point.x;if(renderer.flipY)point.y=-point.y;
            return renderer.transform.TransformPoint(point);
        }
        public static bool Covers(Renderer renderer,Vector2 world,Material[] originalMaterials=null)
        {
            if(renderer==null||!renderer.enabled||!renderer.gameObject.activeInHierarchy)return false;
            Vector2 local=renderer.transform.InverseTransformPoint(new Vector3(world.x,world.y,renderer.transform.position.z));
            if(renderer is SpriteRenderer sprite)
            {
                if(sprite.sprite==null||sprite.color.a<.05f)return false;
                if(sprite.flipX)local.x=-local.x;if(sprite.flipY)local.y=-local.y;
                if(sprite.drawMode!=SpriteDrawMode.Simple)
                {
                    // Tiled fence mesh can be cropped along its width. Map the
                    // displayed coordinates back to the repeated source sprite.
                    var bounds=sprite.sprite.bounds;var size=sprite.size;
                    var pivot=sprite.sprite.pivot/sprite.sprite.rect.size;
                    Vector2 start=-Vector2.Scale(size,pivot);
                    if(local.x<start.x||local.x>start.x+size.x||local.y<start.y||local.y>start.y+size.y)return false;
                    if(sprite.drawMode==SpriteDrawMode.Tiled)
                        local=new Vector2(bounds.min.x+Mathf.Repeat(local.x-start.x,bounds.size.x),bounds.min.y+Mathf.Repeat(local.y-start.y,bounds.size.y));
                    else local=new Vector2(bounds.min.x+(local.x-start.x)/size.x*bounds.size.x,bounds.min.y+(local.y-start.y)/size.y*bounds.size.y);
                }
                return InShape(SpriteShape(sprite.sprite),local,sprite.sprite.texture,null);
            }
            var filter=renderer.GetComponent<MeshFilter>();
            return filter!=null&&InShape(MeshShape(filter.sharedMesh),local,null,originalMaterials);
        }
        private static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        private static bool InShape(Shape shape,Vector2 point,Texture spriteTexture,Material[] materials)
        {
            if(shape==null)return false;
            for(int sub=0;sub<shape.triangles.Length;sub++)
            {
                var indices=shape.triangles[sub];
                for(int i=0;i+2<indices.Length;i+=3)
                {
                    int ia=indices[i],ib=indices[i+1],ic=indices[i+2];
                    var a=shape.points[ia];var b=shape.points[ib];var c=shape.points[ic];
                    if(point.x<Mathf.Min(a.x,b.x,c.x)||point.x>Mathf.Max(a.x,b.x,c.x)||point.y<Mathf.Min(a.y,b.y,c.y)||point.y>Mathf.Max(a.y,b.y,c.y))continue;
                    var ab=b-a;var ac=c-a;float denominator=Cross(ab,ac);if(Mathf.Abs(denominator)<.000001f)continue;
                    float v=Cross(point-a,ac)/denominator,w=Cross(ab,point-a)/denominator,u=1-v-w;
                    if(u<-.001f||v<-.001f||w<-.001f)continue;
                    float alpha=shape.colours!=null&&shape.colours.Length==shape.points.Length?
                        shape.colours[ia].a*u+shape.colours[ib].a*v+shape.colours[ic].a*w:1;
                    Vector2 uv=shape.uv!=null&&shape.uv.Length==shape.points.Length?
                        shape.uv[ia]*u+shape.uv[ib]*v+shape.uv[ic]*w:Vector2.zero;
                    Texture texture=spriteTexture;
                    if(materials!=null&&sub<materials.Length&&materials[sub]!=null)
                    {
                        var material=materials[sub];string property=material.HasProperty("_MainTex")?"_MainTex":material.HasProperty("_BaseMap")?"_BaseMap":null;
                        if(property!=null){texture=material.GetTexture(property);uv=Vector2.Scale(uv,material.GetTextureScale(property))+material.GetTextureOffset(property);}
                        if(material.HasProperty("_Color"))alpha*=material.GetColor("_Color").a;
                        else if(material.HasProperty("_BaseColor"))alpha*=material.GetColor("_BaseColor").a;
                    }
                    if(alpha*Alpha(texture,uv)>.20f)return true;
                }
            }
            return false;
        }
        private static float Alpha(Texture texture,Vector2 uv)
        {
            if(texture==null)return 1;
            if(!masks.TryGetValue(texture,out var mask))mask=masks[texture]=ReadMask(texture);
            bool clamp=texture.wrapMode==TextureWrapMode.Clamp;
            float x=clamp?Mathf.Clamp01(uv.x):Mathf.Repeat(uv.x,1),y=clamp?Mathf.Clamp01(uv.y):Mathf.Repeat(uv.y,1);
            return mask.alpha[Mathf.Clamp((int)(y*mask.height),0,mask.height-1)*mask.width+Mathf.Clamp((int)(x*mask.width),0,mask.width-1)]/255f;
        }
        private static Mask ReadMask(Texture texture)
        {
            float factor=Mathf.Min(1,256f/Mathf.Max(texture.width,texture.height));
            int width=Mathf.Max(1,Mathf.RoundToInt(texture.width*factor)),height=Mathf.Max(1,Mathf.RoundToInt(texture.height*factor));
            var mask=new Mask{width=width,height=height,alpha=new byte[width*height]};
            if(texture is Texture2D readable&&readable.isReadable)
            {
                var pixels=readable.GetPixels32();
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)mask.alpha[y*width+x]=pixels[Mathf.Min(texture.height-1,y*texture.height/height)*texture.width+Mathf.Min(texture.width-1,x*texture.width/width)].a;
                return mask;
            }
            // Small cached runtime alpha readback, never an asset edit or export.
            var previous=RenderTexture.active;RenderTexture target=null;Texture2D copy=null;
            try
            {
                target=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                Graphics.Blit(texture,target);RenderTexture.active=target;
                copy=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
                copy.ReadPixels(new Rect(0,0,width,height),0,0);copy.Apply();var pixels=copy.GetPixels32();
                for(int i=0;i<mask.alpha.Length;i++)mask.alpha[i]=pixels[i].a;
            }
            catch(UnityException){for(int i=0;i<mask.alpha.Length;i++)mask.alpha[i]=255;}
            finally
            {
                RenderTexture.active=previous;if(target!=null)RenderTexture.ReleaseTemporary(target);
                if(copy!=null)Object.Destroy(copy);
            }
            return mask;
        }
    }
}
