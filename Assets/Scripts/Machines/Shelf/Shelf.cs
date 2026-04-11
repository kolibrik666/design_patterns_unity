using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.InputSystem;

public class Shelf : BuildableObject, IProductContainerNode
{
    [SerializeField] private ShelfSection[] _sections;
    [SerializeField] private ProductData[] _products;
    [SerializeField] private AudioClip _placementSound;
    private readonly List<IProductContainerNode> _children = new();

    public ShelfSection[] Sections => _sections;
    public IReadOnlyList<IProductContainerNode> Children => _children;

    private void Initialize()
    {
        _children.Clear();
        for (int i = 0; i < _sections.Length; i++)
        {
            _sections[i].SetSectionIndex(i);
            _sections[i].Id = SerializableGuid.NewGuid();
            AddChild(_sections[i]);
        }
    }

    private void OnDestroy()
    {
        if (!BuildManager.HasInstance)
        {
            return;
        }

        if (!BuildManager.Instance.IsBuildableRegistered(this))
        {
            return;
        }

        BuildManager.Instance.UnregisterBuildableObject(this);

        if (_sections == null)
        {
            return;
        }

        foreach (ShelfSection section in _sections)
        {
            if (section?.ProductType == null)
            {
                continue;
            }

            BuildManager.Instance.UnregisterProduct(section.ProductType);
        }
    }

    public override void OnPlaced()
    {
        base.OnPlaced();
        Debug.Log($"Shelf shelf placed at {GridPosition}");
        Initialize();
    }

    public override void OnRemoved()
    {
        base.OnRemoved();
        foreach (ShelfSection section in _sections)
        {
            BuildManager.Instance.UnregisterProduct(section.ProductType);
            section.ClearSection();
        }
    }

    public override void OnInteract()
    {
        base.OnInteract();

        if (InventoryManager.Instance == null || InventoryManager.Instance.SelectedProduct == null)
        {
            Debug.Log("No product selected from inventory.");
            return;
        }

        ProductData selectedProduct = InventoryManager.Instance.SelectedProduct;

        if (!InventoryManager.Instance.HasProduct(selectedProduct))
        {
            Debug.LogWarning($"No {selectedProduct.ProductName} in inventory.");
            return;
        }

        if (!CanAddProduct(selectedProduct, 1))
        {
            Debug.LogWarning($"Shelf is full. Cannot place {selectedProduct.ProductName}.");
            return;
        }

        var placeCommand = new PlaceProductOnShelfCommand(this, selectedProduct, 1);
        CommandManager.Instance.ExecuteCommand(placeCommand);

        if (_placementSound != null)
        {
            AudioSource.PlayClipAtPoint(_placementSound, transform.position);
        }
    }

    public override void OnFocus()
    {
        base.OnFocus();
    }

    public ShelfSection GetSection(int index)
    {
        if (index >= 0 && index < _sections.Length)
        {
            return _sections[index];
        }

        return null;
    }

    public int FindAvailableSection(ProductData productData)
    {
        for (int i = 0; i < _sections.Length; i++)
        {
            if (_sections[i].CanAddProduct(productData, 1))
            {
                return i;
            }
        }

        return -1;
    }

    public bool TryAddProduct(ProductData productData, int quantity)
    {
        return TryAddProduct(productData, quantity, out _);
    }

    public bool CanGetProduct(ProductData productData)
    {
        return CountProduct(productData) > 0;
    }

    public bool TryRemoveProduct(ProductData productData)
    {
        return TryRemoveProduct(productData, 1);
    }

    public bool CanAddProduct(ProductData productData, int quantity)
    {
        if (productData == null || quantity <= 0)
        {
            return false;
        }

        return _children.Any(child => child.CanAddProduct(productData, quantity));
    }

    public bool TryAddProduct(ProductData productData, int quantity, out SerializableGuid targetLeafId)
    {
        targetLeafId = SerializableGuid.Empty;
        if (productData == null || quantity <= 0)
        {
            return false;
        }

        foreach (IProductContainerNode child in _children)
        {
            if (!child.CanAddProduct(productData, quantity))
            {
                continue;
            }

            if (!child.TryAddProduct(productData, quantity, out targetLeafId))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    public bool CanRemoveProduct(ProductData productData, int quantity)
    {
        if (productData == null || quantity <= 0)
        {
            return false;
        }

        return CountProduct(productData) >= quantity;
    }

    public bool TryRemoveProduct(ProductData productData, int quantity, SerializableGuid preferredLeafId = default)
    {
        if (!CanRemoveProduct(productData, quantity))
        {
            return false;
        }

        if (preferredLeafId != SerializableGuid.Empty)
        {
            IProductContainerNode preferredLeaf = _children.FirstOrDefault(child => child.Id == preferredLeafId);
            if (preferredLeaf != null && preferredLeaf.TryRemoveProduct(productData, quantity, preferredLeafId))
            {
                return true;
            }
        }

        foreach (IProductContainerNode child in _children)
        {
            if (child.TryRemoveProduct(productData, quantity))
            {
                return true;
            }
        }

        return false;
    }

    public int CountProduct(ProductData productData)
    {
        if (productData == null)
        {
            return 0;
        }

        return _children.Sum(child => child.CountProduct(productData));
    }

    public void AddChild(IProductContainerNode child)
    {
        if (child == null || _children.Contains(child))
        {
            return;
        }

        _children.Add(child);
    }

    public void RemoveChild(IProductContainerNode child)
    {
        if (child == null)
        {
            return;
        }

        _children.Remove(child);
    }

    private void OnDrawGizmos()
    {
        if (_sections == null || _sections.Length == 0)
        {
            return;
        }

        foreach (ShelfSection section in _sections)
        {
            section.DrawSectionGizmos(section.Transform.position);
        }
    }
}
