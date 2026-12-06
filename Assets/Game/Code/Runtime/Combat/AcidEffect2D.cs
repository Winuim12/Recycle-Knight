using UnityEngine;
namespace RecycleKnight.Prototype
{
    public sealed class AcidEffect2D : MonoBehaviour
    {
        private float age;private SpriteRenderer visual;private Map2CleanupArt art;
        public static void Impact(Vector2 position)
        {
            var a=Map2CleanupArt.Load();if(a==null)return;
            var host=new GameObject("Acid impact splash");host.transform.position=position;
            var sr=host.AddComponent<SpriteRenderer>();sr.sharedMaterial=a.shared.material;sr.sortingOrder=Mathf.RoundToInt(-position.y*100)+5;
            sr.sprite=a.Effect(1,0);var effect=host.AddComponent<AcidEffect2D>();effect.art=a;effect.visual=sr;
        }
        private void Update()
        {
            age+=Time.deltaTime;visual.sprite=art.Effect(1,Mathf.Min(3,(int)(age*10)));
            if(age>=0.4f)Destroy(gameObject);
        }
    }
}
