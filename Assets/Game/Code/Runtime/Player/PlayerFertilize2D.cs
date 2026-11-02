using UnityEngine;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(195),DisallowMultipleComponent]
    public sealed class PlayerFertilize2D : MonoBehaviour
    {
        public const float Duration=.9f;
        private TreeCareArt art;private ModularStudentRigArt bodyArt;private ModularStudentRig2D rig;
        private PlayerMovement2D movement;private MagicalTree2D tree;
        private float elapsed;private bool running,previousLock;private StudentFacing facing;
        public bool IsPlaying=>running;
        private void Awake()
        {art=TreeCareArt.Load();bodyArt=GameAssets.Load<ModularStudentRigArt>("Characters/ModularStudentRigArt");rig=GetComponent<ModularStudentRig2D>();movement=GetComponent<PlayerMovement2D>();}
        public static bool CanBegin(PlayerMovement2D player,MagicalTree2D target,out string reason)
        {
            reason=null;var state=PrototypeRunState.GetOrCreate();
            if(player==null||player.gameObject.scene.name!="HCMUTHome"){reason="Use fertilizer at the golden tree at school.";return false;}
            if(!QuestOneController.CanUse("tree")){reason="Meet Bình before tending the magical tree.";return false;}
            if(!state.TreeRestored){reason="Clean the polluted tree first.";return false;}
            if(target==null||!target.CanFertilize(player)){reason="Move closer to the restored golden tree first.";return false;}
            if(state.Fertilizer<=0){reason="You need fertilizer.";return false;}
            if(!state.CanStoreTreeApple){reason="There is no room for another apple.";return false;}
            if(player.ActionLocked||(player.GetComponent<PlayerAttack2D>()?.IsAttacking??false)){reason="Finish your current action first.";return false;}
            var assets=TreeCareArt.Load();
            if(assets==null||assets.arms==null||assets.arms.Length!=18||assets.arms[0]==null||player.GetComponent<ModularStudentRig2D>()==null)
            {reason="The fertilizing artwork is unavailable.";return false;}
            return true;
        }
        public bool Begin(MagicalTree2D target)
        {
            if(running||!CanBegin(movement,target,out var reason))return false;
            tree=target;facing=StudentAnimationFrames.ResolveFacing(target.transform.position-transform.position);
            movement.Face(target.transform.position-transform.position);previousLock=movement.ActionLocked;movement.ActionLocked=true;
            var body=GetComponent<Rigidbody2D>();if(body!=null)body.linearVelocity=Vector2.zero;
            elapsed=0;running=true;return true;
        }
        private void Update()
        {
            if(!running)return;
            if(!Application.isFocused||tree==null||!tree.CanFertilize(movement)||GameFlowUI.IsApplicationMenuOpen||PlayerInventoryUI.IsOpen)
            {Cancel();return;}
            elapsed+=Time.deltaTime;
            if(elapsed<Duration)return;
            bool success=PrototypeRunState.GetOrCreate().TryFertilizeTree();Cancel();
            if(success){GameFeedback.Play("pickup");GameFeedback.Notify(PrototypeRunState.GetOrCreate().DiamondTree?"One diamond apple added to your Backpack.":"One golden apple added to your Backpack.");}
            else GameFeedback.Notify("Fertilizing cancelled. Your inventory was kept.");
        }
        private void LateUpdate()
        {
            if(!running||rig==null||!rig.IsDrawing||art==null||bodyArt==null)return;
            int frame=Mathf.Clamp((int)(elapsed/(Duration/6)),0,5);var sprite=art.Arm(facing,frame);var arm=rig.BodyPart(4);
            if(sprite==null||arm==null)return;
            var view=bodyArt.Get(facing);int row=facing==StudentFacing.Left?2:(int)facing;
            float width=view.armHeight*Mathf.Clamp(view.rightArm.rect.width/view.rightArm.rect.height,.25f,.5f);
            // Calibrate from the sleeve, never from the large pouch/granule silhouette.
            float scale=width*sprite.pixelsPerUnit/Mathf.Max(1,art.sleevePixels[row]);
            arm.sprite=sprite;arm.transform.localScale=Vector3.one*scale;arm.transform.localRotation=Quaternion.identity;
            arm.flipX=facing==StudentFacing.Left;arm.sortingOrder=facing==StudentFacing.Up?1:7;
        }
        private void Cancel(){if(!running)return;running=false;if(movement!=null)movement.ActionLocked=previousLock;}
        private void OnApplicationFocus(bool focused){if(!focused)Cancel();}
        private void OnDisable()=>Cancel();
        private void OnDestroy()=>Cancel();
    }
}
