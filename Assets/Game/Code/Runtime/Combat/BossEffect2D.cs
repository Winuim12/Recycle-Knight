using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class BossEffect2D : MonoBehaviour
    {
        private BossArt art;private SpriteRenderer visual;private int row;private float age;
        private bool collapse;private StudentFacing facing;
        public static void Spawn(Vector2 point,int row,StudentFacing facing=StudentFacing.Down)
            => Spawn(point, row, facing, 1f);

        internal static void SpawnStomp(Vector2 point, float radius)
            => Spawn(point, 0, StudentFacing.Down, radius);

        private static void Spawn(Vector2 point, int row, StudentFacing facing, float scale)
        {
            var art=BossArt.Load();if(art==null)return;
            var go=new GameObject(row==5?"Overlord collapse":"Overlord impact");go.transform.position=point;
            go.transform.localScale = Vector3.one * scale;
            var v=go.AddComponent<SpriteRenderer>();v.sharedMaterial=art.shared.material;
            v.sortingOrder=Mathf.RoundToInt(-point.y*100)+4;
            var effect=go.AddComponent<BossEffect2D>();effect.art=art;effect.visual=v;effect.row=row;effect.collapse=row==5;effect.facing=facing;
            effect.Render();
        }
        private void Render()
        {
            int frame=Mathf.Min(5,(int)(age/(collapse?0.18f:0.1f)));
            visual.sprite=collapse?art.Actor(facing,5,frame):art.Effect(row,frame);visual.flipX=collapse&&facing==StudentFacing.Left;
        }
        private void Update()
        {
            age+=collapse?Time.unscaledDeltaTime:Time.deltaTime;Render();
            if(age>(collapse?1.8f:0.6f))Destroy(gameObject);
        }
    }
}
