using UnityEngine;
namespace RecycleKnight.Prototype
{
    public sealed class CleanupAtmosphere2D : MonoBehaviour
    {
        private CleanupArt art;
        private CleanupRestoration2D restoration;
        private SpriteRenderer[] clouds;
        private Vector3[] origins;
        private void Start()
        {
            art = CleanupArt.Load(); restoration = GetComponent<CleanupRestoration2D>();
            clouds = new SpriteRenderer[12]; origins = new Vector3[12];
            var random = new System.Random(GetComponent<ProceduralCleanupMap2D>().Layout.Seed ^ 441);
            for (int i = 0; i < clouds.Length; i++)
            {
                var cloud = new GameObject("Cosmetic drifting smog"); cloud.transform.SetParent(transform);
                origins[i] = new Vector3(random.Next(-16, 16), random.Next(-12, 12));
                cloud.transform.position = origins[i]; clouds[i] = cloud.AddComponent<SpriteRenderer>();
                clouds[i].sprite = art.Cell(art.effects, 4, 2, i % 4, 0, 2.3f);
                clouds[i].sharedMaterial = art.material; clouds[i].sortingOrder = 4000;
            }
        }
        private void Update()
        {
            if (clouds == null) return;
            for (int i = 0; i < clouds.Length; i++)
            {
                clouds[i].color = new Color(1, 1, 1, 0.14f * (1 - restoration.Displayed));
                clouds[i].transform.position = origins[i] + new Vector3(Mathf.Sin(Time.time * 0.17f + i) * 0.8f, Mathf.Cos(Time.time * 0.12f + i) * 0.25f);
            }
        }
    }
    public sealed class CleanupRecoveryEffect2D : MonoBehaviour
    {
        private float age;
        private SpriteRenderer visual;
        public static void Spawn(Vector2 position)
        {
            var art = CleanupArt.Load(); if (art == null) return;
            var host = new GameObject("Local restoration motes"); host.transform.position = position;
            var sr = host.AddComponent<SpriteRenderer>(); sr.sprite = art.Cell(art.effects, 4, 2, 0, 1, 0.9f);
            sr.sharedMaterial = art.material; sr.sortingOrder = 3900;
            host.AddComponent<CleanupRecoveryEffect2D>().visual = sr;
        }
        private void Update()
        {
            age += Time.deltaTime;
            var art = CleanupArt.Load(); visual.sprite = art.Cell(art.effects, 4, 2, Mathf.Min(3, (int)(age * 6f)), 1, 0.9f);
            visual.color = new Color(1, 1, 1, Mathf.Clamp01(1 - age));
            if (age > 1f) Destroy(gameObject);
        }
    }
}
