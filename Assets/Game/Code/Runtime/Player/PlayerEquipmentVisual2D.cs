using UnityEngine;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(100)]
    public sealed class PlayerEquipmentVisual2D : MonoBehaviour
    {
        private SpriteRenderer source,weapon,chest,head;
        private PlayerMovement2D movement;
        private PlayerAttack2D attack;
        private EquipmentArt art;
        private PrototypeRunState state;
        private MaterialPropertyBlock block;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()=>UnityEngine.SceneManagement.SceneManager.sceneLoaded+=Install;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()=>UnityEngine.SceneManagement.SceneManager.sceneLoaded-=Install;
        private static void Install(UnityEngine.SceneManagement.Scene s,UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if(s.name=="HCMUTHome")PrototypeRunState.GetOrCreate().EndEquipmentRun();
            foreach(var p in Object.FindObjectsByType<PlayerMovement2D>())
            {
                // Safe home may omit combat health; attacks require only movement/art.
                if(p.GetComponent<PlayerAttack2D>()==null)p.gameObject.AddComponent<PlayerAttack2D>();
                if(p.GetComponent<PlayerEquipmentVisual2D>()==null)p.gameObject.AddComponent<PlayerEquipmentVisual2D>();
            }
        }
        private void Awake()
        {
            source=GetComponent<SpriteRenderer>();movement=GetComponent<PlayerMovement2D>();attack=GetComponent<PlayerAttack2D>();
            state=PrototypeRunState.GetOrCreate();art=EquipmentArt.Load();
            weapon=Layer("Equipped weapon");chest=Layer("Equipped chestplate");head=Layer("Equipped headwear");
        }
        private SpriteRenderer Layer(string name)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);var r=go.AddComponent<SpriteRenderer>();
            r.sharedMaterial=art!=null&&art.overlayMaterial!=null?art.overlayMaterial:source.sharedMaterial;return r;
        }
        private void LateUpdate()
        {
            if(source==null||art==null)return;
            var modular=GetComponent<ModularStudentRig2D>();
            if(modular!=null&&modular.enabled&&modular.WantsBody)
            {
                weapon.enabled=chest.enabled=head.enabled=false;
                return;
            }
            if(block==null)block=new MaterialPropertyBlock();
            bool defeated=GetComponent<PlayerHealth2D>()?.IsDefeated??false;
            bool collecting=(GetComponent<PlayerCollect2D>()?.IsCollecting??false)||MagicalTree2D.ActiveCleaner?.Cleaner==movement;
            bool attacking=attack!=null&&attack.EquipmentAttackActive;
            var face=attacking?attack.EquipmentFacing:StudentAnimationFrames.ResolveFacing(movement.FacingDirection);
            bool flip=face==StudentFacing.Left;var armor=state.Inventory.Equipped("armor")?.id;
            chest.sprite=art.Armor(armor,face,false);head.sprite=art.Armor(armor,face,true);
            chest.enabled=!defeated&&chest.sprite!=null;head.enabled=!defeated&&head.sprite!=null;
            chest.flipX=head.flipX=face==StudentFacing.Right; // Authored side concepts face left; mirror to right.
            if(face!=StudentFacing.Left&&face!=StudentFacing.Right)chest.flipX=head.flipX=false;
            var pose=EquipmentPose2D.Measure(source.sprite);
            EquipmentPose2D.Fit(chest.transform,chest.sprite,pose.chest,pose.chestSize*.98f,source.flipX);
            EquipmentPose2D.Fit(head.transform,head.sprite,pose.head,pose.headSize,source.flipX);
            weapon.enabled=!defeated&&!collecting;
            string id=attacking?attack.EquipmentWeapon:state.Inventory.Equipped("weapon")?.id;
            weapon.sprite=art.ToolFrame(id,face,attacking?attack.EquipmentFrame:0);weapon.enabled&=weapon.sprite!=null;
            if(weapon.enabled)
            {
                int frame=attacking?attack.EquipmentFrame:0;bool gun=id=="air-gun";
                Vector2 hand;
                if(gun)
                {
                    hand=face==StudentFacing.Up?new Vector2(.10f,.18f):face==StudentFacing.Down?new Vector2(0,.04f):new Vector2(frame==2?.24f:.36f,.12f);
                }
                else
                {
                    var hands=face==StudentFacing.Up?new[]{new Vector2(.24f,-.1f),new Vector2(.25f,.43f),new Vector2(.48f,.12f),new Vector2(.32f,-.1f)}:
                        face==StudentFacing.Down?new[]{new Vector2(-.24f,-.12f),new Vector2(-.25f,.43f),new Vector2(.32f,-.02f),new Vector2(.12f,-.2f)}:
                        new[]{new Vector2(.20f,-.14f),new Vector2(-.22f,.36f),new Vector2(.42f,.12f),new Vector2(.36f,-.12f)};
                    hand=hands[frame];
                }
                if(flip)hand.x=-hand.x;
                hand=pose.Grip(hand,source.flipX);
                weapon.transform.localPosition=new Vector3(hand.x,hand.y,0);
                weapon.transform.localRotation=Quaternion.identity;weapon.transform.localScale=Vector3.one;
                weapon.flipX=flip;
                weapon.flipY=gun&&face==StudentFacing.Down;
            }
            foreach(var r in new[]{weapon,chest,head})
            {
                r.sortingLayerID=source.sortingLayerID;r.color=source.color;
                if(source.sprite==null)continue;
                var s=source.sprite;r.GetPropertyBlock(block);
                block.SetTexture("_BodyTex",s.texture);block.SetMatrix("_BodyWorldToLocal",source.transform.worldToLocalMatrix);
                block.SetVector("_BodyRect",new Vector4(s.rect.x,s.rect.y,s.rect.width,s.rect.height));
                block.SetVector("_BodyPivot",new Vector4(s.pivot.x,s.pivot.y,0,0));
                block.SetVector("_BodySize",new Vector4(s.texture.width,s.texture.height,0,0));
                block.SetVector("_BodyFlip",new Vector4(source.flipX?-1:1,source.flipY?-1:1,0,0));
                block.SetFloat("_BodyPPU",s.pixelsPerUnit);block.SetFloat("_ClipSilhouette",r==chest?1:0);
                r.SetPropertyBlock(block);
            }
            chest.sortingOrder=source.sortingOrder+1;head.sortingOrder=source.sortingOrder+3;
            weapon.sortingOrder=source.sortingOrder+(face==StudentFacing.Up?-1:4);
        }
    }
}
