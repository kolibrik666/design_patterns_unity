using Sirenix.OdinInspector;
using UnityEngine;

[CreateAssetMenu(fileName = "BuildableData", menuName = "Data/BuildableData")]
public class BuildableData : ItemData, IBuildingFactory
{
    [Space(10)]
    [Header("IReferences")]
    [SerializeField] private IBuildingFactory _buildingFactory;
    [SerializeField] private IBuildable _buildablePrefab;
    
    [Space(10)]
    [SerializeField] private bool _canRotate;
    [SerializeField] private int _maxUpgradeLevel;
    
    [Space (10)]
    [Header("Special Properties")]
    [SerializeField] bool _isShopBuildable;
    [SerializeField] bool _isAutomatizationBuildable;
    [Space (10)]

    [ShowIf("_isAutomatizationBuildable")]
    [SerializeField] private float _baseMiningSpeed;
    
    [ShowIf("_isAutomatizationBuildable")]
    [SerializeField] private float _miningSpeedMultiplier = 1f;
    
    [Space (10)]
    [ShowIf("_isShopBuildable")]
    [SerializeField] private int _maxItems;
    
    public bool CanRotate => _canRotate;
    public IBuildable BuildablePrefab => _buildablePrefab;
    public IBuildingFactory BuildingFactory => _buildingFactory;
    public float BaseMiningSpeed => _baseMiningSpeed;
    
    public GameObject CreateBuilding(Vector2Int position, BuildableRotation rotation, BuildableData buildableData)
    {
        if (_buildingFactory == null)
        {
            Debug.LogError("No factory assigned for creating buildings!");
            return null;
        }
        
        return _buildingFactory.CreateBuilding(position, rotation, buildableData);
    }
    
}
