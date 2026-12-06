using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(PlayerMovement2D), typeof(SpriteRenderer))]
    public sealed class PlayerAttack2D : MonoBehaviour
    {
        [SerializeField, Min(1)] private int attackDamage = 1;
        [SerializeField, Min(0.01f)] private float cooldown = 0.35f;
        [SerializeField, Min(0.01f)] private float reach = 0.85f;
        [SerializeField, Min(0.01f)] private float hitRadius = 0.6f;
        [SerializeField, Min(0.01f)] private float swingDuration = 0.12f;
        private PlayerMovement2D movement;
        private SpriteRenderer swing;
        private float nextAttackTime;
        private float hideSwingTime;
        private float effectStarted;
        private bool impactHasHit;
        private PlayerFeedbackArt feedbackArt;
        private float equipmentStarted=-100,contactAt;
        private bool equipmentPending;
        private string equipmentWeapon;
        private Vector2 equipmentDirection;
        public string EquipmentWeapon=>equipmentWeapon;
        public bool EquipmentAttackActive=>equipmentWeapon!=null&&Time.time<equipmentStarted+.32f;
        public StudentFacing EquipmentFacing=>StudentAnimationFrames.ResolveFacing(equipmentDirection);
        public int EquipmentFrame=>Mathf.Clamp((int)((Time.time-equipmentStarted)/.08f),0,3);
        public float EquipmentElapsed=>Mathf.Max(0,Time.time-equipmentStarted);
        public int CurrentDamage
        {get{var state=PrototypeRunState.GetOrCreate();return state.EquippedWeaponDamage>0?state.EquippedWeaponDamage:attackDamage;}}
        public bool IsAttacking => Time.time < nextAttackTime;
        private readonly HashSet<TargetHealth2D> hitTargets = new HashSet<TargetHealth2D>();

        private void Awake()
        {
            var runState = PrototypeRunState.GetOrCreate();
            runState.RecordBaseAttackDamage(attackDamage);
            attackDamage += runState.AttackDamageBonus;
            movement = GetComponent<PlayerMovement2D>();
            var source = GetComponent<SpriteRenderer>();
            feedbackArt = PlayerFeedbackArt.Load();
            var visual = new GameObject("White punch impact");
            visual.transform.SetParent(transform, false);
            swing = visual.AddComponent<SpriteRenderer>();
            swing.sprite = feedbackArt != null ? feedbackArt.Punch(0) : null;
            swing.sharedMaterial = source.sharedMaterial;
            swing.color = Color.white;
            swing.sortingLayerID = source.sortingLayerID;
            swing.sortingOrder = source.sortingOrder + 1;
            swing.drawMode = SpriteDrawMode.Simple;
            // Artwork owns its small world size; the hit radius remains independent.
            swing.transform.localScale = Vector3.one / Mathf.Max(.0001f, Mathf.Abs(transform.lossyScale.x));
            swing.enabled = false;
        }

        private void Update()
        {
            if(equipmentPending&&!GameFlowUI.IsBlockingGameplay&&Time.time>=contactAt)
            {
                equipmentPending=false;
                if(movement.enabled&&!(GetComponent<PlayerHealth2D>()?.IsDefeated??false))ResolveEquipmentAttack();
            }
            if (swing.enabled && Time.time >= hideSwingTime) swing.enabled = false;
            if (swing.enabled && feedbackArt != null)
            {
                float fraction = Mathf.Clamp01((Time.time - effectStarted) / Mathf.Max(.01f, swingDuration));
                swing.sprite = feedbackArt.Punch(impactHasHit ? Mathf.Min(3, (int)(fraction * 4)) : 0);
                swing.color = new Color(1, 1, 1, impactHasHit ? 1 : 1 - fraction);
            }
            if (GameFlowUI.IsBlockingGameplay || !movement.enabled || movement.ActionLocked)
            {
                swing.enabled = false;
                return;
            }
            if (!Application.isFocused || Time.timeScale <= 0f || Time.time < nextAttackTime) return;
            if ((Keyboard.current?.spaceKey.wasPressedThisFrame ?? false) ||
                (Mouse.current?.leftButton.wasPressedThisFrame ?? false)) Attack();
        }

        private void Attack()
        {
            if(!MapOneTutorial2D.AllowAttacks)return;
            if (movement.ActionLocked || !movement.enabled || GameFlowUI.IsBlockingGameplay ||
                (GetComponent<PlayerHealth2D>()?.IsDefeated ?? false)) return;
            var item=PrototypeRunState.GetOrCreate().Inventory.Equipped("weapon");
            if(item!=null&&EquipmentRules.Damage(item.id)>0)
            {
                equipmentWeapon=item.id;equipmentDirection=movement.FacingDirection.normalized;
                equipmentStarted=Time.time;equipmentPending=true;contactAt=Time.time+.12f;
                nextAttackTime=Time.time+(item.id=="air-gun"?.5f:cooldown);
                WeaponSlashEffect2D.Spawn(transform,item.id,equipmentDirection);
                GameFeedback.PlayPlayer(GameFeedback.PlayerCue.Swing);return;
            }
            equipmentWeapon=null;
            nextAttackTime = Time.time + cooldown;
            GameFeedback.PlayPlayer(GameFeedback.PlayerCue.Swing);
            GetComponent<PrototypeVisuals2D>()?.ShowSwing();
            var direction = movement.FacingDirection.normalized;
            var origin = (Vector2)transform.position;
            var center = origin + direction * reach;
            swing.transform.position = new Vector3(center.x, center.y, transform.position.z);
            swing.transform.rotation = Quaternion.Euler(0f, 0f,
                Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            swing.enabled = feedbackArt != null && feedbackArt.punch != null;
            swing.sprite = feedbackArt != null ? feedbackArt.Punch(0) : null;
            swing.color = Color.white;
            swing.sortingOrder = GetComponent<SpriteRenderer>().sortingOrder + 1;
            effectStarted = Time.time; impactHasHit = false;
            hideSwingTime = Time.time + swingDuration;
            hitTargets.Clear();
            float nearestContact = float.PositiveInfinity;
            foreach (var collider in Physics2D.OverlapCircleAll(center, hitRadius))
            {
                var target = collider.GetComponentInParent<TargetHealth2D>();
                if (target == null || !target.isActiveAndEnabled || hitTargets.Contains(target)) continue;
                if (Blocked(origin, collider.ClosestPoint(origin), target)) continue;
                hitTargets.Add(target);
                // Contact feedback follows the nearest valid hit; damage still uses
                // the original overlap, wall check and per-target deduplication.
                var contact = collider.ClosestPoint(origin);
                float distance = (contact - origin).sqrMagnitude;
                if (distance < nearestContact)
                {
                    nearestContact = distance;
                    swing.transform.position = new Vector3(contact.x, contact.y, transform.position.z);
                }
                var targetRenderer = target.GetComponent<SpriteRenderer>();
                if (targetRenderer != null) swing.sortingOrder = Mathf.Max(swing.sortingOrder, targetRenderer.sortingOrder + 2);
                impactHasHit = true;
                target.TakeDamage(attackDamage);
            }
        }

        private bool Blocked(Vector2 origin, Vector2 destination, TargetHealth2D target)
        {
            foreach (var hit in Physics2D.LinecastAll(origin, destination))
            {
                var collider = hit.collider;
                if (collider.isTrigger || collider.transform.IsChildOf(transform) ||
                    collider.GetComponentInParent<TargetHealth2D>() == target) continue;
                return true;
            }
            return false;
        }
        private void ResolveEquipmentAttack()
        {
            int damage=EquipmentRules.Damage(equipmentWeapon);
            if(equipmentWeapon=="air-gun"){PlayerAirShot2D.Spawn(transform,equipmentDirection,damage);return;}
            var origin=(Vector2)transform.position;var center=origin+equipmentDirection*reach;hitTargets.Clear();
            foreach(var collider in Physics2D.OverlapCircleAll(center,hitRadius))
            {
                var target=collider.GetComponentInParent<TargetHealth2D>();
                if(target==null||!target.isActiveAndEnabled||hitTargets.Contains(target)||Blocked(origin,collider.ClosestPoint(origin),target))continue;
                hitTargets.Add(target);target.TakeDamage(damage);
            }
        }



        private void OnDisable()
        {
            equipmentPending=false;equipmentWeapon=null;
            if (swing != null) swing.enabled = false;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && swing != null) swing.enabled = false;
        }

        private void OnDestroy()
        {
            if (swing != null) Destroy(swing.gameObject);
        }
    }
}
