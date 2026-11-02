using UnityEngine;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(180),DisallowMultipleComponent]
    public sealed class ModularPlayerAction2D : MonoBehaviour
    {
        private ModularStudentRig2D rig;
        private ModularPlayerActionArt art;
        private ModularStudentRigArt bodyArt;
        private SpriteRenderer bag;
        private float actionStarted;
        private string previousAction;
        private MaterialPropertyBlock properties;
        private void Awake()
        {
            // Native Unity objects must be allocated on the main thread, never by a field initializer.
            properties=new MaterialPropertyBlock();
            rig=GetComponent<ModularStudentRig2D>();art=GameAssets.Load<ModularPlayerActionArt>("Characters/ModularPlayerActionArt");
            bodyArt=GameAssets.Load<ModularStudentRigArt>("Characters/ModularStudentRigArt");
        }
        private Vector3 Point(SpriteRenderer renderer,Vector2 normalized)
        {
            var sprite=renderer.sprite;Vector2 local=(Vector2.Scale(normalized,sprite.rect.size)-sprite.pivot)/sprite.pixelsPerUnit;
            if(renderer.flipX)local.x=-local.x;
            return renderer.transform.TransformPoint(local);
        }
        private void LateUpdate()
        {
            if(properties==null)properties=new MaterialPropertyBlock();
            if(rig==null||!rig.enabled||!rig.IsDrawing||!rig.IsActionOverride||art==null||bodyArt==null)
            {Hide();previousAction=null;return;}
            string action=rig.CurrentAnimation;bool defeat=action=="Defeat";bool pickup=action=="Pickup"||action=="Collect";
            if(!defeat&&!pickup){Hide();return;}
            if(previousAction!=action){previousAction=action;actionStarted=rig.AnimationClock;}
            var face=rig.CurrentFacing;var view=art.Get(face);bool flip=face==StudentFacing.Left;
            bool preview=rig.previewFreeHands&&(action=="Pickup"||defeat&&rig.previewAction==ModularStudentRig2D.PreviewAction.Defeat&&!(GetComponent<PlayerHealth2D>()?.IsDefeated??false));
            int frame=rig.CurrentFrame;
            if(preview)
            {
                float elapsed=rig.AnimationClock-actionStarted;
                frame=rig.freezePreview?rig.previewFrame:defeat?Mathf.Min(5,(int)(elapsed/.16f)):(int)(elapsed/(PlayerCollect2D.Duration/6))%6;
            }
            frame=Mathf.Clamp(frame,0,5);
            if(defeat){Hide();Defeat(view,face,frame);return;}
            Pickup(view,face,frame,flip);
        }
        private void Pickup(ModularPlayerActionArt.View view,StudentFacing face,int frame,bool flip)
        {
            var arm=rig.BodyPart(4);var off=rig.BodyPart(3);var sprite=view.pickup[frame];
            if(sprite==null||view.bag==null)return;
            if(bag==null)
            {
                var go=new GameObject("Pickup bag and support");go.transform.SetParent(arm.transform.parent,false);
                bag=go.AddComponent<SpriteRenderer>();bag.sharedMaterial=arm.sharedMaterial;bag.spriteSortPoint=SpriteSortPoint.Pivot;
            }
            off.enabled=false;bag.sprite=view.bag;bag.flipX=flip;bag.enabled=arm.enabled;
            bag.transform.localPosition=off.transform.localPosition;bag.transform.localRotation=Quaternion.identity;
            bool side=face==StudentFacing.Right||face==StudentFacing.Left;
            if(side)bag.transform.localPosition+=Vector3.right*(flip?-.10f:.10f);
            bag.transform.localScale=Vector3.one*(view.sleeveWidth*view.bag.pixelsPerUnit/Mathf.Max(1,view.bagSleevePixels));
            bag.sortingLayerID=arm.sortingLayerID;bag.sortingOrder=face==StudentFacing.Up?1:3;
            bag.color=arm.color;bag.maskInteraction=arm.maskInteraction;
            arm.GetPropertyBlock(properties);bag.SetPropertyBlock(properties);
            arm.sprite=sprite;arm.flipX=flip;arm.transform.localRotation=Quaternion.identity;
            arm.transform.localScale=Vector3.one*(view.sleeveWidth*sprite.pixelsPerUnit/Mathf.Max(1,view.sleevePixels));
            arm.sortingOrder=face==StudentFacing.Up?3:7;
            Vector3 mouth=Point(bag,view.bagMouth);
            // In the back view, turning a forward-reaching arm toward the low opposite-side
            // bag twists the shoulder behind the torso. Keep its authored elbow/wrist pose;
            // the held trash still follows the existing claw-to-bag transfer below.
            if(face!=StudentFacing.Up&&frame>=3&&frame<=4)
            {
                Vector3 tip=Point(arm,view.clawTips[frame]);
                float angle=Vector2.SignedAngle(tip-arm.transform.position,mouth-arm.transform.position);
                float blend=Mathf.InverseLerp(2,4,frame);
                arm.transform.localRotation=Quaternion.Euler(0,0,angle*blend);
            }
            var collect=GetComponent<PlayerCollect2D>();
            if(collect!=null&&collect.IsCollecting)
            {
                Vector3 tip=Point(arm,view.clawTips[frame]);
                collect.SetHeldVisualPose(arm.transform.parent,Vector3.Lerp(tip,mouth,collect.VisualTransferProgress),8);
            }
        }
        private void Defeat(ModularPlayerActionArt.View view,StudentFacing face,int frame)
        {
            var head=rig.BodyPart(1);
            var closedHead=rig.ClosedEyesHead(face);
            if(frame>0&&closedHead!=null)
            {
                head.sprite=closedHead;
                head.transform.localScale=Vector3.one*(bodyArt.Get(face).headHeight/(head.sprite.rect.height/head.sprite.pixelsPerUnit));
            }
            float[] angles={0,30,65,90,90,90};var body=head.transform.parent;
            body.localRotation=Quaternion.Euler(0,0,angles[frame]*(face==StudentFacing.Left?-1:1));
            Bounds bounds=new Bounds();bool first=true;
            for(int i=0;i<6;i++)
            {
                var renderer=rig.BodyPart(i);if(renderer==null||!renderer.enabled||renderer.sprite==null)continue;
                if(first){bounds=renderer.bounds;first=false;}else bounds.Encapsulate(renderer.bounds);
            }
            if(!first)
            {
                float floor=transform.TransformPoint(new Vector3(0,-.55f,0)).y;
                body.position+=Vector3.up*(floor-bounds.min.y);
            }
        }
        private void Hide(){if(bag!=null)bag.enabled=false;}
        private void OnDisable()=>Hide();
        private void OnDestroy(){if(bag!=null)Destroy(bag.gameObject);}
    }
}
