using Flyweight;
using UnityEngine;

public class ProductFlyweight : MonoBehaviour, IFlyweight
{
    public FlyweightSettings Settings 
    { 
        get => _settings; 
        set => _settings = value; 
    }
    
    private FlyweightSettings _settings;
    private ProductData _productData;
    
    public ProductData ProductData => _productData;
    
    //TODO : reakcia na Belt, A iné stroje??? alebo to budu riešiť samé stroje?
    public void Initialize(ProductData productData)
    {
        _productData = productData;
        Settings = productData;
    }
    
    public void SetPosition(Vector3 position)
    {
        transform.position = position;
    }
    
    public void SetLocalPosition(Vector3 localPosition)
    {
        transform.localPosition = localPosition;
    }
    
    public void SetLocalRotation(Quaternion rotation)
    {
        transform.localRotation = rotation;
    }

    public void SetData(ProductData data)
    {
        _productData = data;
    }


}
