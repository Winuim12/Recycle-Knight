using UnityEngine;
using UnityEngine.Rendering;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(SpriteRenderer),typeof(SortingGroup),typeof(BoxCollider2D))]
    public sealed class StreetTrafficRider2D : MonoBehaviour
    {
        public StreetTrafficArt art;
        [Range(0,3)]public int kind;
        [Min(.1f)]public float sizeMultiplier=1f;
        public float speed=3.5f;
        [Min(.1f)]public float framesPerUnit=4f;
        public int Route {get;private set;}
        public float Distance {get;private set;}
        public StudentFacing Facing {get;private set;}
        private SpriteRenderer artwork;
        private SortingGroup sorting;
        private BoxCollider2D footprint;
        private Rigidbody2D body;
        private float phase;
        public BoxCollider2D Footprint=>footprint;
        private void Awake()
        {
            artwork=GetComponent<SpriteRenderer>();sorting=GetComponent<SortingGroup>();
            footprint=GetComponent<BoxCollider2D>();body=GetComponent<Rigidbody2D>();
        }
        public void Place(int route,float distance,Vector2 position,Vector2 direction)
        {
            Route=route;Distance=distance;Facing=StudentAnimationFrames.ResolveFacing(direction);
            transform.position=position;
            if(body!=null)body.position=position;
            bool side=Facing==StudentFacing.Left||Facing==StudentFacing.Right;
            footprint.size=side?new Vector2(1.15f,.34f):new Vector2(.38f,.82f);
            footprint.offset=side?new Vector2(0,.09f):new Vector2(0,.36f);
            if(kind==3)
            {
                footprint.size=side?new Vector2(1.6f,.4f):new Vector2(1.25f,1.4f);
                footprint.offset=side?new Vector2(0,.09f):new Vector2(0,.6f);
            }
            Render();
        }
        public void Advance(float distance,Vector2 position)
        {
            Distance+=distance;phase+=distance*framesPerUnit;
            if(body!=null)body.MovePosition(position);else transform.position=position;
            Render();
        }
        public void SetCinematicHidden(bool hidden)
        {if(artwork!=null)artwork.enabled=!hidden;if(footprint!=null)footprint.enabled=!hidden;}
        private void Render()
        {
            if(artwork==null||art==null)return;
            artwork.sprite=art.Frame(kind,Facing,(int)phase%4);
            artwork.flipX=Facing==StudentFacing.Left;
            sorting.sortingOrder=Mathf.RoundToInt(-(transform.position.y+.08f)*100f);
        }
        private void LateUpdate(){if(sorting!=null)sorting.sortingOrder=Mathf.RoundToInt(-(transform.position.y+.08f)*100f);}
    }
}
