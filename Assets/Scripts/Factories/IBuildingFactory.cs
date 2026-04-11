using UnityEngine;

public interface IBuildingFactory
{
    GameObject CreateBuilding(Vector2Int position, BuildableRotation rotation, BuildableData buildableData);
}

