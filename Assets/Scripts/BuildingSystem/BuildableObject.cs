using UnityEngine;
using System.Collections.Generic;

public abstract class BuildableObject : MonoBehaviour, IBuildable, IInteractable
{
    [field: SerializeField] public SerializableGuid Id { get; set; }
    
    [SerializeField] protected Vector2Int _gridSize = Vector2Int.one;
    private Vector2Int _gridPosition;
    private BuildableRotation _rotation = BuildableRotation.North;

    public Vector2Int GridSize => _rotation.RotateSize(_gridSize);
    public Vector2Int OriginalGridSize => _gridSize;
    public Vector2Int GridPosition 
    { 
        get => _gridPosition; 
        set => _gridPosition = value; 
    }
    public BuildableRotation Rotation 
    { 
        get => _rotation; 
        set 
        {
            _rotation = value;
            transform.rotation = Quaternion.Euler(_rotation.ToEulerAngles());
        }
    }
    public BuildableData BuildableData { get; set; }
    public GameObject GameObject => gameObject;
    public virtual bool CanRotate() => BuildableData.CanRotate;
    
    public virtual List<Vector2Int> GetOccupiedCells()
    {
        List<Vector2Int> cells = new List<Vector2Int>();
        Vector2Int pivotOffset = _rotation.GetPivotPositionOffset(_gridSize);
    
        for (int x = 0; x < _gridSize.x; x++)
        {
            for (int y = 0; y < _gridSize.y; y++)
            {
                Vector2Int localOffset = new Vector2Int(x, y);
                Vector2Int rotatedOffset = _rotation.RotateOffset(localOffset, _gridSize);
            
                Vector2Int finalPosition = _gridPosition + rotatedOffset - pivotOffset;
                cells.Add(finalPosition);
            }
        }

        return cells;
    }

    public virtual void Setup() { }

    public virtual void OnPlaced()
    {
        if (BuildableData) Id = SerializableGuid.NewGuid();
        BuildManager.Instance.RegisterBuildableObject(this);
    }

    public virtual void OnRemoved()
    {
        BuildManager.Instance.UnregisterBuildableObject(this);
    }

    public virtual void OnInteract() { }

    public virtual void OnHold() { }

    public virtual void OnFocus() { }

    public virtual void OnLoseFocus() { }

    protected virtual Vector2Int GetForwardOffset() 
    {
        return Rotation switch
        {
            BuildableRotation.North => new Vector2Int(0, _gridSize.y),
            BuildableRotation.East => new Vector2Int(_gridSize.x, 0),
            BuildableRotation.South => new Vector2Int(0, -_gridSize.y),
            BuildableRotation.West => new Vector2Int(-_gridSize.x, 0),
            _ => Vector2Int.zero
        };
    }
}
