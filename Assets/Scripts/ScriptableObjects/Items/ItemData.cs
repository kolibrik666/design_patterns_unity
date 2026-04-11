using Sirenix.OdinInspector;
using UnityEngine;

public class ItemData : SerializedScriptableObject
{
    [field: SerializeField] public SerializableGuid Id { get; set; }

    [SerializeField] private string _name;
    [SerializeField] private int _price;
    [SerializeField] private string _description;
    [SerializeField] private GameObject _prefab;
    [SerializeField] private Sprite _sprite;

    public string Name => _name;
    public int Price => _price;
    public string Description => _description;
    public GameObject Prefab => _prefab;
    public Sprite Sprite => _sprite;
}

