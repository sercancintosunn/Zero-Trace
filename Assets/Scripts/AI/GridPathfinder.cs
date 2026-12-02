using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Izgara tabanlı A* yol bulucu. Dünyayı 0,5 birimlik karelere böler; bir karenin
/// geçilebilir olup olmadığını fizik sorgusuyla anlar (duvarlar ve kapalı kapılar engeldir,
/// karakterler engel değildir). Kapı açılınca yol kendiliğinden açılır, ayrıca harita gerekmez.
/// </summary>
public static class GridPathfinder
{
    public const float CellSize = 0.5f;
    private const int MaxExpandedNodes = 4000;

    private static readonly Collider2D[] overlapResults = new Collider2D[8];
    private static readonly RaycastHit2D[] castResults = new RaycastHit2D[8];
    private static readonly ContactFilter2D solidFilter = new ContactFilter2D { useTriggers = false };

    private static readonly Vector2Int[] Neighbours =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
    };

    // Tek bir arama sırasında yeniden kullanılan koleksiyonlar (her aramada çöp üretmemek için).
    private static readonly Dictionary<Vector2Int, bool> walkableCache = new Dictionary<Vector2Int, bool>();
    private static readonly Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
    private static readonly Dictionary<Vector2Int, float> costSoFar = new Dictionary<Vector2Int, float>();
    private static readonly MinHeap open = new MinHeap();

    /// <summary>start'tan goal'a yol bulur. Bulursa path dünyadaki ara noktalarla dolar ve true döner.</summary>
    public static bool FindPath(Vector2 start, Vector2 goal, float agentRadius, List<Vector2> path)
    {
        path.Clear();
        walkableCache.Clear();
        cameFrom.Clear();
        costSoFar.Clear();
        open.Clear();

        Vector2Int startCell = ToCell(start);
        Vector2Int goalCell = ToCell(goal);
        if (!IsWalkable(goalCell, agentRadius) && !TryFindNearbyWalkable(goalCell, agentRadius, out goalCell))
        {
            return false;
        }

        costSoFar[startCell] = 0f;
        open.Push(startCell, 0f);
        int expanded = 0;

        while (open.Count > 0 && expanded < MaxExpandedNodes)
        {
            Vector2Int current = open.Pop();
            if (current == goalCell)
            {
                BuildPath(startCell, goalCell, goal, path);
                return true;
            }
            expanded++;

            foreach (Vector2Int offset in Neighbours)
            {
                Vector2Int next = current + offset;
                if (!IsWalkable(next, agentRadius)) continue;

                bool diagonal = offset.x != 0 && offset.y != 0;
                // Köşeden çapraz geçme: iki yan kare de boş olmalı.
                if (diagonal && (!IsWalkable(new Vector2Int(current.x + offset.x, current.y), agentRadius) ||
                                 !IsWalkable(new Vector2Int(current.x, current.y + offset.y), agentRadius)))
                {
                    continue;
                }

                float newCost = costSoFar[current] + (diagonal ? 1.4142f : 1f);
                if (costSoFar.TryGetValue(next, out float oldCost) && newCost >= oldCost) continue;

                costSoFar[next] = newCost;
                cameFrom[next] = current;
                open.Push(next, newCost + Heuristic(next, goalCell));
            }
        }
        return false;
    }

    private static readonly List<Vector2> lengthPath = new List<Vector2>();

    /// <summary>Duvarları dolaşarak ölçülen yol uzunluğu; yol yoksa float.PositiveInfinity.</summary>
    public static float PathLength(Vector2 start, Vector2 goal, float agentRadius)
    {
        if (!FindPath(start, goal, agentRadius, lengthPath)) return float.PositiveInfinity;

        float length = 0f;
        Vector2 previous = start;
        foreach (Vector2 point in lengthPath)
        {
            length += Vector2.Distance(previous, point);
            previous = point;
        }
        return length;
    }

    /// <summary>İki nokta arasında, verilen yarıçaptaki bir ajan için duvar yoksa true.</summary>
    public static bool HasClearPath(Vector2 from, Vector2 to, float agentRadius)
    {
        Vector2 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 0.001f) return true;

        int count = Physics2D.CircleCast(from, agentRadius, delta, solidFilter, castResults, distance);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = castResults[i].collider;
            if (GameLayers.IsFurniture(hit)) continue; // dekor sesi boğmaz, yön seçimini bozmaz
            if (IsObstacle(hit)) return false;
        }
        return true;
    }

    public static Vector2Int ToCell(Vector2 position)
    {
        return new Vector2Int(Mathf.RoundToInt(position.x / CellSize), Mathf.RoundToInt(position.y / CellSize));
    }

    public static Vector2 CellCenter(Vector2Int cell) => new Vector2(cell.x * CellSize, cell.y * CellSize);

    private static bool IsWalkable(Vector2Int cell, float agentRadius)
    {
        if (walkableCache.TryGetValue(cell, out bool cached)) return cached;

        bool walkable = true;
        int count = Physics2D.OverlapCircle(CellCenter(cell), agentRadius, solidFilter, overlapResults);
        for (int i = 0; i < count; i++)
        {
            if (IsObstacle(overlapResults[i]))
            {
                walkable = false;
                break;
            }
        }
        walkableCache[cell] = walkable;
        return walkable;
    }

    // Duvar, kapı gibi hareket etmeyen collider'lar engeldir; oyuncu ve muhafızlar değildir.
    private static bool IsObstacle(Collider2D collider)
    {
        Rigidbody2D body = collider.attachedRigidbody;
        return body == null || body.bodyType != RigidbodyType2D.Dynamic;
    }

    private static bool TryFindNearbyWalkable(Vector2Int cell, float agentRadius, out Vector2Int result)
    {
        for (int radius = 1; radius <= 3; radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    Vector2Int candidate = new Vector2Int(cell.x + x, cell.y + y);
                    if (IsWalkable(candidate, agentRadius))
                    {
                        result = candidate;
                        return true;
                    }
                }
            }
        }
        result = cell;
        return false;
    }

    private static float Heuristic(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        return Mathf.Max(dx, dy) + 0.4142f * Mathf.Min(dx, dy);
    }

    private static void BuildPath(Vector2Int startCell, Vector2Int goalCell, Vector2 exactGoal, List<Vector2> path)
    {
        Vector2Int current = goalCell;
        while (current != startCell)
        {
            path.Add(CellCenter(current));
            current = cameFrom[current];
        }
        path.Reverse();

        // Son noktayı karenin ortası yerine hedefin tam konumu yap.
        if (path.Count > 0) path[path.Count - 1] = exactGoal;
        else path.Add(exactGoal);
    }

    /// <summary>A* için küçük ikili yığın (en düşük öncelikli kareyi hızlıca verir).</summary>
    private sealed class MinHeap
    {
        private readonly List<(Vector2Int cell, float priority)> items = new List<(Vector2Int, float)>();

        public int Count => items.Count;

        public void Clear() => items.Clear();

        public void Push(Vector2Int cell, float priority)
        {
            items.Add((cell, priority));
            int child = items.Count - 1;
            while (child > 0)
            {
                int parent = (child - 1) / 2;
                if (items[parent].priority <= items[child].priority) break;
                (items[parent], items[child]) = (items[child], items[parent]);
                child = parent;
            }
        }

        public Vector2Int Pop()
        {
            Vector2Int top = items[0].cell;
            int last = items.Count - 1;
            items[0] = items[last];
            items.RemoveAt(last);

            int parent = 0;
            while (true)
            {
                int left = parent * 2 + 1;
                if (left >= items.Count) break;
                int right = left + 1;
                int smallest = right < items.Count && items[right].priority < items[left].priority ? right : left;
                if (items[parent].priority <= items[smallest].priority) break;
                (items[parent], items[smallest]) = (items[smallest], items[parent]);
                parent = smallest;
            }
            return top;
        }
    }
}
