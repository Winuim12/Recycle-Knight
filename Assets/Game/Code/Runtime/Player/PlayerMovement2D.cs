using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class PlayerMovement2D : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        private Rigidbody2D body;
        private Vector2 movement;
        private bool focused = true;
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
            if (!focused || keyboard == null || GameFlowUI.IsBlockingGameplay || ActionLocked) return;
            movement = Vector2.ClampMagnitude(new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f)), 1f);
            if (movement.sqrMagnitude > 0f) FacingDirection = movement;
        }

        private void FixedUpdate() => body.linearVelocity = GameFlowUI.IsBlockingGameplay || ActionLocked ? Vector2.zero : movement * moveSpeed;

        private void Stop()
        {
            movement = Vector2.zero;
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
