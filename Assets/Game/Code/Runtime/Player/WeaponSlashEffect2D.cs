using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Procedural swing trails for equipped weapons: a crescent that sweeps across the facing direction,
    // tapers toward its tail and fades out. The air gun gets a muzzle burst; its shots get an impact puff.
    public sealed class WeaponSlashEffect2D : MonoBehaviour
    {
        private struct Style
        {
            public float radius, thickness, span, delay, sweep, life;
            public Color body, core;
            public int particles; public Color particle;
        }
        private struct Mote { public Vector2 position, velocity; public float size; public Color color; }

        private static Style For(string weapon)
        {
            switch (weapon)
            {
                case "mighty-sword":
                    return new Style { radius = 1.05f, thickness = .5f, span = 170f, delay = .03f, sweep = .11f, life = .26f,
                        body = new Color(.62f, .9f, 1f, .78f), core = new Color(1f, 1f, 1f, .95f), particles = 6, particle = new Color(1f, .92f, .55f, 1f) };
                case "recycle-broom":
                    return new Style { radius = 1f, thickness = .58f, span = 150f, delay = .04f, sweep = .13f, life = .28f,
                        body = new Color(.6f, .9f, .45f, .55f), core = new Color(.92f, 1f, .82f, .75f), particles = 8, particle = new Color(.55f, .78f, .34f, 1f) };
                default: // plastic tube and any other melee weapon
                    return new Style { radius = .85f, thickness = .32f, span = 120f, delay = .04f, sweep = .1f, life = .2f,
                        body = new Color(.6f, .82f, 1f, .5f), core = new Color(.95f, .98f, 1f, .7f), particles = 0 };
            }
        }

        private Style style;
        private bool burst;
        private float started, facingAngle, swingSign;
        private Transform owner;
        private Mesh mesh;
        private MeshRenderer visual;
        private readonly List<Vector3> vertices = new List<Vector3>(256);
        private readonly List<Color> colors = new List<Color>(256);
        private readonly List<int> triangles = new List<int>(512);
        private readonly List<Mote> motes = new List<Mote>();
        private static readonly Vector2 BodyCentre = new Vector2(0f, .06f);   // world offset from the player's pivot

        public static void Spawn(Transform player, string weapon, Vector2 direction)
        {
            if (player == null || string.IsNullOrEmpty(weapon)) return;
            if (direction.sqrMagnitude < .001f) direction = Vector2.down;
            var effect = Create(player, weapon == "air-gun" ? "Air gun burst" : "Weapon slash trail");
            effect.burst = weapon == "air-gun";
            effect.style = effect.burst ? new Style { radius = .55f, life = .2f, delay = .1f, body = new Color(.75f, .95f, 1f, .8f) } : For(weapon);
            effect.facingAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            // Sweep from the upper side of the facing direction to the lower side.
            effect.swingSign = direction.x < -.3f ? -1f : 1f;
            effect.visual.sortingOrder = direction.y > .55f ? -1 : 20;
            if (effect.style.particles > 0)
            {
                for (int i = 0; i < effect.style.particles; i++)
                {
                    float a = (effect.facingAngle + Random.Range(-.45f, .45f) * effect.style.span) * Mathf.Deg2Rad;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    effect.motes.Add(new Mote { position = dir * effect.style.radius * Random.Range(.75f, 1f),
                        velocity = dir * Random.Range(.8f, 1.8f) + Random.insideUnitCircle * .4f,
                        size = Random.Range(.05f, .09f), color = effect.style.particle });
                }
            }
        }

        // Small expanding ring where an air shot lands.
        public static void Puff(Transform player, Vector2 point)
        {
            var effect = Create(null, "Air impact puff");
            effect.transform.position = new Vector3(point.x, point.y, 0f);
            effect.burst = true;
            effect.style = new Style { radius = .4f, life = .18f, delay = 0f, body = new Color(.8f, .97f, 1f, .75f) };
            var source = player != null ? player.GetComponent<SpriteRenderer>() : null;
            if (source != null) { effect.visual.sortingLayerID = source.sortingLayerID; effect.visual.sortingOrder = source.sortingOrder + 30; }
            effect.facingAngle = 0f; effect.swingSign = 1f;
        }

        private static WeaponSlashEffect2D Create(Transform player, string label)
        {
            var go = new GameObject(label);
            if (player != null)
            {
                // Child of the player so it follows the swing and sorts inside the player's sorting group.
                go.transform.SetParent(player, false);
                float scale = Mathf.Abs(player.lossyScale.x);
                go.transform.localScale = Vector3.one / Mathf.Max(.0001f, scale);
                go.transform.localPosition = new Vector3(0f, BodyCentre.y / Mathf.Max(.0001f, Mathf.Abs(player.lossyScale.y)), 0f);
            }
            var effect = go.AddComponent<WeaponSlashEffect2D>();
            effect.owner = player; effect.started = Time.time;
            effect.mesh = new Mesh { name = label }; effect.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = effect.mesh;
            effect.visual = go.AddComponent<MeshRenderer>();
            effect.visual.sharedMaterial = GameAssets.Load<Material>("BossWarningGround");
            var source = player != null ? player.GetComponent<SpriteRenderer>() : null;
            if (source != null) effect.visual.sortingLayerID = source.sortingLayerID;
            effect.visual.enabled = false;
            return effect;
        }

        private void LateUpdate()
        {
            float t = Time.time - started - style.delay;
            if (t > style.life || (owner == null && transform.parent != null)) { Destroy(gameObject); return; }
            vertices.Clear(); colors.Clear(); triangles.Clear();
            if (t >= 0f)
            {
                if (burst) BuildBurst(t); else BuildSlash(t);
                BuildMotes(t);
            }
            mesh.Clear();
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0, true);
            visual.enabled = vertices.Count > 0;
        }

        private void BuildSlash(float t)
        {
            // Tip races ahead (ease-out), the tail follows and catches up, so the crescent shrinks away.
            float tip = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / style.sweep), 3f);
            float tail = Mathf.Clamp01((t - style.sweep * .35f) / (style.life - style.sweep * .35f));
            tail = tail * tail;
            if (tip - tail <= .01f) return;
            float start = facingAngle + swingSign * style.span * .5f, end = facingAngle - swingSign * style.span * .5f;
            float fade = 1f - Mathf.Clamp01((t - style.sweep) / (style.life - style.sweep));
            const int segments = 22;
            int baseIndex = vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;                         // 0 = tail, 1 = tip
                float a = Mathf.Lerp(start, end, Mathf.Lerp(tail, tip, u)) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float width = style.thickness * (.12f + .88f * Mathf.Pow(u, .6f)) * (1f - .25f * (1f - fade));
                float alpha = Mathf.Pow(u, 1.3f) * fade;
                var outer = dir * style.radius; var inner = dir * (style.radius - width); var edge = dir * (style.radius - width * .28f);
                vertices.Add(outer); vertices.Add(edge); vertices.Add(inner);
                colors.Add(Fade(style.core, alpha)); colors.Add(Fade(style.body, alpha)); colors.Add(Fade(style.body, 0f));
                if (i == 0) continue;
                int p = baseIndex + (i - 1) * 3, c = baseIndex + i * 3;
                Quad(p, c, c + 1, p + 1); Quad(p + 1, c + 1, c + 2, p + 2);
            }
        }

        private void BuildBurst(float t)
        {
            // Expanding ring plus three short streaks along the shot direction.
            float u = Mathf.Clamp01(t / style.life), ease = 1f - (1f - u) * (1f - u), alpha = 1f - u;
            float r = style.radius * (.3f + .7f * ease), w = .07f * (1f - .5f * u);
            var dirForward = new Vector2(Mathf.Cos(facingAngle * Mathf.Deg2Rad), Mathf.Sin(facingAngle * Mathf.Deg2Rad));
            var centre = owner != null ? dirForward * .55f : Vector2.zero;
            const int segments = 28;
            int baseIndex = vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vertices.Add(centre + d * r); vertices.Add(centre + d * Mathf.Max(0f, r - w));
                colors.Add(Fade(style.body, alpha)); colors.Add(Fade(style.body, alpha * .2f));
                if (i > 0) { int p = baseIndex + (i - 1) * 2, c = baseIndex + i * 2; Quad(p, c, c + 1, p + 1); }
            }
            if (owner == null) return;
            var side = new Vector2(-dirForward.y, dirForward.x);
            for (int k = -1; k <= 1; k++)
            {
                var from = centre + side * (k * .12f) + dirForward * (.1f + .5f * ease);
                var to = from + dirForward * (.25f * (1f - u) + .05f);
                Strip(from, to, .035f, Fade(style.body, alpha * (k == 0 ? 1f : .6f)));
            }
        }

        private void BuildMotes(float t)
        {
            float alpha = 1f - Mathf.Clamp01(t / style.life);
            foreach (var m in motes)
            {
                var p = m.position + m.velocity * t; float s = m.size * (1f - .4f * (t / style.life));
                // Little diamonds read as sparks (sword) or leaves/dust (broom).
                int b = vertices.Count;
                vertices.Add(p + new Vector2(0, s)); vertices.Add(p + new Vector2(s, 0)); vertices.Add(p + new Vector2(0, -s)); vertices.Add(p + new Vector2(-s, 0));
                var c = Fade(m.color, alpha); colors.Add(c); colors.Add(c); colors.Add(c); colors.Add(c);
                Quad(b, b + 1, b + 2, b + 3);
            }
        }

        private void Strip(Vector2 a, Vector2 b, float width, Color color)
        {
            var dir = (b - a).normalized; var n = new Vector2(-dir.y, dir.x) * width * .5f;
            int i = vertices.Count;
            vertices.Add(a + n); vertices.Add(b + n); vertices.Add(b - n); vertices.Add(a - n);
            colors.Add(color); colors.Add(color); colors.Add(color); colors.Add(color);
            Quad(i, i + 1, i + 2, i + 3);
        }
        private void Quad(int a, int b, int c, int d) { triangles.Add(a); triangles.Add(b); triangles.Add(c); triangles.Add(a); triangles.Add(c); triangles.Add(d); }
        private static Color Fade(Color c, float alpha) { c.a *= Mathf.Clamp01(alpha); return c; }
        private void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
