using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class BagMonsterVisual2D : MonoBehaviour
    {
        private MeleeEnemy2D enemy;
        private SpriteRenderer visual;
        private CleanupArt art;
        private void Awake()
        {
            enemy = GetComponent<MeleeEnemy2D>(); visual = GetComponent<SpriteRenderer>(); art = CleanupArt.Load();
            visual.drawMode = SpriteDrawMode.Simple;
            GetComponent<TargetHealth2D>().Defeated += Defeated;
        }
        private void LateUpdate()
        {
            var facing = StudentAnimationFrames.ResolveFacing(enemy.Facing);
            int row = enemy.IsWindingUp || enemy.IsRecovering ? 2 : GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude > 0.02f ? 1 : 0;
            int frame = row == 2 ? Mathf.Clamp((int)(enemy.BitePhase * 6f), 0, 5) : (int)(Time.time * (row == 1 ? 8 : 4)) % 6;
            visual.sprite = art.Monster(facing, row, frame); visual.flipX = facing == StudentFacing.Left;
            visual.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100);
        }
        private void Defeated(TargetHealth2D health)
        {
            var corpse = new GameObject("Bag monster defeat"); corpse.transform.position = transform.position;
            var sr = corpse.AddComponent<SpriteRenderer>(); sr.sharedMaterial = art.material;
            sr.sortingOrder = visual.sortingOrder; sr.flipX = visual.flipX;
            corpse.AddComponent<CleanupDefeatVisual2D>().Initialize(art, StudentAnimationFrames.ResolveFacing(enemy.Facing), sr);
        }
    }
    public sealed class CleanupDefeatVisual2D : MonoBehaviour
    {
        private CleanupArt art; private StudentFacing facing; private SpriteRenderer visual; private float age;
        public void Initialize(CleanupArt a, StudentFacing f, SpriteRenderer sr) { art = a; facing = f; visual = sr; }
        private void Update()
        {
            age += Time.deltaTime;
            visual.sprite = art.Monster(facing, 3, Mathf.Min(5, (int)(age * 10)));
            visual.color = new Color(1, 1, 1, Mathf.Clamp01((0.9f - age) / 0.3f));
            if (age > 0.9f) Destroy(gameObject);
        }
    }
}
