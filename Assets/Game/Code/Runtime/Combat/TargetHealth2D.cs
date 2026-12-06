using System;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TargetHealth2D : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximumHealth = 10;
        [SerializeField, Min(0f)] private float flashDuration = 0.12f;
        private float flashUntil;
        public int CurrentHealth { get; private set; }
        public int MaximumHealth => maximumHealth;
        public bool IsHitFlashing => Time.time < flashUntil;
        public float HitFlashStrength => flashDuration <= 0 ? 0 : Mathf.Clamp01((flashUntil-Time.time)/flashDuration);
        public event Action<TargetHealth2D> Defeated;
        private void OnEnable()=>SceneActors.Register(this);
        private void OnDisable()=>SceneActors.Remove(this);
        public void Configure(int health) { maximumHealth = Mathf.Max(1,health); CurrentHealth = maximumHealth; }

        private void Awake()
        {
            CurrentHealth = maximumHealth;
            if(GetComponent<EnemyHitFeedback2D>()==null)gameObject.AddComponent<EnemyHitFeedback2D>();
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || CurrentHealth <= 0) return;
            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            GameFeedback.Play(CurrentHealth == 0 ? "defeat" : "hit");
            if (CurrentHealth == 0)
            {
                Defeated?.Invoke(this);
                // Disable immediately so subsequent queries cannot hit a dying target.
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            flashUntil = Time.time + flashDuration;
            React();
        }

        // Hit reaction: recoil pose for every target, knockback for ordinary enemies (never the boss).
        private void React()
        {
            var player = SceneReferences.Find<PlayerMovement2D>();
            Vector2 away = player != null ? (Vector2)(transform.position - player.transform.position) : Vector2.zero;
            GetComponent<EnemyHitFeedback2D>()?.React(away);
            if (GetComponent<BossEnemy2D>() != null || GetComponent<Rigidbody2D>() == null) return;
            var knockback = GetComponent<EnemyKnockback2D>();
            if (knockback == null) knockback = gameObject.AddComponent<EnemyKnockback2D>();
            knockback.Push(away);
        }

    }
}
