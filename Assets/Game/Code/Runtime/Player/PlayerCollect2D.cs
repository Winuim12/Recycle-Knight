using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(PlayerMovement2D), typeof(CleanupProgress2D))]
    public sealed class PlayerCollect2D : MonoBehaviour
    {
        public const float Duration = 0.66f;
        public const float DepositTime = 0.44f;
        public float Range = 1.6f;
        public bool IsCollecting => target != null;
        public int Frame => Mathf.Clamp((int)(elapsed / (Duration / 6f)), 0, 5);
        public StudentFacing Facing { get; private set; }
        public float VisualTransferProgress=>Mathf.InverseLerp(.22f,DepositTime,elapsed);
        private WasteItem2D target, hovered;
        private PlayerMovement2D movement;
        private CleanupProgress2D progress;
        private PlayerHealth2D health;
        private float elapsed;
        private bool deposited;
        private Color hoverColor;
        private SpriteRenderer hoverRenderer;
        private GameObject held;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement2D>();
            progress = GetComponent<CleanupProgress2D>();
            health = GetComponent<PlayerHealth2D>();
        }
        public bool CanReach(WasteItem2D item)
        {
            if(!MapOneTutorial2D.AllowPickups)return false;
            if (item == null || !item.isActiveAndEnabled || Vector2.Distance(transform.position, item.transform.position) > Range) return false;
            foreach (var hit in Physics2D.LinecastAll(transform.position, item.transform.position))
                if (!hit.collider.isTrigger && !hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(item.transform)) return false;
            return true;
        }
        public bool TryBegin(WasteItem2D item)
        {
            if (IsCollecting || !isActiveAndEnabled || !movement.enabled || health.IsDefeated ||
                GameFlowUI.IsBlockingGameplay || Time.timeScale <= 0 ||
                (GetComponent<PlayerAttack2D>()?.IsAttacking ?? false) || !CanReach(item) || !item.TryClaim()) return false;
            target = item; elapsed = 0; deposited = false;
            movement.Face(item.transform.position - transform.position);
            Facing = StudentAnimationFrames.ResolveFacing(movement.FacingDirection);
            movement.ActionLocked = true;
            GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            ClearHover();
            return true;
        }
        private void Update()
        {
            if (IsCollecting)
            {
                if (GameFlowUI.IsBlockingGameplay || !movement.enabled || health.IsDefeated) { Cancel(); return; }
                Advance(Time.deltaTime);
                return;
            }
            if (!Application.isFocused || GameFlowUI.IsBlockingGameplay || health.IsDefeated || !movement.enabled) { ClearHover(); return; }
            var mouse = Mouse.current;
            if (mouse == null || Camera.main == null) return;
            var point = (Vector2)Camera.main.ScreenToWorldPoint(mouse.position.ReadValue());
            WasteItem2D candidate = null;
            foreach (var hit in Physics2D.OverlapCircleAll(point, 0.28f))
            {
                candidate = hit.GetComponent<WasteItem2D>();
                if (candidate != null && !candidate.IsClaimed) break;
                candidate = null;
            }
            if (hovered != candidate)
            {
                ClearHover(); hovered = candidate;
                if (hovered != null)
                {
                    hoverRenderer = hovered.GetComponent<SpriteRenderer>();
                    hoverColor = hoverRenderer.color;
                    hoverRenderer.color = new Color(1f, 0.87f, 0.35f);
                }
            }
            if (mouse.rightButton.wasPressedThisFrame && candidate != null && !TryBegin(candidate))
                GameFeedback.Notify(CanReach(candidate) ? "Finish your current action first." : "Move closer with a clear path to the trash.");
        }
        // Timing is shared by normal play and deterministic verification.
        public void Advance(float seconds)
        {
            if (!IsCollecting) return;
            elapsed += Mathf.Max(0, seconds);
            if (!deposited && !CanReach(target)) { Cancel(); return; }
            if (Frame >= 2 && !deposited && held == null)
            {
                target.GetComponent<SpriteRenderer>().enabled = false;
                held = new GameObject("Trash on grabber");
                var sr = held.AddComponent<SpriteRenderer>();
                var source = target.GetComponent<SpriteRenderer>();
                sr.sprite = source.sprite; sr.sharedMaterial = source.sharedMaterial;
                held.transform.localScale = target.transform.lossyScale * 0.55f;
                sr.sortingOrder = GetComponent<SpriteRenderer>().sortingOrder + 1;
            }
            if (held != null)
            {
                var direction = movement.FacingDirection;
                var t = Mathf.InverseLerp(0.22f, DepositTime, elapsed);
                held.transform.position = (Vector2)transform.position + direction * Mathf.Lerp(0.31f, 0.1f, t) + Vector2.up * Mathf.Lerp(0.02f, -0.1f, t);
            }
            if (!deposited && elapsed >= DepositTime)
            {
                if (!progress.TryCollect(target)) { Cancel(); return; }
                deposited = true;
                if (SceneReferences.Find<ProceduralCleanupMap2D>() != null) CleanupRecoveryEffect2D.Spawn(target.transform.position);
                if (held != null) Destroy(held);
                target.gameObject.SetActive(false);
                GameFeedback.PlayPlayer(GameFeedback.PlayerCue.Pickup);
                GameFeedback.Notify("Collected " + target.DisplayName + " — sort it at home.");
            }
            if (elapsed >= Duration) Cancel();
        }
        // Visual attachment only; claim/deposit/cancel logic stays authoritative above.
        public void SetHeldVisualPose(Transform visualParent,Vector3 position,int order)
        {
            if(held==null)return;
            if(held.transform.parent!=visualParent)held.transform.SetParent(visualParent,true);
            held.transform.position=position;
            var renderer=held.GetComponent<SpriteRenderer>();
            renderer.sortingLayerID=GetComponent<SpriteRenderer>().sortingLayerID;renderer.sortingOrder=order;
        }
        public void Cancel()
        {
            if (target != null)
            {
                if (!deposited) target.GetComponent<SpriteRenderer>().enabled = true;
                target.Release();
            }
            target = null;
            if (held != null) Destroy(held);
            if (movement != null) movement.ActionLocked = false;
        }
        private void ClearHover()
        {
            if (hoverRenderer != null) hoverRenderer.color = hoverColor;
            hovered = null; hoverRenderer = null;
        }
        private void OnDisable() { Cancel(); ClearHover(); }
        private void OnApplicationFocus(bool focused) { if (!focused) { Cancel(); ClearHover(); } }
    }
}
