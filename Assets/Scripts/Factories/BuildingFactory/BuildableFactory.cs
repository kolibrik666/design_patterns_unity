using UnityEngine;

[CreateAssetMenu(fileName = "BuildableFactory", menuName = "Factories/BuildableFactory")]
public class BuildableFactory : ScriptableObject, IBuildingFactory
{
    public new GameObject CreateBuilding(Vector2Int position, BuildableRotation rotation, BuildableData buildableData)
    {
        if (buildableData.BuildablePrefab == null)
        {
            Debug.LogError("Building prefab is not assigned!");
            return null;
        }
        
        var buildingInstance = Instantiate(buildableData.BuildablePrefab.GameObject, 
            new Vector3(position.x * GridManager.Instance.CellSize, 0, position.y * GridManager.Instance.CellSize), 
            Quaternion.Euler(rotation.ToEulerAngles()));
        
        var building = buildingInstance.GetComponent<BuildableObject>();
        if (building != null)
        {
            building.BuildableData = buildableData;
            building.GridPosition = position;
            building.Rotation = rotation; 
        }
        
        return buildingInstance;
    }
}
