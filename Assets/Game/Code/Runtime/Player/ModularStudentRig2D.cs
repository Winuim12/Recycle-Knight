using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(160),DisallowMultipleComponent,RequireComponent(typeof(SpriteRenderer),typeof(PrototypeVisuals2D))]
    public sealed class ModularStudentRig2D : MonoBehaviour
    {
        public enum PreviewAction { Live,Idle,Walk,Punch,Swing,Fire,Pickup,Defeat }
        public enum PreviewArmor { None,Plastic,Metal,Energy }
        public enum PreviewWeapon { None,PlasticTube,RecycledBroom,MightySword,AirGun }
        [Header("Temporary visual debug; does not change equipment or saves")]
        public bool previewFreeHands;
        public PreviewAction previewAction;
        public StudentFacing previewFacing;
        public bool freezePreview;
        public PreviewArmor previewArmor;
        public PreviewWeapon previewWeapon;
        [Range(0,5)] public int previewFrame;
        private SpriteRenderer source;
        private PrototypeVisuals2D visuals;
        private PlayerMovement2D movement;
        private ModularStudentRigArt art;
        private GameObject body;
        private SortingGroup sorting;
        private SpriteRenderer[] parts;
        private MaterialPropertyBlock properties;
        private bool originalForceOff;
        private float clock;
        private ModularWeaponArt weaponArt;
        private ModularPlayerActionArt actionArt;
        private FemaleStudentArt femaleArt;
        [System.NonSerialized] public int characterOverride=-1;
        public bool FemaleAppearance=>femaleArt!=null&&(characterOverride>=0?characterOverride==1:PrototypeRunState.GetOrCreate().FemalePlayer);
        public Sprite ClosedEyesHead(StudentFacing face)=>FemaleAppearance?femaleArt.Get(face).closedHead:actionArt?.Get(face).closedHead;
        public bool IsDrawing {get;private set;}
        public StudentFacing CurrentFacing {get;private set;}
        public string CurrentAnimation {get;private set;}
        public int CurrentFrame {get;private set;}
        public bool IsActionOverride=>(GetComponent<PlayerFertilize2D>()?.IsPlaying??false)||actionArt!=null&&
            (visuals!=null&&(visuals.StudentAnimation=="Collect"||visuals.StudentAnimation=="Defeat")||
             previewFreeHands&&(previewAction==PreviewAction.Pickup||previewAction==PreviewAction.Defeat));
        public float AnimationClock=>clock;
        public SpriteRenderer BodyPart(int part)=>parts!=null&&part>=0&&part<parts.Length?parts[part]:null;
        public string DisplayWeapon
        {
            get
            {
                if(IsActionOverride)return null;
                if(previewFreeHands)
                {
                    if(previewAction==PreviewAction.Punch)return null;
                    return previewWeapon==PreviewWeapon.PlasticTube?"plastic-tube":previewWeapon==PreviewWeapon.RecycledBroom?"recycle-broom":previewWeapon==PreviewWeapon.MightySword?"mighty-sword":previewWeapon==PreviewWeapon.AirGun?"air-gun":null;
                }
                var attack=GetComponent<PlayerAttack2D>();
                return attack!=null&&attack.EquipmentAttackActive?attack.EquipmentWeapon:PrototypeRunState.GetOrCreate().Inventory.Equipped("weapon")?.id;
            }
        }
        public bool WantsBody
        {
            get
            {
                if(art==null||body==null||visuals==null)return false;
                if(visuals.StudentAnimation=="Collect"||visuals.StudentAnimation=="Defeat")return actionArt!=null;
                if(previewFreeHands)return true;
                var id=DisplayWeapon;
                return string.IsNullOrEmpty(id)||weaponArt!=null&&weaponArt.Find(id)!=null;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSubscriptions()=>SceneManager.sceneLoaded-=Install;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()=>SceneManager.sceneLoaded+=Install;
        private static void Install(Scene scene,LoadSceneMode mode)
        {
            foreach(var player in Object.FindObjectsByType<PlayerMovement2D>())
                if(player.gameObject.scene==scene)Ensure(player.gameObject);
        }
        public static void Ensure(GameObject player)
        {
            // Cleanup/boss scenes historically received this from GameFeedback after sceneLoaded.
            // The rig must have its animation source before Awake, not after its first frame.
            if(player.GetComponent<PrototypeVisuals2D>()==null)player.AddComponent<PrototypeVisuals2D>();
            if(player.GetComponent<ModularStudentRig2D>()==null)player.AddComponent<ModularStudentRig2D>();
            if(player.GetComponent<ModularWeaponRig2D>()==null)player.AddComponent<ModularWeaponRig2D>();
            if(player.GetComponent<ModularPlayerAction2D>()==null)player.AddComponent<ModularPlayerAction2D>();
        }
        private void Awake()
        {
            source=GetComponent<SpriteRenderer>();originalForceOff=source.forceRenderingOff;
            movement=GetComponent<PlayerMovement2D>();visuals=GetComponent<PrototypeVisuals2D>();
            if(visuals==null)visuals=gameObject.AddComponent<PrototypeVisuals2D>();
            art=GameAssets.Load<ModularStudentRigArt>("Characters/ModularStudentRigArt");
            femaleArt=FemaleStudentArt.Load();
            weaponArt=GameAssets.Load<ModularWeaponArt>("Characters/ModularWeaponArt");
            actionArt=GameAssets.Load<ModularPlayerActionArt>("Characters/ModularPlayerActionArt");
            if(art==null||art.views==null||art.views.Length!=3)return;
            body=new GameObject("Modular Body — Fresh Parts");body.transform.SetParent(transform,false);sorting=body.AddComponent<SortingGroup>();
            parts=new SpriteRenderer[6];
            for(int i=0;i<6;i++)
            {
                var child=new GameObject(((ModularStudentArt.BodyPart)i).ToString());child.transform.SetParent(body.transform,false);
                parts[i]=child.AddComponent<SpriteRenderer>();parts[i].sharedMaterial=art.material;parts[i].spriteSortPoint=SpriteSortPoint.Pivot;
            }
            properties=new MaterialPropertyBlock();
            if(GetComponent<ModularWeaponRig2D>()==null)gameObject.AddComponent<ModularWeaponRig2D>();
            if(GetComponent<ModularPlayerAction2D>()==null)gameObject.AddComponent<ModularPlayerAction2D>();
        }
        private float Fit(Sprite sprite,float height)=>sprite!=null?height/Mathf.Max(.001f,sprite.rect.height/sprite.pixelsPerUnit):1;
        private void Place(int part,Sprite sprite,Vector2 location,float scale,float rotation,int order,bool flip)
        {
            var r=parts[part];r.sprite=sprite;r.enabled=source.enabled&&sprite!=null&&!originalForceOff;
            r.transform.localPosition=location;r.transform.localScale=Vector3.one*scale;r.transform.localRotation=Quaternion.Euler(0,0,rotation);
            r.flipX=flip;r.flipY=false;r.sortingOrder=order;r.sortingLayerID=source.sortingLayerID;
            r.color=source.color;r.maskInteraction=source.maskInteraction;r.SetPropertyBlock(properties);
        }
        private void LateUpdate()
        {
            if(body==null||source==null)return;
            // Native blocks are not serialized across Editor script/domain reloads.
            if(properties==null)properties=new MaterialPropertyBlock();
            bool active=WantsBody&&enabled;
            IsDrawing=active;source.forceRenderingOff=originalForceOff||active;
            if(!active){foreach(var r in parts)r.enabled=false;return;}
            if(!GameFlowUI.IsBlockingGameplay)clock+=Time.deltaTime;
            else if(QuestOneController.CinematicActive)clock+=Time.unscaledDeltaTime;
            bool debug=previewFreeHands&&previewAction!=PreviewAction.Live;
            var face=debug?previewFacing:visuals.StudentDirection;
            string action=debug?previewAction.ToString():visuals.StudentAnimation;
            // Real collection/death has priority over a visual-only debug pose.
            if(visuals.StudentAnimation=="Collect"||visuals.StudentAnimation=="Defeat")
            {face=visuals.StudentDirection;action=visuals.StudentAnimation;debug=false;}
            CurrentFacing=face;CurrentAnimation=action;
            bool punching=(action=="Attack"||action=="Punch")&&string.IsNullOrEmpty(DisplayWeapon);bool walking=action=="Walk";
            var view=art.Get(face);bool flip=face==StudentFacing.Left;float sign=flip?-1:1;
            float phase=clock*8;int frame=freezePreview&&debug?previewFrame:Mathf.FloorToInt(phase)%6;
            if(!debug&&punching)frame=new[]{0,2,3,5}[Mathf.Clamp(visuals.StudentFrame,0,3)];
            CurrentFrame=debug?frame:Mathf.Clamp(visuals.StudentFrame,0,5);
            int walkFrame=freezePreview&&debug?previewFrame%4:Mathf.FloorToInt(clock*8)%4;
            float bob=walking?Mathf.Abs(Mathf.Sin(clock*8))* .012f:Mathf.Sin(clock*2)*.004f;
            if(IsActionOverride)bob=0;
            body.transform.localPosition=Vector3.zero;body.transform.localRotation=Quaternion.identity;body.transform.localScale=Vector3.one;
            sorting.sortingLayerID=source.sortingLayerID;sorting.sortingOrder=source.sortingOrder;
            source.GetPropertyBlock(properties);
            // Ground is -.55 in the unchanged player's local coordinates; assembled height is 1.25.
            Place(5,walking&&view.walk!=null&&view.walk.Length==4&&view.walk[walkFrame]!=null?view.walk[walkFrame]:view.legs,
                view.waistAnchor,Fit(view.legs,view.legHeight),0,0,flip);
            // One pixel scale shared by standing/walking, with a fixed physical foot baseline.
            // Varying stride silhouettes may overlap further under the shirt, never float below the collider.
            if(walking&&parts[5].sprite!=null)
            {
                float legScale=Fit(view.legs,view.legHeight);
                parts[5].transform.localScale=Vector3.one*legScale;
                float height=parts[5].sprite.rect.height/parts[5].sprite.pixelsPerUnit*legScale;
                parts[5].transform.localPosition=new Vector3(view.waistAnchor.x*sign,-.55f+height,0);
            }
            Place(2,view.torso,new Vector2(view.torsoAnchor.x*sign,view.torsoAnchor.y+bob),Fit(view.torso,view.torsoHeight),0,2,flip);
            Place(1,view.head,new Vector2(view.headAnchor.x*sign,view.headAnchor.y+bob),Fit(view.head,view.headHeight),0,5,flip);
            Place(0,view.hair,new Vector2(view.hairAnchor.x*sign,view.hairAnchor.y+bob),Fit(view.hair,view.hairHeight),0,6,flip);
            if(FemaleAppearance)
            {
                var female=femaleArt.Get(face);
                Place(1,female.head,new Vector2(view.headAnchor.x*sign,view.headAnchor.y+bob),Fit(female.head,view.headHeight),0,5,flip);
                Place(0,female.hair,new Vector2(female.hairAnchor.x*sign,female.hairAnchor.y+bob),Fit(female.hair,female.hairHeight),0,6,flip);
            }
            int armorIndex=-1;
            if(previewFreeHands)armorIndex=(int)previewArmor-1;
            else
            {
                string armorId=PrototypeRunState.GetOrCreate().Inventory.Equipped("armor")?.id;
                armorIndex=armorId=="plastic-armor"?0:armorId=="metal-armor"?1:armorId=="energy-armor"?2:-1;
            }
            if(armorIndex>=0&&view.armorTorso!=null&&view.armorTorso.Length>armorIndex&&view.armorTorso[armorIndex]!=null)
            {
                // Replace renderer sprites, rather than drawing a chestplate over the shirt or helmet over hair.
                Place(2,view.armorTorso[armorIndex],new Vector2(view.torsoAnchor.x*sign,view.torsoAnchor.y+bob),Fit(view.armorTorso[armorIndex],view.torsoHeight),0,2,flip);
                var helmet=view.armorHelmet[armorIndex];
                if(helmet!=null)Place(0,helmet,new Vector2(view.hairAnchor.x*sign,view.hairAnchor.y+bob),Fit(helmet,view.hairHeight),0,6,flip);
            }
            float shoulderWidth=face==StudentFacing.Right||face==StudentFacing.Left?view.sideShoulderX:view.shoulderX;
            float leftX=face==StudentFacing.Down?shoulderWidth:-shoulderWidth;
            float rightX=-leftX;
            bool side=face==StudentFacing.Right||face==StudentFacing.Left;
            if(side){leftX=view.sideShoulderX;rightX=view.sideShoulderX;}
            float sway=walking?Mathf.Sin(clock*8)*9:0;
            Place(3,view.leftArm,new Vector2(leftX*sign,view.shoulderY+bob),Fit(view.leftArm,view.armHeight),sway*sign,face==StudentFacing.Down?3:1,flip);
            Place(4,view.rightArm,new Vector2(rightX*sign,view.shoulderY+bob),Fit(view.rightArm,view.armHeight),(-sway-(side?20:0))*sign,4,flip);
            // Profile artwork uses only the near/attacking arm; the far hand otherwise protrudes behind the torso.
            if(side)parts[3].enabled=false;
            if(punching&&view.punch[frame]!=null)
            {
                // One scale per direction, derived from the relaxed/guard arm, not each extended pose.
                float scale=Fit(view.punch[0],view.armHeight);
                Place(4,view.punch[frame],new Vector2(rightX*sign,view.shoulderY+bob),scale,0,face==StudentFacing.Up?1:7,flip);
                parts[3].transform.localRotation=Quaternion.identity;
            }
        }
        private void OnDisable()
        {
            IsDrawing=false;if(source!=null)source.forceRenderingOff=originalForceOff;
            if(parts!=null)foreach(var r in parts)if(r!=null)r.enabled=false;
        }
        private void OnDestroy(){if(body!=null)Destroy(body);}
    }
}
