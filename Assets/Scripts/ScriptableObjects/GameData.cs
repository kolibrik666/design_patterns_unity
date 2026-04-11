using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GameData", menuName = "Data/GameData")]
public class GameData : ScriptableObject
{
    [Header("Data's")]
    [SerializeField] private UIData _uiData;
    
    [Space(10)]
    [Header("Interaction Data")]
    [SerializeField] private float _buildableRaycastRange = 5f;
    [SerializeField] private float _interactionRaycastRange = 2f;
    [SerializeField] private Vector3 _interactionRayPoint;
    [SerializeField] private LayerMask _interactionLayer;
    [SerializeField] private LayerMask _interactionHoldingLayer;
    
    [Header("Factories & Lists")]
    [Space(20)]
    [SerializeField] private BuildingsFactory _buildingsFactory;
    [SerializeField] private List<BuildableData> _buildablesData;
    [SerializeField] private List<ProductData> _productsData;
    
    public UIData UIData => _uiData;
    public BuildingsFactory BuildingsFactory => _buildingsFactory;
    public List<BuildableData> BuildablesData => _buildablesData;
    public List<ProductData> ProductsData => _productsData; //nacitanie vsetkych do UI aby si hrac kupil
    public float BuildableRaycastRange => _buildableRaycastRange;
    public float InteractionRaycastRange => _interactionRaycastRange;

    public Vector3 InteractionRayPoint => _interactionRayPoint;
    public LayerMask InteractionLayer => _interactionLayer;
    public LayerMask InteractionHoldingLayer => _interactionHoldingLayer;
}

