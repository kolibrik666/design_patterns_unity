using System;
using Persistence;
using UnityEngine;

[Serializable]
public class PlayerData : ISaveable {
    [field: SerializeField] public SerializableGuid Id { get; set; }
    public Vector3 Position;
    public Quaternion Rotation;
}


