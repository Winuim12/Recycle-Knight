using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class PlayerMovement2D : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [Header("Footsteps")]
        [SerializeField, Min(.05f)] private float stepDistance = .45f;
        [SerializeField, Min(0f)] private float minimumStepInterval = .12f;
        private Rigidbody2D body;
        private Vector2 movement;
        private bool focused = true;
        private bool trackSteps;
        private Vector2 previousStepPosition;
        private float stepTravel, nextStepTime;
        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        public bool ActionLocked { get; set; }
        public float MoveSpeed=>moveSpeed;
        public Vector2 CinematicVelocity { get; private set; }
        public void SetCinematicVelocity(Vector2 velocity) { CinematicVelocity=velocity; if(velocity.sqrMagnitude>.001f)Face(velocity); }
        public void Face(Vector2 direction) { if (direction.sqrMagnitude > 0.001f) FacingDirection = direction.normalized; }

        private void Awake()
        {
            SceneReferences.Register(this);
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            movement = Vector2.zero;
            if (!focused || keyboard == null || GameFlowUI.IsBlockingGameplay || ActionLocked)
            {
                ResetFootsteps();
                return;
            }
            movement = Vector2.ClampMagnitude(new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f)), 1f);
            if (movement.sqrMagnitude > 0f) FacingDirection = movement;
        }

        private void FixedUpdate()
        {
            bool blocked = GameFlowUI.IsBlockingGameplay || ActionLocked;
            UpdateFootsteps(!blocked && movement.sqrMagnitude > .001f && body.simulated);
            body.linearVelocity = blocked ? Vector2.zero : movement * moveSpeed;
        }

        private void UpdateFootsteps(bool walking)
        {
            if (!walking)
            {
                ResetFootsteps();
                return;
            }
            var position = body.position;
            float distance = trackSteps ? Vector2.Distance(position, previousStepPosition) : 0f;
            previousStepPosition = position;
            trackSteps = true;
            // A scene placement or teleport is not a footfall.
            if (distance > moveSpeed * Time.fixedDeltaTime * 2.5f)
            {
                stepTravel = 0f;
                return;
            }
            stepTravel = Mathf.Min(stepDistance, stepTravel + distance);
            if (stepTravel < stepDistance || Time.time < nextStepTime || distance <= .001f) return;
            stepTravel = 0f;
            nextStepTime = Time.time + minimumStepInterval;
            GameFeedback.PlayFootstep();
        }

        private void ResetFootsteps()
        {
            trackSteps = false;
            stepTravel = 0f;
        }

        private void Stop()
        {
            movement = Vector2.zero;
            ResetFootsteps();
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        private void OnDisable() => Stop();
        private void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;
            if (!hasFocus) Stop();
        }
    }
}
