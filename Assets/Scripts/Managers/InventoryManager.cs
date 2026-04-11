using System;
using System.Collections.Generic;
using System.Linq;

using Persistence;
using UnityEngine;

public class InventoryManager : Singleton<InventoryManager>, IPreSave, IBind<InventoryData> 
{
    [field: SerializeField] public SerializableGuid Id { get; set; }
    [SerializeField] private GameData _gameData;
    
    private InventoryData _inventoryData = new();
    private Dictionary<ProductData, int> _inventory = new();
    
    public GameData GameData => _gameData;
    public InventoryData InventoryData => _inventoryData;
    public event Action<ProductData, int> OnInventoryChanged;
    
    // For future shelf placement feature
    public ProductData SelectedProduct { get; set; }
    
    public void AddProduct(ProductData product, int quantity = 1) 
    {
        if (product == null) {
            Debug.LogWarning("Attempted to add null product to inventory.");
            return;
        }

        if (quantity <= 0) {
            Debug.LogWarning($"Attempted to add invalid quantity ({quantity}) of {product.ProductName}.");
            return;
        }

        if (_inventory.ContainsKey(product)) 
        {
            _inventory[product] += quantity;
        } 
        else 
        {
            _inventory[product] = quantity;
        }

        Debug.Log($"Added {quantity} {product.ProductName} to inventory. Total: {_inventory[product]}");
        OnInventoryChanged?.Invoke(product, _inventory[product]);
    }
    
    public bool TryRemoveProduct(ProductData product, int quantity = 1) 
    {
        if (product == null) {
            Debug.LogWarning("Attempted to remove null product from inventory.");
            return false;
        }

        if (!_inventory.ContainsKey(product)) {
            Debug.LogWarning($"Product {product.ProductName} not found in inventory.");
            return false;
        }

        if (_inventory[product] < quantity) {
            Debug.LogWarning($"Insufficient quantity of {product.ProductName} in inventory. Have: {_inventory[product]}, Need: {quantity}");
            return false;
        }

        _inventory[product] -= quantity;

        if (_inventory[product] <= 0) 
        {
            _inventory.Remove(product);
            Debug.Log($"Removed all {product.ProductName} from inventory.");
            OnInventoryChanged?.Invoke(product, 0);
        } 
        else 
        {
            Debug.Log($"Removed {quantity} {product.ProductName} from inventory. Remaining: {_inventory[product]}");
            OnInventoryChanged?.Invoke(product, _inventory[product]);
        }

        return true;
    }
    
    public int GetProductQuantity(ProductData product) 
    {
        if (product == null) return 0;
        return _inventory.ContainsKey(product) ? _inventory[product] : 0;
    }
    
    public IReadOnlyDictionary<ProductData, int> GetAllProducts() 
    {
        return _inventory;
    }
    
    public bool HasProduct(ProductData product) 
    {
        return _inventory.ContainsKey(product) && _inventory[product] > 0;
    }
    
    public void Bind(InventoryData data) 
    {
        if (data == null) {
            Debug.LogWarning("InventoryData is null, initializing with empty inventory.");
            _inventoryData = new InventoryData { Id = Id };
            return;
        }

        _inventoryData = data;
        _inventory.Clear();

        if (data.ProductNames.Count != data.Quantities.Count) {
            Debug.LogError($"InventoryData corruption: ProductNames count ({data.ProductNames.Count}) != Quantities count ({data.Quantities.Count})");
            return;
        }

        for (int i = 0; i < data.ProductNames.Count; i++) {
            var productName = data.ProductNames[i];
            var quantity = data.Quantities[i];

            var product = _gameData.ProductsData.FirstOrDefault(p => p.ProductName == productName);
            if (product != null && quantity > 0) {
                _inventory[product] = quantity;
            } else if (product == null) {
                Debug.LogWarning($"Product '{productName}' not found in GameData. Skipping.");
            }
        }

        Debug.Log($"Inventory loaded with {_inventory.Count} product types.");
    }
    
    public void PreSaveData() 
    {
        _inventoryData.ProductNames.Clear();
        _inventoryData.Quantities.Clear();

        foreach (var kvp in _inventory) {
            if (kvp.Key != null && kvp.Value > 0) {
                _inventoryData.ProductNames.Add(kvp.Key.ProductName);
                _inventoryData.Quantities.Add(kvp.Value);
            }
        }

        Debug.Log($"Inventory saved with {_inventoryData.ProductNames.Count} product types.");
    }
}
