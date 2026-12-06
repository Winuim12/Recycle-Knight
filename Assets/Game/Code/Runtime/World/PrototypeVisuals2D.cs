using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Small point-filtered silhouettes share a 16 px grid. Colliders and root transforms stay authored.
    [RequireComponent(typeof(SpriteRenderer))]
    [DefaultExecutionOrder(-100)]
    public sealed class PrototypeVisuals2D : MonoBehaviour
    {
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private SpriteRenderer renderer2D;
        private Rigidbody2D body;
        private PlayerMovement2D player;
        private WasteItem2D waste;
        private string kind;
        private int lastFrame = -1;
        private float swingUntil;
        private Sprite studentIdle;
        private Sprite[] studentFrames;
        private float animationStarted;
        private float swingStarted;
        private StudentFacing attackFacing;
        private bool directionalStudent;
        private PlayerFeedbackArt feedbackArt;
        public string StudentAnimation { get; private set; } = "Idle";
        public int StudentFrame { get; private set; }
        public StudentFacing StudentDirection { get; private set; } = StudentFacing.Down;

        private void OnEnable()
        {
            // Refresh component ownership after Editor script reloads or cloning a companion.
            renderer2D=GetComponent<SpriteRenderer>();body=GetComponent<Rigidbody2D>();
            player=GetComponent<PlayerMovement2D>();
            if(player==null)
            {
                studentIdle=null;studentFrames=null;feedbackArt=null;directionalStudent=false;
            }
        }

        private void Awake()
        {
            renderer2D = GetComponent<SpriteRenderer>();
            body = GetComponent<Rigidbody2D>();
            player = GetComponent<PlayerMovement2D>();
            // Keep the imported student art on the playable character only. The friend
            // and enemies continue to use their existing prototype sprites.
            if (player != null)
            {
                studentIdle = GameAssets.Load<Sprite>("Characters/HcmutStudentIdle-v1");
                studentFrames = StudentAnimationFrames.Load();
                directionalStudent = StudentAnimationFrames.HasDirectionalSet;
                feedbackArt = PlayerFeedbackArt.Load();
                PlayerSpriteGeometry.NormalizeScale(transform);
                if (studentIdle != null)
                {
                    renderer2D.drawMode = SpriteDrawMode.Simple;
                    renderer2D.color = Color.white;
                }
            }
            waste = GetComponent<WasteItem2D>();
            kind = waste != null ? "waste" + (int)waste.Category : player != null || name == "Student Friend" ? "knight" :
                GetComponent<BossEnemy2D>() != null || name.ToLowerInvariant().Contains("boss") ? "boss" :
                GetComponent<RangedEnemy2D>() != null || name.ToLowerInvariant().Contains("ranged") ? "ranged" : "enemy";
            SetFrame(0);
        }

        public void ShowSwing()
        {
            swingStarted = Time.time;
            if (player != null) attackFacing = StudentAnimationFrames.ResolveFacing(player.FacingDirection);
            swingUntil = Time.time + (studentFrames != null ? 0.32f : 0.16f);
        }

        private void LateUpdate()
        {
            if (GetComponent<BagMonsterVisual2D>() != null || GetComponent<CleanupArtSprite2D>() != null) return;
            var health = player != null ? GetComponent<PlayerHealth2D>() : null;
            if (health != null && health.IsDefeated && feedbackArt != null && feedbackArt.HasDefeat)
            {
                StudentAnimation = "Defeat";
                StudentFrame = Mathf.Min(5, (int)(health.DefeatElapsed / (PlayerFeedbackArt.DefeatDuration / 6)));
                StudentDirection = health.DefeatedFacing;
                renderer2D.sprite = feedbackArt.Defeat(StudentDirection, StudentFrame);
                renderer2D.flipX = StudentDirection == StudentFacing.Left;
                return;
            }
            var collection = GetComponent<PlayerCollect2D>();
            var tree = MagicalTree2D.ActiveCleaner;
            if (player != null && tree != null && tree.Cleaner == player && CleanupArt.Load() != null)
            {
                StudentAnimation = "Collect"; StudentFrame = tree.CleaningFrame;
                StudentDirection = StudentAnimationFrames.ResolveFacing(player.FacingDirection);
                renderer2D.sprite = CleanupArt.Load().Student(StudentDirection, StudentFrame);
                renderer2D.flipX = StudentDirection == StudentFacing.Left;
                return;
            }
            if (collection != null && collection.IsCollecting && CleanupArt.Load() != null)
            {
                StudentAnimation = "Collect"; StudentFrame = collection.Frame; StudentDirection = collection.Facing;
                renderer2D.sprite = CleanupArt.Load().Student(StudentDirection, StudentFrame);
                renderer2D.flipX = StudentDirection == StudentFacing.Left;
                // New sheet anchors at feet while the legacy player anchors .55 local units higher.
                return;
            }
            var moving = (body != null && body.linearVelocity.sqrMagnitude > 0.02f) ||
                (player != null && player.CinematicVelocity.sqrMagnitude > .02f);
            var equippedAttack=GetComponent<PlayerAttack2D>();
            if(player!=null&&equippedAttack!=null&&equippedAttack.EquipmentAttackActive&&EquipmentArt.Load()!=null)
            {
                StudentAnimation=equippedAttack.EquipmentWeapon=="air-gun"?"Fire":"Attack";
                StudentFrame=equippedAttack.EquipmentFrame;StudentDirection=equippedAttack.EquipmentFacing;
                var equippedFrame=EquipmentArt.Load().Body(equippedAttack.EquipmentWeapon=="air-gun",StudentDirection,StudentFrame);
                if(equippedFrame!=null){renderer2D.sprite=equippedFrame;renderer2D.flipX=StudentDirection==StudentFacing.Left;return;}
            }
            if (player != null && studentFrames != null)
            {
                var next = Time.time < swingUntil ? "Attack" : moving ? "Walk" : "Idle";
                if (StudentAnimation != next)
                {
                    StudentAnimation = next;
                    animationStarted = next == "Attack" ? swingStarted : Time.time;
                }
                var elapsed = Time.time - animationStarted;
                StudentFrame = next == "Attack" ? Mathf.Min(3, (int)(elapsed / 0.08f)) :
                    (int)(elapsed * (next == "Walk" ? 8f : 3f)) % 4;
                var row = next == "Attack" ? 2 : next == "Walk" ? 1 : 0;
                StudentDirection = next == "Attack" ? attackFacing : StudentAnimationFrames.ResolveFacing(player.FacingDirection);
                var index = directionalStudent ? StudentAnimationFrames.FrameIndex(StudentDirection, row, StudentFrame) : row * 4 + StudentFrame;
                renderer2D.sprite = studentFrames[index];
                renderer2D.flipX = directionalStudent && StudentDirection == StudentFacing.Left;
                return;
            }
            var frame = Time.time < swingUntil ? 3 : moving ? 1 + ((int)(Time.time * 8f) % 2) : ((int)(Time.time * 1.5f) % 2 == 0 ? 0 : 4);
            SetFrame(frame);
            if (studentIdle == null && player != null && Mathf.Abs(player.FacingDirection.x) > 0.01f)
                renderer2D.flipX = player.FacingDirection.x < 0;
        }

        private void SetFrame(int frame)
        {
            if (GetComponent<BagMonsterVisual2D>() != null || GetComponent<CleanupArtSprite2D>() != null) return;
            if (lastFrame == frame) return;
            lastFrame = frame;
            renderer2D.sprite = studentIdle != null ? studentIdle : GetSprite(kind, frame);
        }

        public static Sprite SwingSprite => GetSprite("swing", 0);
        public static Texture2D WasteIcon(WasteCategory category) => GetSprite("waste" + (int)category, 0).texture;

        private static Sprite GetSprite(string kind, int frame)
        {
            var key = kind + frame;
            if (Sprites.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var pixels = new Color[256];
            var ink = new Color(0.12f, 0.16f, 0.20f);
            var shade = new Color(0.54f, 0.62f, 0.65f);
            void Pixel(int x, int y, Color color)
            {
                if (x >= 0 && x < 16 && y >= 0 && y < 16) pixels[y * 16 + x] = color;
            }
            void Box(int x, int y, int width, int height, Color color)
            {
                for (var yy = y; yy < y + height; yy++)
                    for (var xx = x; xx < x + width; xx++) Pixel(xx, yy, color);
            }
            if (kind == "swing")
            {
                for (var y = 4; y < 16; y++)
                    for (var x = 0; x < 16; x++)
                    {
                        var distance = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 4f));
                        if (distance > 5f && distance < 8f) Pixel(x, y, Color.white);
                    }
            }
            else if (kind.StartsWith("waste"))
            {
                var category = kind[kind.Length - 1] - '0';
                if (category == (int)WasteCategory.Recyclable)
                {
                    Box(6, 11, 4, 4, ink); Box(5, 3, 6, 9, ink);
                    Box(6, 4, 4, 7, Color.white); Box(7, 12, 2, 2, shade); Box(6, 6, 4, 2, shade);
                }
                else if (category == (int)WasteCategory.Organic)
                {
                    Box(7, 2, 2, 11, ink); Box(4, 5, 8, 7, ink);
                    Box(5, 6, 3, 6, Color.white); Box(9, 7, 2, 4, shade); Pixel(6, 12, Color.white);
                }
                else if (category == (int)WasteCategory.Hazardous)
                {
                    Box(4, 3, 8, 10, ink); Box(6, 13, 4, 2, ink); Box(5, 4, 6, 8, Color.white);
                    Box(7, 8, 2, 3, ink); Box(6, 9, 4, 1, ink); Box(6, 5, 4, 1, ink);
                }
                else
                {
                    Box(4, 3, 8, 8, ink); Box(6, 11, 4, 2, ink); Box(5, 4, 6, 6, Color.white);
                    Box(6, 7, 4, 1, shade); Box(7, 5, 1, 5, shade); Pixel(8, 13, Color.white);
                }
                if (frame == 4) { Pixel(2, 12, Color.white); Pixel(13, 5, Color.white); }
            }
            else
            {
                var knight = kind == "knight";
                var bob = frame == 4 ? 1 : 0;
                Box(4, 7 + bob, 8, 7, ink); Box(5, 8 + bob, 6, 5, Color.white);
                Box(5, 9 + bob, 6, 2, ink);
                if (knight) { Box(7, 9 + bob, 1, 2, shade); Box(7, 14, 2, 2, Color.white); }
                else { Pixel(5, 10 + bob, Color.white); Pixel(10, 10 + bob, Color.white); Box(3, 13, 2, 2, ink); Box(11, 13, 2, 2, ink); }
                Box(4, 3, 8, 5, ink); Box(5, 4, 6, 3, shade); Box(6, 5, 4, 2, Color.white);
                Box(2, frame == 3 ? 7 : 4, 2, 4, ink); Box(12, frame == 3 ? 7 : 4, 2, 4, ink);
                Box(3, frame == 3 ? 8 : 5, 1, 2, Color.white); Box(12, frame == 3 ? 8 : 5, 1, 2, Color.white);
                Box(4, frame == 1 ? 0 : 1, 3, 3, ink); Box(9, frame == 2 ? 0 : 1, 3, 3, ink);
                if (kind == "ranged") { Box(12, 5, 3, 5, Color.white); Box(13, 6, 1, 3, ink); }
                if (kind == "boss") { Box(2, 14, 12, 1, Color.white); Box(3, 15, 2, 1, Color.white); Box(7, 15, 2, 1, Color.white); Box(11, 15, 2, 1, Color.white); }
            }
            var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false) { name = "Pixel " + key, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(pixels);
            texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f, 0,
                SpriteMeshType.FullRect, new Vector4(2f, 2f, 2f, 2f));
            sprite.name = key;
            Sprites[key] = sprite;
            return sprite;
        }
    }
}
