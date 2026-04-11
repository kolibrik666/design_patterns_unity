using System.Collections.Generic;

using UnityEngine;

[CreateAssetMenu(fileName = "MachineData", menuName = "Data/MachineData")]
public class MachineData : ScriptableObject {
    [Header("Production")]
    [SerializeField] private ProductData _outputProduct;
    [SerializeField] private List<ProductData> _inputProducts = new();
    [SerializeField] private float _productionTime = 3f;
    [SerializeField] private int _maxQueueSize = 2;

    public ProductData OutputProduct => _outputProduct;
    public IReadOnlyList<ProductData> InputProducts => _inputProducts;
    public float ProductionTime => _productionTime;
    public int MaxQueueSize => _maxQueueSize;
    public bool RequiresInput => _inputProducts != null && _inputProducts.Count > 0;
}
