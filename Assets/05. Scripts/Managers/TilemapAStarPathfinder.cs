using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TilemapAStarPathfinder : MonoBehaviour
{
    private class PathNode
    {
        public Vector3Int Position;
        public PathNode Parent;
        public float G;
        public float H;
        public float F => G + H;

        /// <summary>
        /// 비용과 부모 링크를 가진 A* 노드를 생성한다.
        /// </summary>
        public PathNode(Vector3Int position, PathNode parent, float g, float h)
        {
            Position = position;
            Parent = parent;
            G = g;
            H = h;
        }
    }

    private readonly struct SnapSearchNode
    {
        public readonly Vector3Int Cell;
        public readonly int Depth;

        public SnapSearchNode(Vector3Int cell, int depth)
        {
            Cell = cell;
            Depth = depth;
        }
    }

    [SerializeField] private Tilemap _wallTilemap;
    [SerializeField] private bool _allowDiagonal = true;
    [SerializeField] private bool _cutCorners = false;
    [SerializeField] private int _maxIterations = 20000;
    [SerializeField] private int _maxSnapDistance = 30;

    private static readonly Vector3Int[] CardinalDirections =
    {
        new Vector3Int(1, 0, 0),
        new Vector3Int(-1, 0, 0),
        new Vector3Int(0, 1, 0),
        new Vector3Int(0, -1, 0),
    };

    private static readonly Vector3Int[] DiagonalDirections =
    {
        new Vector3Int(1, 1, 0),
        new Vector3Int(1, -1, 0),
        new Vector3Int(-1, 1, 0),
        new Vector3Int(-1, -1, 0),
    };

    public Tilemap WallTilemap => _wallTilemap;

    /// <summary>
    /// 벽 타일맵에 붙은 TilemapCollider2D를 가져오고, 존재 여부를 반환한다.
    /// </summary>
    public bool TryGetWallCollider(out TilemapCollider2D collider)
    {
        collider = _wallTilemap != null ? _wallTilemap.GetComponent<TilemapCollider2D>() : null;
        return collider != null;
    }

    /// <summary>
    /// 월드 좌표가 벽이면 주변에서 가장 가까운 이동 가능 셀을 찾아 스냅한다.
    /// 이동 가능하면 원래 좌표를 유지하고, 스냅된 경우만 wasSnapped를 true로 설정한다.
    /// </summary>
    public bool TryGetNearestWalkableWorld(Vector3 worldPosition, out Vector3 snappedWorld, out bool wasSnapped)
    {
        snappedWorld = worldPosition;
        wasSnapped = false;

        if (_wallTilemap == null)
            return false;

        Vector3Int start = _wallTilemap.WorldToCell(worldPosition);
        start.z = 0;

        if (IsWalkable(start))
            return true;

        int maxDepth = Mathf.Max(0, _maxSnapDistance);
        if (maxDepth == 0)
            return false;

        BoundsInt bounds = _wallTilemap.cellBounds;
        var visited = new HashSet<Vector3Int>();
        var queue = new Queue<SnapSearchNode>();

        visited.Add(start);
        queue.Enqueue(new SnapSearchNode(start, 0));

        while (queue.Count > 0)
        {
            SnapSearchNode node = queue.Dequeue();
            if (node.Depth >= maxDepth)
                continue;

            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                if (TryEnqueueSnapNeighbor(node, CardinalDirections[i], bounds, visited, queue, out snappedWorld))
                {
                    wasSnapped = true;
                    return true;
                }
            }

            if (_allowDiagonal)
            {
                for (int i = 0; i < DiagonalDirections.Length; i++)
                {
                    if (TryEnqueueSnapNeighbor(node, DiagonalDirections[i], bounds, visited, queue, out snappedWorld))
                    {
                        wasSnapped = true;
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// 월드 좌표의 시작/목표를 셀로 변환해 A*로 최단 경로를 찾는다.
    /// 시작/목표가 막혀 있거나 탐색 실패 시 false를 반환한다.
    /// 성공하면 셀 중심의 월드 좌표 리스트를 worldPath에 채운다.
    /// </summary>
    public bool TryFindPath(Vector3 worldStart, Vector3 worldGoal, List<Vector3> worldPath)
    {
        if (worldPath == null)
        {
            Debug.LogError("TilemapAStarPathfinder.TryFindPath requires a non-null path list.");
            return false;
        }

        worldPath.Clear();

        if (_wallTilemap == null)
        {
            Debug.LogError("TilemapAStarPathfinder requires a wall tilemap reference.");
            return false;
        }

        Vector3Int start = _wallTilemap.WorldToCell(worldStart);
        Vector3Int goal = _wallTilemap.WorldToCell(worldGoal);
        start.z = 0;
        goal.z = 0;

        if (!IsWalkable(start) || !IsWalkable(goal))
            return false;

        if (start == goal)
        {
            worldPath.Add(_wallTilemap.GetCellCenterWorld(start));
            return true;
        }

        BoundsInt bounds = _wallTilemap.cellBounds;
        var openList = new List<PathNode>(128);
        var openLookup = new Dictionary<Vector3Int, PathNode>(128);
        var closed = new HashSet<Vector3Int>();

        PathNode startNode = new PathNode(start, null, 0f, Heuristic(start, goal));
        openList.Add(startNode);
        openLookup.Add(start, startNode);

        int iterations = 0;
        while (openList.Count > 0 && iterations < _maxIterations)
        {
            iterations++;
            PathNode current = GetLowestF(openList);

            if (current.Position == goal)
            {
                BuildWorldPath(current, worldPath);
                return true;
            }

            openList.Remove(current);
            openLookup.Remove(current.Position);
            closed.Add(current.Position);

            for (int i = 0; i < CardinalDirections.Length; i++)
                TryAddNeighbor(current, CardinalDirections[i], goal, bounds, openList, openLookup, closed);

            if (_allowDiagonal)
            {
                for (int i = 0; i < DiagonalDirections.Length; i++)
                    TryAddNeighbor(current, DiagonalDirections[i], goal, bounds, openList, openLookup, closed);
            }
        }

        return false;
    }

    /// <summary>
    /// 이웃 셀의 유효성/통과 가능 여부를 검사하고, 비용을 갱신하거나 새 노드를 추가한다.
    /// 대각선 이동 시 코너 컷이 허용되지 않으면 인접 카드inals도 검사한다.
    /// </summary>
    private void TryAddNeighbor(
        PathNode current,
        Vector3Int offset,
        Vector3Int goal,
        BoundsInt bounds,
        List<PathNode> openList,
        Dictionary<Vector3Int, PathNode> openLookup,
        HashSet<Vector3Int> closed)
    {
        Vector3Int neighbor = current.Position + offset;

        if (!bounds.Contains(neighbor))
            return;

        if (!IsWalkable(neighbor))
            return;

        bool isDiagonal = offset.x != 0 && offset.y != 0;
        if (isDiagonal && !_cutCorners && !IsDiagonalPassable(current.Position, neighbor))
            return;

        if (closed.Contains(neighbor))
            return;

        float stepCost = isDiagonal ? 1.4142135f : 1f;
        float tentativeG = current.G + stepCost;

        if (openLookup.TryGetValue(neighbor, out PathNode existing))
        {
            if (tentativeG < existing.G)
            {
                existing.G = tentativeG;
                existing.Parent = current;
                existing.H = Heuristic(neighbor, goal);
            }
            return;
        }

        PathNode node = new PathNode(neighbor, current, tentativeG, Heuristic(neighbor, goal));
        openList.Add(node);
        openLookup.Add(neighbor, node);
    }

    /// <summary>
    /// 대각선 이동이 코너를 통과하지 않도록, 인접한 두 카드inals이 모두 비어 있는지 확인한다.
    /// </summary>
    private bool IsDiagonalPassable(Vector3Int from, Vector3Int to)
    {
        Vector3Int delta = to - from;
        Vector3Int stepX = new Vector3Int(delta.x, 0, 0);
        Vector3Int stepY = new Vector3Int(0, delta.y, 0);

        return IsWalkable(from + stepX) && IsWalkable(from + stepY);
    }

    /// <summary>
    /// 셀이 타일맵 경계 안이며 벽 타일이 없는지 판단한다.
    /// </summary>
    private bool IsWalkable(Vector3Int cell)
    {
        if (_wallTilemap == null)
            return false;

        if (!_wallTilemap.cellBounds.Contains(cell))
            return false;

        return !_wallTilemap.HasTile(cell);
    }

    /// <summary>
    /// 스냅 탐색에서 이웃 셀을 검사하고, 이동 가능 셀이면 즉시 반환한다.
    /// </summary>
    private bool TryEnqueueSnapNeighbor(
        SnapSearchNode current,
        Vector3Int offset,
        BoundsInt bounds,
        HashSet<Vector3Int> visited,
        Queue<SnapSearchNode> queue,
        out Vector3 snappedWorld)
    {
        snappedWorld = Vector3.zero;

        Vector3Int neighbor = current.Cell + offset;
        if (!bounds.Contains(neighbor))
            return false;

        if (!visited.Add(neighbor))
            return false;

        if (IsWalkable(neighbor))
        {
            snappedWorld = _wallTilemap.GetCellCenterWorld(neighbor);
            return true;
        }

        queue.Enqueue(new SnapSearchNode(neighbor, current.Depth + 1));
        return false;
    }

    /// <summary>
    /// 대각선 허용 여부에 따라 Manhattan 또는 Diagonal 거리로 휴리스틱을 계산한다.
    /// </summary>
    private float Heuristic(Vector3Int a, Vector3Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);

        if (!_allowDiagonal)
            return dx + dy;

        int min = Mathf.Min(dx, dy);
        int max = Mathf.Max(dx, dy);
        return (max - min) + 1.4142135f * min;
    }

    /// <summary>
    /// 오픈 리스트에서 F 비용이 가장 낮은 노드를 선택한다(동률이면 H가 낮은 쪽).
    /// </summary>
    private PathNode GetLowestF(List<PathNode> nodes)
    {
        PathNode best = nodes[0];
        float bestF = best.F;

        for (int i = 1; i < nodes.Count; i++)
        {
            PathNode node = nodes[i];
            float f = node.F;
            if (f < bestF || (Mathf.Approximately(f, bestF) && node.H < best.H))
            {
                best = node;
                bestF = f;
            }
        }

        return best;
    }

    /// <summary>
    /// 부모 포인터를 따라가며 역순 경로를 구성한 뒤, 시작→목표 순으로 뒤집는다.
    /// </summary>
    private void BuildWorldPath(PathNode endNode, List<Vector3> worldPath)
    {
        worldPath.Clear();

        PathNode current = endNode;
        while (current != null)
        {
            worldPath.Add(_wallTilemap.GetCellCenterWorld(current.Position));
            current = current.Parent;
        }

        worldPath.Reverse();
    }
}
