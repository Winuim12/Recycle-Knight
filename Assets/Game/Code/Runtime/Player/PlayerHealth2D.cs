using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D))]
    public sealed class PlayerHealth2D : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximumHealth = 5;
        [SerializeField, Min(0f)] private float protectionDuration = 0.75f;
        [SerializeField, Min(1)] private int healAmount = 3;
        [SerializeField] private PlayerHurtFeedback2D.Settings hurtFeedback = new PlayerHurtFeedback2D.Settings();
        private PrototypeRunState runState;
        private int appliedHealthBonus;
        private SpriteRenderer spriteRenderer;
        private Color originalColor;
        private float protectedUntil;
        private PlayerFeedbackArt feedbackArt;
        private PlayerHurtFeedback2D screenFeedback;
        private ModularStudentRig2D studentRig;
        private float defeatedAt;
        public StudentFacing DefeatedFacing { get; private set; }
        public float DefeatElapsed => Mathf.Max(0, Time.time - defeatedAt);
        public bool DefeatAnimationFinished => !IsDefeated || feedbackArt == null || !feedbackArt.HasDefeat || DefeatElapsed >= PlayerFeedbackArt.DefeatDuration;
        private string healFeedback;
        private float healFeedbackUntil;
        private string armorFeedback;
        private float armorFeedbackUntil;
        public int CurrentHealth { get; private set; }
        // Last health loss, for HUD damage numbers and poison feedback.
        public float LastHurtTime { get; private set; } = float.NegativeInfinity;
        public int LastHurtAmount { get; private set; }
        public bool LastHurtHazard { get; private set; }
        public int MaximumHealth => maximumHealth;
        public string HealNotice => Time.unscaledTime<healFeedbackUntil?healFeedback:null;
        public int HealAmount=>Mathf.Max(1,healAmount);
        public string ArmorNotice => Time.unscaledTime<armorFeedbackUntil?armorFeedback:null;
        public bool IsDefeated => CurrentHealth <= 0;

        private void Awake()
        {
            runState = PrototypeRunState.GetOrCreate();
            if(gameObject.scene.name!="HCMUTHome")runState.BeginEquipmentRun();
            appliedHealthBonus = runState.MaximumHealthBonus;
            maximumHealth += appliedHealthBonus;
            CurrentHealth = maximumHealth;
            spriteRenderer = GetComponent<SpriteRenderer>();
            originalColor = spriteRenderer.color;
            feedbackArt = PlayerFeedbackArt.Load();
            screenFeedback = GetComponent<PlayerHurtFeedback2D>();
            if (screenFeedback == null) screenFeedback = gameObject.AddComponent<PlayerHurtFeedback2D>();
            screenFeedback.Configure(this, hurtFeedback);
            studentRig = GetComponent<ModularStudentRig2D>();
        }

        public void TakeDamage(int amount, TargetHealth2D attacker = null, bool hazard = false)
        {
            if (amount <= 0 || IsDefeated || Time.time < protectedUntil || GameFlowUI.IsBlockingGameplay) return;
            GetComponent<PlayerCollect2D>()?.Cancel();
            if(!hazard&&runState.TryBlockWithEquipment())
            {
                protectedUntil=Time.time+1f;armorFeedback="Armor blocked the attack. Invincible for 1 second.";
                armorFeedbackUntil=Time.unscaledTime+2.5f;GameFeedback.Play("armor");
                if(runState.Inventory.Equipped("armor")?.id=="energy-armor"&&attacker!=null&&attacker.CurrentHealth>0)
                    attacker.TakeDamage(amount);
                return;
            }
            var absorbed = runState.AbsorbDamage(amount);
            int previousHealth = CurrentHealth;
            CurrentHealth = Mathf.Max(0, CurrentHealth - (amount - absorbed));
            if (CurrentHealth < previousHealth)
            {
                LastHurtTime = Time.time; LastHurtAmount = previousHealth - CurrentHealth; LastHurtHazard = hazard;
                screenFeedback.Pulse(hazard);
            }
            armorFeedback = absorbed > 0 ? "Armor absorbed " + absorbed + " damage." :
                "No armor; damage reduced health.";
            armorFeedbackUntil = Time.unscaledTime + 2.5f;
            protectedUntil = Time.time + protectionDuration;
            if (!IsDefeated)
            {
                if (CurrentHealth < previousHealth)
                    GameFeedback.PlayPlayer(GameFeedback.PlayerCue.Hurt, studentRig != null ? studentRig.FemaleAppearance : runState.FemalePlayer);
                else if (absorbed > 0) GameFeedback.Play("armor");
                return;
            }
            GetComponent<CleanupProgress2D>()?.BankVisit(false);
            runState.EndEquipmentRun();
            GameFeedback.PlayPlayer(GameFeedback.PlayerCue.Defeat);
            var movement = GetComponent<PlayerMovement2D>();
            var attack = GetComponent<PlayerAttack2D>();
            defeatedAt = Time.time;
            DefeatedFacing = movement != null ? StudentAnimationFrames.ResolveFacing(movement.FacingDirection) : StudentFacing.Down;
            if (movement != null) movement.enabled = false;
            if (attack != null) attack.enabled = false;
            GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        }

        // A maximum-health reward does not implicitly heal damage already taken.
        public void RefreshPermanentHealthBonus()
        {
            if (runState == null) return;
            int next = runState.MaximumHealthBonus;
            maximumHealth += next - appliedHealthBonus;
            appliedHealthBonus = next;
            CurrentHealth = Mathf.Min(CurrentHealth, maximumHealth);
        }

        private void Update()
        {
            spriteRenderer.color = IsDefeated ? (feedbackArt != null && feedbackArt.HasDefeat ? originalColor : new Color(0.4f, 0.4f, 0.4f)) :
                Time.time < protectedUntil && Mathf.FloorToInt(Time.time * 12f) % 2 == 0 ? Color.white : originalColor;
            if (Application.isFocused && !GameFlowUI.IsBlockingGameplay && Time.timeScale > 0f &&
                (Keyboard.current?.hKey.wasPressedThisFrame ?? false)) TryUseHealCharge();
        }

        public bool TryUseHealCharge()
        {
            if (IsDefeated || Time.timeScale <= 0f || GameFlowUI.IsBlockingGameplay) return false;
            if (CurrentHealth >= maximumHealth)
                healFeedback = "Health is full; charge kept.";
            else if (!runState.TryConsumeHealCharge())
                healFeedback = "Sort Organic / Food waste for a charge.";
            else
            {
                var restored = Mathf.Min(Mathf.Max(1, healAmount), maximumHealth - CurrentHealth);
                CurrentHealth += restored;
                GameFeedback.Play("heal");
                healFeedback = "+" + restored + " health";
                healFeedbackUntil = Time.unscaledTime + 2.5f;
                return true;
            }
            healFeedbackUntil = Time.unscaledTime + 2.5f;
            return false;
        }

        private void OnGUI()
        {
            if(!IsDefeated||!DefeatAnimationFinished||GameFlowUI.IsBlockingGameplay)return;
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try
            {
                GUI.depth=-40;GUI.color=Color.white;
                float scale=Mathf.Max(.01f,Mathf.Min(Screen.width/960f,Screen.height/540f));
                GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
                float x=Screen.width/scale*.5f,y=Screen.height/scale*.5f;
                var panel=new Rect(x-200,y-112,400,192);PixelUITheme.Panel(panel);
                HudArt.Draw(new Rect(x-18,y-97,36,36),HudArt.Icon.EmptyHeart);
                GameLocalization.Label(new Rect(x-180,y-55,360,35),"DEFEATED",PixelUITheme.Label(26,true,TextAnchor.MiddleCenter));
                GameLocalization.Label(new Rect(x-180,y-16,360,34),"Watch the warnings and strike during recovery.",PixelUITheme.Label(15,false,TextAnchor.MiddleCenter));
                if(PixelUITheme.Button(new Rect(x-105,y+29,210,38),"Return home",19))GameFlowUI.GoHome();
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }
    }
}
