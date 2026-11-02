using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Small bounded breadth-first grid. Static box bounds are sampled once per enemy;
    // route search runs at most twice a second, with direct movement between waypoints.
    public sealed class EnemyNavigation2D
    {
        private const int Width = 45;
        private const float Cell = 0.65f;
        private readonly List<Bounds> obstacles = new List<Bounds>();
        private readonly List<Vector2> route = new List<Vector2>();
        private readonly int[] parents = new int[Width * Width];
        private readonly int[] queue = new int[Width * Width];
        private readonly bool[] blocked = new bool[Width * Width];
        private float nextSearch;
        private Vector2 lastGoal;

        public EnemyNavigation2D(Collider2D owner)
        {
            var clearance = Mathf.Max(owner.bounds.extents.x, owner.bounds.extents.y) + 0.07f;
            var origin = owner.attachedRigidbody != null ? (Vector3)owner.attachedRigidbody.position : owner.transform.position;
            var footprintOffset = owner.bounds.center - origin;
            foreach (var obstacle in Object.FindObjectsByType<Collider2D>())
            {
                bool pool = obstacle.GetComponent<AcidPool2D>() != null;
                if ((obstacle.isTrigger && !pool) || obstacle == owner ||
                    obstacle.GetComponentInParent<PlayerHealth2D>() != null ||
                    obstacle.GetComponentInParent<TargetHealth2D>() != null ||
                    (obstacle is not BoxCollider2D && !pool)) continue;
                var bounds = obstacle.bounds;
                // Search positions are Rigidbody origins. Translate solids so clearance
                // includes a feet-anchored collider whose centre is above that origin.
                bounds.center -= new Vector3(footprintOffset.x, footprintOffset.y, 0f);
                bounds.Expand(new Vector3(clearance * 2f, clearance * 2f, 0f));
                obstacles.Add(bounds);
            }
        }

        public Vector2 Direction(Vector2 position, Vector2 goal)
        {
            if (Occupied(position))
            {
                // Physics contacts can push the center into the extra navigation margin.
                // Leave through a nearest face before searching; never route through the box.
                route.Clear();
                nextSearch = 0f;
                return EscapeDirection(position);
            }
            if (Clear(position, goal)) return (goal - position).normalized;
            if (Time.time >= nextSearch || (goal - lastGoal).sqrMagnitude > 1f)
            {
                nextSearch = Time.time + 0.5f;
                lastGoal = goal;
                Search(position, goal);
            }
            while (route.Count > 0 && (route[0] - position).sqrMagnitude < 0.09f)
                route.RemoveAt(0);
            if (route.Count == 0) return Vector2.zero;
            // Skip redundant corners only when the full enemy footprint fits.
            while (route.Count > 1 && Clear(position, route[1])) route.RemoveAt(0);
            return (route[0] - position).normalized;
        }

        private Vector2 EscapeDirection(Vector2 position)
        {
            var bestDirection = Vector2.zero;
            var bestDistance = float.PositiveInfinity;
            // Include diagonals so two touching safety margins can be left together.
            for (var candidate = 0; candidate < 8; candidate++)
            {
                var angle = candidate * Mathf.PI / 4f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var exitDistance = 0f;
                var safe = true;
                foreach (var bounds in obstacles)
                {
                    if (!Contains(bounds, position)) continue;
                    var left = position.x - bounds.min.x;
                    var right = bounds.max.x - position.x;
                    var down = position.y - bounds.min.y;
                    var up = bounds.max.y - position.y;
                    var nearest = Mathf.Min(Mathf.Min(left, right), Mathf.Min(down, up));
                    // Moving toward a nearest face monotonically reduces overlap.
                    // Crossing to the far face would move through the actual wall.
                    const float tolerance = 0.001f;
                    var outward = (left <= nearest + tolerance && direction.x < -0.01f) ||
                        (right <= nearest + tolerance && direction.x > 0.01f) ||
                        (down <= nearest + tolerance && direction.y < -0.01f) ||
                        (up <= nearest + tolerance && direction.y > 0.01f);
                    if (!outward) { safe = false; break; }
                    var distance = float.PositiveInfinity;
                    if (direction.x > 0.01f) distance = Mathf.Min(distance, right / direction.x);
                    if (direction.x < -0.01f) distance = Mathf.Min(distance, -left / direction.x);
                    if (direction.y > 0.01f) distance = Mathf.Min(distance, up / direction.y);
                    if (direction.y < -0.01f) distance = Mathf.Min(distance, -down / direction.y);
                    exitDistance = Mathf.Max(exitDistance, distance + 0.03f);
                }
                if (!safe || exitDistance >= bestDistance) continue;
                var delta = direction * exitDistance;
                foreach (var bounds in obstacles)
                {
                    if (Contains(bounds, position)) continue;
                    var enter = 0f;
                    var leave = 1f;
                    if (Clip(position.x, delta.x, bounds.min.x, bounds.max.x, ref enter, ref leave) &&
                        Clip(position.y, delta.y, bounds.min.y, bounds.max.y, ref enter, ref leave))
                    { safe = false; break; }
                }
                if (!safe) continue;
                bestDirection = direction;
                bestDistance = exitDistance;
            }
            return bestDirection;
        }

        private static bool Contains(Bounds bounds, Vector2 point) =>
            point.x >= bounds.min.x && point.x <= bounds.max.x &&
            point.y >= bounds.min.y && point.y <= bounds.max.y;
        private void Search(Vector2 start, Vector2 goal)
        {
            route.Clear();
            var origin = start - Vector2.one * (Width / 2 * Cell);
            var goalX = Mathf.Clamp(Mathf.RoundToInt((goal.x - origin.x) / Cell), 0, Width - 1);
            var goalY = Mathf.Clamp(Mathf.RoundToInt((goal.y - origin.y) / Cell), 0, Width - 1);
            var goalIndex = goalY * Width + goalX;
            for (var i = 0; i < parents.Length; i++)
            {
                parents[i] = -1;
                blocked[i] = Occupied(origin + new Vector2(i % Width, i / Width) * Cell);
            }
            var startIndex = Width / 2 * Width + Width / 2;
            parents[startIndex] = startIndex;
            queue[0] = startIndex;
            var best = startIndex;
            var bestDistance = (start - goal).sqrMagnitude;
            var head = 0;
            var tail = 1;
            while (head < tail && parents[goalIndex] < 0)
            {
                var current = queue[head++];
                var x = current % Width;
                var y = current / Width;
                var distanceToGoal = (origin + new Vector2(x, y) * Cell - goal).sqrMagnitude;
                if (distanceToGoal < bestDistance) { best = current; bestDistance = distanceToGoal; }
                for (var direction = 0; direction < 4; direction++)
                {
                    var nx = x + (direction == 0 ? 1 : direction == 1 ? -1 : 0);
                    var ny = y + (direction == 2 ? 1 : direction == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= Width || ny >= Width) continue;
                    var next = ny * Width + nx;
                    if (parents[next] >= 0 || blocked[next]) continue;
                    if (!Clear(origin + new Vector2(x, y) * Cell, origin + new Vector2(nx, ny) * Cell)) continue;
                    parents[next] = current;
                    queue[tail++] = next;
                }
            }
            if (parents[goalIndex] < 0) goalIndex = best;
            for (var cursor = goalIndex; cursor != startIndex; cursor = parents[cursor])
                route.Add(origin + new Vector2(cursor % Width, cursor / Width) * Cell);
            route.Reverse();
        }

        private bool Occupied(Vector2 point)
        {
            foreach (var bounds in obstacles)
                if (point.x >= bounds.min.x && point.x <= bounds.max.x &&
                    point.y >= bounds.min.y && point.y <= bounds.max.y) return true;
            return false;
        }

        private bool Clear(Vector2 start, Vector2 end)
        {
            var direction = end - start;
            foreach (var bounds in obstacles)
            {
                var enter = 0f;
                var leave = 1f;
                if (Clip(start.x, direction.x, bounds.min.x, bounds.max.x, ref enter, ref leave) &&
                    Clip(start.y, direction.y, bounds.min.y, bounds.max.y, ref enter, ref leave)) return false;
            }
            return true;
        }

        private static bool Clip(float start, float delta, float min, float max, ref float enter, ref float leave)
        {
            if (Mathf.Abs(delta) < 0.0001f) return start >= min && start <= max;
            var a = (min - start) / delta;
            var b = (max - start) / delta;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            leave = Mathf.Min(leave, Mathf.Max(a, b));
            return enter <= leave;
        }

        public static bool CanSee(Transform owner, PlayerHealth2D player)
        {
            foreach (var hit in Physics2D.LinecastAll(owner.position, player.transform.position))
            {
                if (hit.collider.isTrigger || hit.collider.transform.IsChildOf(owner) ||
                    hit.collider.transform.IsChildOf(player.transform)) continue;
                return false;
            }
            return true;
        }
    }
}


