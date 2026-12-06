using UnityEngine;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BossVisual2D : MonoBehaviour
    {
        private BossEnemy2D boss;private BossArt art;private SpriteRenderer visual;private TargetHealth2D health;
        private void Awake(){boss=GetComponent<BossEnemy2D>();art=BossArt.Load();visual=GetComponent<SpriteRenderer>();health=GetComponent<TargetHealth2D>();}
        private void LateUpdate()
        {
            if(art==null||boss==null)return;
            int row=0,frame=(int)(Time.time*5)%6;
            if(boss.StateName=="Approaching")
            {
                int stompFrame=boss.StompFrame;
                if(stompFrame>=0){row=2;frame=stompFrame;}
                else row=GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude>0.01f?1:0;
            }
            else if(boss.StateName=="Warning")
            {row=boss.AttackKind=="Fan"?3:4;frame=Mathf.Min(2,(int)(boss.ActionPhase*3));}
            else if(boss.StateName=="Barrage"){row=3;frame=boss.FanBarrageFrame;}
            else if(boss.StateName=="Channel"){row=4;frame=2+(int)(Time.time*6)%2;}
            else if(boss.StateName=="Recovery"){row=boss.AttackKind=="Fan"?3:4;frame=Mathf.Min(5,3+(int)(boss.ActionPhase*3));}
            else if(boss.StateName=="Transition"){row=4;frame=Mathf.Min(2,(int)(boss.ActionPhase*3));}
            visual.sprite=art.Actor(boss.Facing,row,frame);visual.flipX=boss.Facing==StudentFacing.Left;
            visual.sortingOrder=Mathf.RoundToInt(-transform.position.y*100);
            visual.color=Color.white;
        }
    }
}
