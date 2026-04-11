using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuildingsFactory", menuName = "Factories/BuildingsFactory")]
public class BuildingsFactory : ScriptableObject
{
    [SerializeField] private List<BuildableData> _factoryMappings;

    public IBuildingFactory GetFactory(BuildableData buildingData)
    {
        foreach (var mapping in _factoryMappings)
        {
            if (mapping.Id == buildingData.Id && mapping.BuildingFactory is { } factory)
            {
                return factory;
            }
        }
    
        Debug.LogError($"No factory found for building : {buildingData.name}");
        return null;
    }

    public GameObject CreateBuilding(BuildableData buildingData, Vector2Int position, BuildableRotation rotation)
    {
        var factory = GetFactory(buildingData);
        return factory?.CreateBuilding(position, rotation, buildingData);
    }

}
