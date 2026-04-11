using Flyweight;
using UnityEngine;

[CreateAssetMenu(fileName = "ProductData", menuName = "Data/ProductData")]
public class ProductData : FlyweightSettings
{
    [SerializeField] private string _name;
    [SerializeField] private float _price;
    [SerializeField] private string _description;
    [SerializeField] private Sprite _sprite;

    [SerializeField] private Vector3 _size;
    [SerializeField] private float _spacingX;
    [SerializeField] private float _spacingZ;
    [SerializeField] private int _maxStackSize;
    
    public string ProductName => _name;
    public float Price => _price;
    public string Description => _description;
    public Sprite Sprite => _sprite;
    public Vector3 Size => _size;
    public int MaxStackSize => _maxStackSize;
    public float SpacingX => _spacingX + _size.x;
    public float SpacingZ => _spacingZ + _size.z;
    public override IFlyweight CreateFlyweight()
    {
        var flyweight = base.CreateFlyweight();
        if (flyweight != null && flyweight is ProductFlyweight product)
        {
            product.Initialize(this);
        }
        return flyweight;
    }
}
