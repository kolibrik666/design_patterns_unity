using System;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
#endif
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class GridManager : PersistentSingleton<GridManager>
{
    [SerializeField] private Vector2Int _gridSize = new Vector2Int(100, 100);
    [SerializeField] private float _cellSize = 0.5f;
    [SerializeField] private LayerMask _groundLayer = 1;
    [SerializeField] private Material _gridPreviewMaterial;
    [SerializeField] private NavMeshSurface _navMeshSurface;
    [SerializeField] private bool _forcePhysicsCollidersForRuntimeRebake = true;
    [SerializeField] private List<Vector2Int> _blockedCells = new();

    private readonly Dictionary<Vector2Int, GridCell> _cells = new();
    private readonly HashSet<Vector2Int> _blockedCellSet = new();
    private bool _showGrid = false;
    private bool _hasWarnedMissingNavMeshSurface;
    private bool _hasWarnedGeometryFallback;

    public float CellSize => _cellSize;
    public Vector2Int GridSize => _gridSize;
    public IReadOnlyList<Vector2Int> BlockedCells => _blockedCells;

    public event Action<IBuildable> OnObjectPlaced;
    public event Action<IBuildable> OnObjectRemoved;

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

    private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnValidate() => RebuildBlockedCellsCache();

    private void OnSceneLoaded(Scene arg0, LoadSceneMode arg1)
    {
        InitializeGrid();
        ResolveNavMeshSurface();
    }

    public void EnsureGridInitialized()
    {
        if (_cells.Count == 0)
        {
            InitializeGrid();
        }

        ResolveNavMeshSurface();
    }

    private void InitializeGrid()
    {
        _cells.Clear();

        for (int x = 0; x < _gridSize.x; x++)
        {
            for (int y = 0; y < _gridSize.y; y++)
            {
                Vector2Int position = new Vector2Int(x, y);
                _cells[position] = new GridCell(position);
            }
        }

        RebuildBlockedCellsCache();
    }

    public Vector3 GridToWorldPosition(Vector2Int gridPos)
    {
        return new Vector3(gridPos.x * _cellSize, 0, gridPos.y * _cellSize);
    }

    public Vector2Int WorldToGridPosition(Vector3 worldPos)
    {
        int x = Mathf.FloorToInt(worldPos.x / _cellSize);
        int z = Mathf.FloorToInt(worldPos.z / _cellSize);
        return new Vector2Int(x, z);
    }

    public bool IsValidGridPosition(Vector2Int position)
    {
        return position.x >= 0 && position.x < _gridSize.x &&
               position.y >= 0 && position.y < _gridSize.y;
    }

    public bool CanPlaceObject(IBuildable buildable, Vector2Int position, BuildableRotation rotation)
    {
        BuildableRotation originalRotation = buildable.Rotation;
        buildable.Rotation = rotation;

        List<Vector2Int> requiredCells = GetRequiredCells(buildable, position);

        buildable.Rotation = originalRotation;

        foreach (Vector2Int cellPos in requiredCells)
        {
            if (!IsValidGridPosition(cellPos) || !_cells.ContainsKey(cellPos) || _cells[cellPos].IsOccupied || IsCellBlocked(cellPos))
            {
                return false;
            }
        }

        return true;
    }

    public bool IsCellBlocked(Vector2Int position) => _blockedCellSet.Contains(position);

    public bool SetCellBlocked(Vector2Int position, bool isBlocked)
    {
        if (!IsValidGridPosition(position))
        {
            return false;
        }

        if (isBlocked)
        {
            if (!_blockedCellSet.Add(position))
            {
                return false;
            }

            _blockedCells.Add(position);
            return true;
        }

        if (!_blockedCellSet.Remove(position))
        {
            return false;
        }

        _blockedCells.Remove(position);
        return true;
    }

    public void ClearBlockedCells()
    {
        _blockedCells.Clear();
        _blockedCellSet.Clear();
    }

    private List<Vector2Int> GetRequiredCells(IBuildable buildable, Vector2Int position)
    {
        List<Vector2Int> cells = new List<Vector2Int>();
        Vector2Int originalSize = GetOriginalSize(buildable);

        Vector2Int pivotOffset = buildable.Rotation.GetPivotPositionOffset(originalSize);

        for (int x = 0; x < originalSize.x; x++)
        {
            for (int y = 0; y < originalSize.y; y++)
            {
                Vector2Int localOffset = new Vector2Int(x, y);
                Vector2Int rotatedOffset = buildable.Rotation.RotateOffset(localOffset, originalSize);

                Vector2Int finalPosition = position + rotatedOffset - pivotOffset;
                cells.Add(finalPosition);
            }
        }

        return cells;
    }

    private Vector2Int GetOriginalSize(IBuildable buildable)
    {
        if (buildable is BuildableObject buildableObj)
        {
            return buildableObj.OriginalGridSize;
        }

        return buildable.Rotation is BuildableRotation.North or BuildableRotation.South
            ? buildable.GridSize
            : new Vector2Int(buildable.GridSize.y, buildable.GridSize.x);
    }

    public bool PlaceObject(IBuildable buildable, Vector2Int position, BuildableRotation rotation, bool rebuildNavMesh = false)
    {
        if (!CanPlaceObject(buildable, position, rotation))
        {
            return false;
        }

        buildable.GridPosition = position;
        buildable.Rotation = rotation;

        List<Vector2Int> occupiedCells = GetRequiredCells(buildable, position);

        foreach (Vector2Int cellPos in occupiedCells)
        {
            _cells[cellPos].SetOccupied(buildable);
        }

        buildable.GameObject.transform.position = GridToWorldPosition(position);
        buildable.OnPlaced();
        OnObjectPlaced?.Invoke(buildable);

        if (rebuildNavMesh)
        {
            RebuildNavMeshSurface();
        }

        return true;
    }

    public void RemoveObject(IBuildable buildable)
    {
        if (buildable == null)
        {
            Debug.LogWarning("Attempted to remove a null buildable object.");
            return;
        }

        buildable.OnRemoved();
        OnObjectRemoved?.Invoke(buildable);

        List<Vector2Int> occupiedCells = buildable.GetOccupiedCells();

        foreach (Vector2Int cellPos in occupiedCells)
        {
            if (_cells.ContainsKey(cellPos))
            {
                _cells[cellPos].SetEmpty();
            }
        }

        if (buildable.GameObject)
        {
            Destroy(buildable.GameObject);
        }
    }

    public IBuildable GetObjectAtPosition(Vector2Int position)
    {
        if (_cells.ContainsKey(position))
        {
            return _cells[position].OccupyingObject;
        }

        return null;
    }

    public void ToggleGridVisibility()
    {
        _showGrid = !_showGrid;
    }

    public void RebuildNavMesh()
    {
        RebuildNavMeshSurface();
    }

    private void ResolveNavMeshSurface()
    {
        if (_navMeshSurface == null)
        {
            _navMeshSurface = FindFirstObjectByType<NavMeshSurface>();
        }
    }

    private void RebuildNavMeshSurface()
    {
        ResolveNavMeshSurface();

        if (_navMeshSurface == null)
        {
            if (!_hasWarnedMissingNavMeshSurface)
            {
                Debug.LogWarning("GridManager: NavMeshSurface is missing. Assign it in inspector to auto rebake on placement.");
                _hasWarnedMissingNavMeshSurface = true;
            }

            return;
        }

        _hasWarnedMissingNavMeshSurface = false;

        NavMeshCollectGeometry originalGeometry = _navMeshSurface.useGeometry;
        bool changedGeometry = false;

        if (_forcePhysicsCollidersForRuntimeRebake && originalGeometry == NavMeshCollectGeometry.RenderMeshes)
        {
            _navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            changedGeometry = true;

            if (!_hasWarnedGeometryFallback)
            {
                Debug.Log("GridManager: Runtime NavMesh rebake switched to Physics Colliders to avoid non-readable mesh issues.");
                _hasWarnedGeometryFallback = true;
            }
        }

        try
        {
            _navMeshSurface.BuildNavMesh();
        }
        finally
        {
            if (changedGeometry)
            {
                _navMeshSurface.useGeometry = originalGeometry;
            }
        }
    }

    private void RebuildBlockedCellsCache()
    {
        _blockedCellSet.Clear();

        if (_blockedCells == null)
        {
            _blockedCells = new List<Vector2Int>();
            return;
        }

        for (int i = _blockedCells.Count - 1; i >= 0; i--)
        {
            Vector2Int cellPosition = _blockedCells[i];

            if (!IsValidGridPosition(cellPosition) || !_blockedCellSet.Add(cellPosition))
            {
                _blockedCells.RemoveAt(i);
            }
        }
    }

    private void OnDrawGizmos()
    {
        // if (!_showGrid) return;

        Gizmos.color = Color.white;

        for (int x = 0; x <= _gridSize.x; x++)
        {
            Vector3 start = new Vector3(x * _cellSize, 0, 0);
            Vector3 end = new Vector3(x * _cellSize, 0, _gridSize.y * _cellSize);
            Gizmos.DrawLine(start, end);
        }

        for (int y = 0; y <= _gridSize.y; y++)
        {
            Vector3 start = new Vector3(0, 0, y * _cellSize);
            Vector3 end = new Vector3(_gridSize.x * _cellSize, 0, y * _cellSize);
            Gizmos.DrawLine(start, end);
        }

        if (_blockedCells != null)
        {
            Gizmos.color = new Color(0.15f, 0.15f, 0.15f, 1f);

            foreach (Vector2Int blockedCell in _blockedCells)
            {
                if (!IsValidGridPosition(blockedCell))
                {
                    continue;
                }

                Vector3 blockedWorldPos = GridToWorldPosition(blockedCell);
                Vector3 blockedCenter = blockedWorldPos + new Vector3(_cellSize * 0.5f, 0.025f, _cellSize * 0.5f);
                Gizmos.DrawCube(blockedCenter, new Vector3(_cellSize * 0.8f, 0.05f, _cellSize * 0.8f));
            }
        }

        if (_cells.Count > 0)
        {
            Gizmos.color = Color.red;

            foreach (GridCell cell in _cells.Values)
            {
                if (cell.IsOccupied)
                {
                    Vector3 cellWorldPos = GridToWorldPosition(cell.Position);
                    Vector3 cellCenter = cellWorldPos + new Vector3(_cellSize * 0.5f, 0, _cellSize * 0.5f);
                    Gizmos.DrawCube(cellCenter, new Vector3(_cellSize * 0.8f, 0.05f, _cellSize * 0.8f));

#if UNITY_EDITOR
                    Handles.color = Color.white;
                    GUIStyle style = new GUIStyle
                    {
                        fontSize = 10
                    };
                    style.normal.textColor = Color.yellow;

                    Handles.Label(cellCenter + Vector3.up * 0.05f, $"({cell.Position.x},{cell.Position.y})", style);
#endif
                }
            }
        }
    }
}
