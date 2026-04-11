using UnityEngine;
using Flyweight;

public class PlaceProductOnShelfCommand : ICommand {
    private readonly IProductContainerNode _productContainer;
    private readonly ProductData _productData;
    private readonly int _quantity;
    private SerializableGuid _targetLeafId;
    private readonly InventoryManager _inventoryManager;

    public bool IsUndoable => true;

    public PlaceProductOnShelfCommand(IProductContainerNode productContainer, ProductData productData, int quantity) {
        _productContainer = productContainer;
        _productData = productData;
        _quantity = quantity;
        _targetLeafId = SerializableGuid.Empty;
        _inventoryManager = InventoryManager.Instance;
    }

    public void Execute() {
        // Remove from inventory
        if (_inventoryManager.TryRemoveProduct(_productData, _quantity)) {
            // Add through composite root and keep target leaf for deterministic undo
            if (_productContainer.TryAddProduct(_productData, _quantity, out _targetLeafId)) {
                // Keep selected product so player can place multiple items without re-selecting
                Debug.Log($"Placed {_quantity} {_productData.ProductName}");
            } else {
                // If shelf placement failed, return to inventory
                _inventoryManager.AddProduct(_productData, _quantity);
                Debug.LogError("Failed to place product in container");
            }
        } else {
            Debug.LogWarning($"Failed to remove {_productData.ProductName} from inventory");
        }
    }

    public void Undo() {
        if (_targetLeafId == SerializableGuid.Empty) {
            Debug.LogError("Failed to undo product placement - missing placement leaf id");
            return;
        }

        if (_productContainer.TryRemoveProduct(_productData, _quantity, _targetLeafId)) {
            _inventoryManager.AddProduct(_productData, _quantity);
            Debug.Log($"Undid placement of {_quantity} {_productData.ProductName}");
        } else {
            Debug.LogError("Failed to undo product placement - section state mismatch");
        }
    }
}
