using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // UI-space sprite-footprint contacts only: no world colliders, gravity or bouncing.
    public sealed class RecyclingBagLayout
    {
        public const int Capacity = 5;
        public const float Radius = 40f;
        public static readonly Vector2 Size = new Vector2(560, 132);
        private const float Separation = Radius * 2 + 4;
        private readonly List<Vector2> positions = new List<Vector2>();
        private readonly Vector2[] previous = new Vector2[Capacity];
        private Vector2 grabOffset;
        private bool extracted;
        public int Held { get; private set; } = -1;
        public int Count => positions.Count;
        public Vector2 Position(int index) => positions[index];

        public void Clear() { positions.Clear(); Held = -1; extracted = false; }
        private static Vector2 Confine(Vector2 p) => new Vector2(Mathf.Clamp(p.x, Radius, Size.x - Radius), Mathf.Clamp(p.y, Radius, Size.y - Radius));
        private bool Free(Vector2 p, int ignore = -1)
        {
            for (int i = 0; i < positions.Count; i++)
                if (i != ignore && Mathf.Abs(positions[i].x - p.x) < Separation && Mathf.Abs(positions[i].y - p.y) < Separation) return false;
            return true;
        }
        private Vector2 FindSpace(Vector2 preferred, int ignore = -1)
        {
            preferred = Confine(preferred);
            if (Free(preferred, ignore)) return preferred;
            float best = float.PositiveInfinity; Vector2 found = preferred;
            for (float y = Radius; y <= Size.y - Radius; y += 4)
                for (float x = Radius; x <= Size.x - Radius; x += 4)
                {
                    var p = new Vector2(x, y); float score = (p - preferred).sqrMagnitude;
                    if (score < best && Free(p, ignore)) { best = score; found = p; }
                }
            if (!float.IsPositiveInfinity(best)) return found;
            // A jammed cluster is gently re-laid out rather than overlapping or losing an item.
            for (int i = 0; i < positions.Count; i++) positions[i] = Seed(i);
            if (ignore >= 0) return positions[ignore];
            return Seed(positions.Count);
        }
        private static Vector2 Seed(int index) => new Vector2(56 + index * 111, 58 + ((index * 29 + 7) % 34));
        public void Add()
        {
            if (positions.Count >= Capacity) return;
            positions.Add(FindSpace(Seed(positions.Count)));
        }
        public void Remove(int index)
        {
            positions.RemoveAt(index); Held = -1; extracted = false;
        }
        public bool Grab(Vector2 pointer)
        {
            if (Held >= 0) return false;
            for (int i = positions.Count - 1; i >= 0; i--)
                if (Mathf.Abs(pointer.x - positions[i].x) <= Radius && Mathf.Abs(pointer.y - positions[i].y) <= Radius)
                {
                    Held = i; extracted = false; grabOffset = positions[i] - pointer; return true;
                }
            return false;
        }
        public void MoveHeld(Vector2 pointer)
        {
            if (Held < 0) return;
            Vector2 destination = pointer + grabOffset;
            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(positions[Held], destination) / 10f), 1, 160);
            for (int step = 0; step < steps; step++)
            {
                for (int i = 0; i < positions.Count; i++) previous[i] = positions[i];
                bool wasExtracted = extracted;
                positions[Held] = Vector2.Lerp(positions[Held], destination, 1f / (steps - step));
                if (!extracted)
                {
                    // No top wall: the entire held item may pass over the mouth. Until then,
                    // left/right/bottom edges prevent dragging it through the bag's sides.
                    positions[Held] = new Vector2(Mathf.Clamp(positions[Held].x, Radius, Size.x - Radius), Mathf.Min(positions[Held].y, Size.y - Radius));
                    if (positions[Held].y + Radius <= 0) extracted = true;
                }
                ResolveContacts();
                if (!Separated())
                {
                    for (int i = 0; i < positions.Count; i++) positions[i] = previous[i];
                    extracted = wasExtracted;
                }
            }
        }
        private void ResolveContacts()
        {
            for (int pass = 0; pass < 40; pass++)
            {
                for (int i = 0; i < positions.Count; i++) if (i != Held) positions[i] = Confine(positions[i]);
                for (int i = 0; i < positions.Count; i++) for (int j = i + 1; j < positions.Count; j++)
                {
                    if (!Contact(positions[i], positions[j], out var normal, out float overlap)) continue;
                    if (i == Held || j == Held)
                    {
                        int other = i == Held ? j : i;
                        Vector2 away = i == Held ? normal : -normal;
                        positions[other] = Confine(positions[other] + away * overlap);
                        if (Contact(positions[Held], positions[other], out var correction, out float remainder)) positions[Held] -= correction * remainder;
                    }
                    else
                    { positions[i] = Confine(positions[i] - normal * overlap * .5f); positions[j] = Confine(positions[j] + normal * overlap * .5f); }
                }
                if (!extracted)
                {
                    var held = positions[Held];
                    positions[Held] = new Vector2(Mathf.Clamp(held.x, Radius, Size.x - Radius), Mathf.Min(held.y, Size.y - Radius));
                }
            }
        }
        private bool Separated()
        {
            for (int i = 0; i < positions.Count; i++) for (int j = i + 1; j < positions.Count; j++)
                if (Contact(positions[i], positions[j], out _, out float overlap) && overlap > .01f) return false;
            return true;
        }
        private static bool Contact(Vector2 a, Vector2 b, out Vector2 normal, out float overlap)
        {
            Vector2 d = b - a; float x = Separation - Mathf.Abs(d.x), y = Separation - Mathf.Abs(d.y);
            if (x <= 0 || y <= 0) { normal = Vector2.zero; overlap = 0; return false; }
            if (x <= y) { normal = new Vector2(d.x < 0 ? -1 : 1, 0); overlap = x; }
            else { normal = new Vector2(0, d.y < 0 ? -1 : 1); overlap = y; }
            return true;
        }
        public void Release()
        {
            if (Held < 0) return;
            int index = Held; Held = -1; extracted = false;
            positions[index] = FindSpace(positions[index], index);
        }
    }
}
