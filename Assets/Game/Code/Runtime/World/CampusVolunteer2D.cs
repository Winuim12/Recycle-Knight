using UnityEngine;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CampusVolunteer2D : MonoBehaviour
    {
        private Sprite[] frames;
        private SpriteRenderer visual;
        private void Awake(){visual=GetComponent<SpriteRenderer>();frames=StudentAnimationFrames.Load();}
        private void LateUpdate(){if(frames!=null&&frames.Length>=4)visual.sprite=frames[(int)(Time.time*3)%4];}
    }
}
