using UnityEngine;
using System.Collections.Generic;
using System;
using Flyweight;

[System.Serializable]
public class ShelfSection : IProductContainerNode
{
    [SerializeField] private Transform _sectionTransform; // PREROVIT NA VECTOR3 lebo transform sa neda serializovat, nemusime to ukladať lebo sa to nebude meniť...
    [SerializeField] private Vector3 _sectionSize;
    
    private int _maxCapacity = 1;
    private ProductData _currentProductType = null;
    private Stack<(IFlyweight,ProductData)> _products = new();
    private int _sectionIndex = 0;
    private static readonly List<IProductContainerNode> _noChildren = new();

    public SerializableGuid Id { get; set; }
    public Transform Transform
    {
        get => _sectionTransform;
        set => _sectionTransform = value;
    }
    public Stack<(IFlyweight,ProductData)> Products => _products;
    public ProductData ProductType => _currentProductType;
    public int SectionIndex => _sectionIndex;
    public IReadOnlyList<IProductContainerNode> Children => _noChildren;
    
    public bool CanAddProduct(ProductData product, int quantity)
    {
        if (_currentProductType != null && _currentProductType != product) return false;
        return _products.Count + quantity <= _maxCapacity;
    }

    public bool TryAddProduct(ProductData productData, int quantity, out SerializableGuid targetLeafId)
    {
        targetLeafId = SerializableGuid.Empty;
        if (!AddProducts(productData, quantity)) return false;

        targetLeafId = Id;
        return true;
    }

    public bool CanRemoveProduct(ProductData productData, int quantity)
    {
        if (productData == null || quantity <= 0) return false;
        return _currentProductType == productData && _products.Count >= quantity;
    }

    public bool TryRemoveProduct(ProductData productData, int quantity, SerializableGuid preferredLeafId = default)
    {
        if (!CanRemoveProduct(productData, quantity)) return false;

        for (int i = 0; i < quantity; i++)
        {
            if (RemoveProduct() == null) return false;
        }

        return true;
    }

    public int CountProduct(ProductData productData)
    {
        if (productData == null || _currentProductType != productData) return 0;
        return _products.Count;
    }

    public void AddChild(IProductContainerNode child)
    {
        throw new NotSupportedException("ShelfSection is a leaf node and cannot have children.");
    }

    public void RemoveChild(IProductContainerNode child)
    {
        throw new NotSupportedException("ShelfSection is a leaf node and cannot have children.");
    }
    
    public bool AddProducts(ProductData productData, int quantity = 1)
    {
        if (!CanAddProduct(productData, quantity)) return false;
            
        _maxCapacity = productData.MaxStackSize;
        _currentProductType = productData;
        
        for (int i = 0; i < quantity; i++)
        {
            IFlyweight productFlyweight = FlyweightFactory.SpawnIFlyweight(productData);

            if (productFlyweight is ProductFlyweight product)
            {
                product.transform.SetParent(_sectionTransform);
                Vector3 localPosition = CalculatePositionForIndex(_products.Count + i);
                product.SetLocalPosition(localPosition);
                product.SetLocalRotation(new Quaternion(0, 0, 0, 1));
                _products.Push((product, productData));
                BuildManager.Instance.RegisterProduct(_currentProductType);
            }
        }
        
        return true;
    }
    
    public ProductFlyweight RemoveProduct()
    {
        if (_products.Count <= 0) return null;

        var flyweightToRemove = _products.Pop();
        FlyweightFactory.ReturnToPool(flyweightToRemove.Item1);
        
        if (_products.Count == 0) _currentProductType = null;
        
        return flyweightToRemove.Item1 as ProductFlyweight;
    }
    
    private Vector3 CalculatePositionForIndex(int index)
    {
        if (_currentProductType == null) return Vector3.zero;
        
        int productsPerRow = Mathf.FloorToInt(_sectionSize.x / _currentProductType.SpacingX);
        if (productsPerRow <= 0) productsPerRow = 1; // Aspoň jeden produkt na riadok
    
        // Vypočítaj súradnice v mriežke
        int row = index / productsPerRow;
        int column = index % productsPerRow;
    
        // Vypočítaj pozíciu - začíname od ľavého dolného rohu
        float x = column * _currentProductType.SpacingX - _sectionSize.x / 2f + _currentProductType.SpacingX / 2f;
        float z = row * _currentProductType.SpacingZ - _sectionSize.z / 2f + _currentProductType.SpacingZ / 2f;
    
        return new Vector3(x, 0, z);
    }
    
    public void ClearSection()
    {
        foreach (var flyweight in _products)
        {
            FlyweightFactory.ReturnToPool(flyweight.Item1);
        }
        _products.Clear();
        _currentProductType = null;
    }
    
    public void SetSectionIndex(int index)
    {
        _sectionIndex = index;
    }
    
    public void DrawSectionGizmos(Vector3 worldPosition)
    {
        if (_sectionTransform == null) return;

        Gizmos.matrix = _sectionTransform.localToWorldMatrix;
        
        Color gizmoColor = Color.aquamarine;
        Gizmos.color = gizmoColor;
        
        Gizmos.DrawWireCube(Vector3.zero, _sectionSize);
        
        Color fillColor = gizmoColor;
        fillColor.a = 0.1f;
        Gizmos.color = fillColor;
        Gizmos.DrawCube(Vector3.zero, _sectionSize);
    }

}