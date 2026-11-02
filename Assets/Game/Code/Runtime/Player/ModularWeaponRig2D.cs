using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Weapon-specific arm modules keep perspective authored; torso and armor remain independent.
    [DefaultExecutionOrder(170),DisallowMultipleComponent]
    public sealed class ModularWeaponRig2D : MonoBehaviour
    {
        private ModularStudentRig2D rig;
        private ModularWeaponArt art;
        private ModularStudentRigArt bodyArt;
        private PlayerAttack2D attack;
        private SpriteRenderer weapon,fingers,source;
        private MaterialPropertyBlock block;
        public Vector3 GripWorld {get;private set;}
        private static readonly int[] SwingPoses={0,1,2,3,3,0};
        private static readonly int[] GunPoses={0,1,4,4,4,0};
        private void Awake()
        {
            rig=GetComponent<ModularStudentRig2D>();source=GetComponent<SpriteRenderer>();attack=GetComponent<PlayerAttack2D>();
            art=GameAssets.Load<ModularWeaponArt>("Characters/ModularWeaponArt");bodyArt=GameAssets.Load<ModularStudentRigArt>("Characters/ModularStudentRigArt");block=new MaterialPropertyBlock();
        }
        private void Layers(SpriteRenderer arm)
        {
            if(weapon!=null)return;
            weapon=Layer("Separate held weapon",arm);fingers=Layer("Foreground grip fingers",arm);
        }
        private SpriteRenderer Layer(string name,SpriteRenderer arm)
        {
            var go=new GameObject(name);go.transform.SetParent(arm.transform.parent,false);
            var r=go.AddComponent<SpriteRenderer>();r.sharedMaterial=arm.sharedMaterial;r.spriteSortPoint=SpriteSortPoint.Pivot;return r;
        }
        private static int Phase(float elapsed)
        {return elapsed<.035f?0:elapsed<.075f?1:elapsed<.12f?2:elapsed<.20f?3:elapsed<.28f?4:5;}
        private void LateUpdate()
        {
            if(block==null)block=new MaterialPropertyBlock();
            if(rig==null||art==null||bodyArt==null||!rig.enabled||!rig.IsDrawing){Hide();return;}
            if(attack==null)attack=GetComponent<PlayerAttack2D>();
            var entry=art.Find(rig.DisplayWeapon);var arm=rig.BodyPart(4);
            if(entry==null||arm==null||!arm.enabled){Hide();return;}
            bool debug=rig.previewFreeHands&&rig.previewAction!=ModularStudentRig2D.PreviewAction.Live;
            bool attacking=debug?(rig.previewAction==ModularStudentRig2D.PreviewAction.Swing||rig.previewAction==ModularStudentRig2D.PreviewAction.Fire):attack!=null&&attack.EquipmentAttackActive;
            bool gun=entry.id=="air-gun";var face=rig.CurrentFacing;int view=face==StudentFacing.Left?2:(int)face;
            bool flip=face==StudentFacing.Left;float sign=flip?-1:1;
            int frame=attacking?(debug?(rig.freezePreview?rig.previewFrame:Mathf.FloorToInt(rig.AnimationClock*8)%6):Phase(attack.EquipmentElapsed)):0;
            frame=Mathf.Clamp(frame,0,5);
            if(DrawAction(entry,view,frame,arm,face,flip))return;
            int pose=gun?GunPoses[frame]:SwingPoses[frame];
            var hand=art.hands[view];var sprite=hand.arms[pose];var rest=hand.arms[0];
            if(sprite==null||rest==null||entry.views[view]==null){Hide();return;}
            Layers(arm);
            // The body rig has already established the shoulder. Keep the same uniform pixel scale per direction.
            float scale=bodyArt.Get(face).armHeight/(rest.rect.height/rest.pixelsPerUnit);
            float[] rotations=gun?new[]{0f,0f,0f,7f,0f,0f}:new[]{0f,0f,0f,0f,-20f,0f};
            arm.sprite=sprite;arm.transform.localScale=Vector3.one*scale;arm.transform.localRotation=Quaternion.Euler(0,0,rotations[frame]*sign);
            arm.flipX=flip;arm.sortingOrder=face==StudentFacing.Up?3:7;
            if(attacking)
            {
                // Off hand rests throughout the single-arm action.
                var off=rig.BodyPart(3);if(off!=null)off.transform.localRotation=Quaternion.identity;
            }
            Vector2 normalized=hand.grips[pose];var pixel=Vector2.Scale(normalized,sprite.rect.size);
            var offset=(pixel-sprite.pivot)/sprite.pixelsPerUnit*scale;if(flip)offset.x=-offset.x;
            Vector3 grip=arm.transform.localPosition+arm.transform.localRotation*(Vector3)offset;
            GripWorld=arm.transform.parent.TransformPoint(grip);
            var held=entry.views[view];float span=Mathf.Max(held.rect.width,held.rect.height)/held.pixelsPerUnit;
            weapon.sprite=held;weapon.transform.localScale=Vector3.one*(entry.span/Mathf.Max(.001f,span));weapon.transform.localPosition=grip;
            float direction=face==StudentFacing.Down?-90:face==StudentFacing.Up?90:0;
            float[] sideAngles={-60,60,145,-25,-70,-60};
            float[] frontAngles={-65,70,135,-45,-115,-65};
            float[] backAngles={-115,110,45,-135,-45,-115};
            float desired=gun?direction:(view==2?sideAngles[frame]:view==0?frontAngles[frame]:backAngles[frame]);
            weapon.transform.localRotation=Quaternion.Euler(0,0,(desired-entry.forwardAngles[view])*sign);
            weapon.flipX=flip;weapon.flipY=false;weapon.sortingOrder=arm.sortingOrder+1;
            weapon.enabled=arm.enabled;
            weapon.sortingLayerID=arm.sortingLayerID;weapon.color=source.color;weapon.maskInteraction=arm.maskInteraction;
            source.GetPropertyBlock(block);block.SetFloat("_FingerOverlay",0);weapon.SetPropertyBlock(block);
            fingers.sprite=sprite;fingers.transform.localPosition=arm.transform.localPosition;fingers.transform.localScale=arm.transform.localScale;
            fingers.transform.localRotation=arm.transform.localRotation;fingers.flipX=flip;fingers.sortingOrder=weapon.sortingOrder+1;
            fingers.sortingLayerID=arm.sortingLayerID;fingers.color=source.color;fingers.maskInteraction=arm.maskInteraction;fingers.enabled=weapon.enabled;
            float radius=Mathf.Min(sprite.rect.width,sprite.rect.height)*.12f;
            block.SetFloat("_FingerOverlay",1);block.SetVector("_GripMask",new Vector4((sprite.rect.x+pixel.x)/sprite.texture.width,(sprite.rect.y+pixel.y)/sprite.texture.height,radius/sprite.texture.width,radius*.65f/sprite.texture.height));
            fingers.SetPropertyBlock(block);
        }
        private bool DrawAction(ModularWeaponArt.Weapon entry,int view,int frame,SpriteRenderer arm,StudentFacing face,bool flip)
        {
            if(entry.actions==null||entry.actions.Length<=view)return false;
            var action=entry.actions[view];
            if(action==null||action.frames==null||action.frames.Length<=frame||action.frames[frame]==null||
                action.scales==null||action.scales.Length<=frame||action.scales[frame]<=0)return false;
            Hide(); // These sprites already include the hand/grip and held weapon.
            arm.sprite=action.frames[frame];arm.flipX=flip;
            arm.transform.localScale=Vector3.one*action.scales[frame];
            arm.transform.localRotation=Quaternion.identity;
            // Back-facing raised/extended arm remains behind the head; front/profile stays readable.
            arm.sortingOrder=face==StudentFacing.Up?3:7;
            source.GetPropertyBlock(block);block.SetFloat("_FingerOverlay",0);arm.SetPropertyBlock(block);
            var off=rig.BodyPart(3);if(off!=null)off.transform.localRotation=Quaternion.identity;
            GripWorld=arm.transform.position;
            return true;
        }
        private void Hide(){if(weapon!=null)weapon.enabled=false;if(fingers!=null)fingers.enabled=false;}
        private void OnDisable()=>Hide();
        private void OnDestroy(){if(weapon!=null)Destroy(weapon.gameObject);if(fingers!=null)Destroy(fingers.gameObject);}
    }
}
