using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    public sealed class MagicalTree2D : MonoBehaviour
    {
        public const float CleaningDuration = 3f;
        [SerializeField] private float interactionRadius = 2.4f;
        public SpriteRenderer pollutedRenderer, restoredRenderer;
        private PrototypeRunState state;
        private PlayerMovement2D player;
        private MagicalTreeArt art;
        private float progress, restoration, animationTime;
        private bool cleaning, needsFreshPress, lastRestored;
        private DiamondTreeArt diamondArt;
        private float displayedUpgrade;
        public bool IsOpen => false;
        public bool HasInteractionPriority => isActiveAndEnabled && state!=null && !state.TreeRestored && (Nearby || cleaning);
        public bool IsCleaning => cleaning;
        public static MagicalTree2D ActiveCleaner { get; private set; }
        public PlayerMovement2D Cleaner => player;
        public int CleaningFrame => (int)(animationTime / (PlayerCollect2D.Duration / 6f)) % 6;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ActiveCleaner = null;

        private void Awake()
        {
            state = PrototypeRunState.GetOrCreate(); art = MagicalTreeArt.Load();
            diamondArt=DiamondTreeArt.Load();displayedUpgrade=state.TreeFertilizerApplications/10f;
            player = SceneReferences.Find<PlayerMovement2D>();
            restoration = state.TreeRestored ? 1 : 0;
            lastRestored = state.TreeRestored;
            if (art != null)
            {
                if (pollutedRenderer != null) pollutedRenderer.sprite = art.Tree(false);
                if (restoredRenderer != null) restoredRenderer.sprite = art.Tree(true);
            }
            UpdateArtwork();
        }
        private Vector2 InteractionPoint => (Vector2)transform.position + Vector2.down * .45f;
        private bool Nearby => player != null && Vector2.Distance(player.transform.position, InteractionPoint) <= interactionRadius;
        private bool OtherMenuOpen => (SceneReferences.Find<HomeStation2D>()?.IsOpen ?? false) ||
            (SceneReferences.Find<HomeBusStop2D>()?.IsMenuOpen ?? false);
        private void Update()
        {
            if (player == null) player = SceneReferences.Find<PlayerMovement2D>();
            if (lastRestored != state.TreeRestored)
            {
                lastRestored = state.TreeRestored;
                if (!lastRestored) { progress = animationTime = 0; StopCleaning(); }
            }
            restoration = Mathf.MoveTowards(restoration, state.TreeRestored ? 1 : 0, Time.deltaTime / .9f);
            displayedUpgrade=Mathf.MoveTowards(displayedUpgrade,state.TreeFertilizerApplications/10f,Time.deltaTime*.4f);
            UpdateArtwork();
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.eKey.isPressed) needsFreshPress = false;
            if (!Application.isFocused || GameFlowUI.IsBlockingGameplay || Time.timeScale <= 0)
            { StopCleaning(); needsFreshPress = true; return; }
            // Talking to the guide owns E before the cleaning hold can start.
            if(QuestFourHome2D.HasTalkPriority||QuestDialogueUI.IsOpen)
            {StopCleaning();needsFreshPress=true;return;}
            if(!QuestOneController.CanUse("tree"))
            {
                StopCleaning();
                if(Nearby&&(keyboard?.eKey.wasPressedThisFrame??false))GameFeedback.Notify("Bình will introduce the magical tree in a later guide quest.");
                return;
            }
            var health = player != null ? player.GetComponent<PlayerHealth2D>() : null;
            if (!Nearby || player == null || !player.enabled || OtherMenuOpen || (health != null && health.IsDefeated))
            { StopCleaning(); return; }
            if (state.TreeRestored)
            {
                StopCleaning();
                if(Mouse.current?.rightButton.wasPressedThisFrame??false)
                {
                    if(PlayerFertilize2D.CanBegin(player,this,out var reason))
                    {
                        var action=player.GetComponent<PlayerFertilize2D>();if(action==null)action=player.gameObject.AddComponent<PlayerFertilize2D>();
                        action.Begin(this);
                    }
                    else GameFeedback.Notify(reason);
                }
                return;
            }
            if (!(keyboard?.eKey.isPressed ?? false) || needsFreshPress) { StopCleaning(); return; }
            if (!cleaning)
            {
                if (player.ActionLocked || (player.GetComponent<PlayerAttack2D>()?.IsAttacking ?? false)) return;
                cleaning = true; ActiveCleaner = this; player.ActionLocked = true;
                player.Face((Vector2)transform.position - (Vector2)player.transform.position);
                var body = player.GetComponent<Rigidbody2D>(); if (body != null) body.linearVelocity = Vector2.zero;
            }
            animationTime += Time.deltaTime;
            progress = Mathf.Min(CleaningDuration, progress + Time.deltaTime);
            if (progress < CleaningDuration) return;
            StopCleaning(); needsFreshPress = true;
            if (state.RestoreMagicalTree())
            {
                GameFeedback.Play("pickup");
                GameFeedback.Notify("The golden tree is restored! Stand nearby and right-click to fertilize it.");
            }
        }
        private void UpdateArtwork()
        {
            if(restoredRenderer!=null&&art!=null)
            {
                var desired=state.DiamondTree&&diamondArt!=null&&diamondArt.tree!=null?diamondArt.tree:art.Tree(true);
                if(restoredRenderer.sprite!=desired)restoredRenderer.sprite=desired;
            }
            if (pollutedRenderer != null) pollutedRenderer.color = new Color(1, 1, 1, 1 - restoration);
            if (restoredRenderer != null) restoredRenderer.color = new Color(1, 1, 1, restoration);
        }
        private void StopCleaning()
        {
            if (cleaning && player != null) player.ActionLocked = false;
            cleaning = false;
            if (ActiveCleaner == this) ActiveCleaner = null;
        }
        private void OnDisable() { StopCleaning(); }
        private void OnApplicationFocus(bool focused) { if (!focused) { StopCleaning(); needsFreshPress = true; } }

        public bool CanFertilize(PlayerMovement2D user)=>isActiveAndEnabled&&state!=null&&state.TreeRestored&&QuestOneController.CanUse("tree")&&
            user!=null&&user.gameObject.scene==gameObject.scene&&Vector2.Distance(user.transform.position,InteractionPoint)<=interactionRadius;
        private void OnGUI()
        {
            DrawUpgradeBar();
            if(QuestFourHome2D.HasTalkPriority)return;
            if(state==null||GameFlowUI.IsBlockingGameplay||!Nearby||OtherMenuOpen||(player.GetComponent<PlayerFertilize2D>()?.IsPlaying??false))return;
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try
            {
                float scale=Mathf.Max(.01f,Mathf.Min(Screen.width/960f,Screen.height/540f));GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);GUI.depth=-45;
                float width=Screen.width/scale,height=Screen.height/scale;
                var panel=new Rect((width-500)/2,height-88,500,60);PixelUITheme.Panel(panel);
                GameLocalization.Label(new Rect(panel.x+12,panel.y+8,476,24),state.TreeRestored?"Right-click near the tree to fertilize":"Hold E to clean the polluted tree",PixelUITheme.Label(18,true,TextAnchor.MiddleCenter));
                if(!state.TreeRestored)
                {
                    var bar=new Rect(panel.x+14,panel.y+37,472,14);PixelUITheme.Progress(bar,progress/CleaningDuration);
                }
                else GameLocalization.Label(new Rect(panel.x+12,panel.y+34,476,20),"Fertilizer: "+state.Fertilizer+"    "+(state.DiamondTree?"Diamond apples: "+state.DiamondApples:"Golden apples: "+state.GoldenApples),PixelUITheme.Label(15,false,TextAnchor.MiddleCenter));
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }
        private void DrawUpgradeBar()
        {
            if(state==null||GameFlowUI.IsBlockingGameplay||OtherMenuOpen)return;
            var camera=Camera.main;if(camera==null)return;
            var point=camera.WorldToScreenPoint(transform.position+Vector3.down*.65f);
            if(point.z<=0||point.x<0||point.x>Screen.width||point.y<0||point.y>Screen.height)return;
            float width=Mathf.Abs(camera.WorldToScreenPoint(transform.position+Vector3.right*1.5f).x-camera.WorldToScreenPoint(transform.position-Vector3.right*1.5f).x);
            float height=Mathf.Clamp(width*.065f,7,18);
            var prior=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try
            {
                GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.depth=-44;
                var bar=new Rect(point.x-width*.5f,Screen.height-point.y,width,height);PixelUITheme.Slot(bar);
                PixelUITheme.Fill(new Rect(bar.x+2,bar.y+2,Mathf.Max(0,bar.width-4)*displayedUpgrade,Mathf.Max(0,bar.height-4)),new Color(.05f,.55f,1f));
            }
            finally{GUI.matrix=prior;GUI.color=color;GUI.depth=depth;}
        }
    }
}
