using System;
using System.Collections.Generic;
using Persistence;
using UnityEngine;

[Serializable]
public class InventoryData : ISaveable {
    [field: SerializeField] public SerializableGuid Id { get; set; }

    public List<string> ProductNames = new();
    public List<int> Quantities = new();
}
