using UnityEngine;
using System.Collections.Generic;

public interface IBuildable
{
    SerializableGuid Id { get; set; }
    Vector2Int GridSize { get; }
    Vector2Int GridPosition { get; set; }
    BuildableRotation Rotation { get; set; }
    GameObject GameObject { get; }
    List<Vector2Int> GetOccupiedCells();
    BuildableData BuildableData { get; set; }
    void OnPlaced();
    void OnRemoved();
    void Setup();
    bool CanRotate();
}