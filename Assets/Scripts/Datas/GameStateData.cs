using System;
using System.Collections.Generic;

using Persistence;
using UnityEngine;

[Serializable]
public class GameStateData
{
    public string Name = "Game";
    public string CurrentScene = "MainScene";

    public PlayerData PlayerData;
    public BuildablesStateData BuildablesStateData;
    public InventoryData InventoryData;
    public GameManagerData GameManagerData;
    public NpcWorldStateData NpcWorldStateData;
}

[Serializable]
public class GameManagerData : ISaveable
{
    [field: SerializeField] public SerializableGuid Id { get; set; }
    public int Money;
    public int Day;
    public float Time;
}

[Serializable]
public class BuildablesStateData : ISaveable
{
    [field: SerializeField] public SerializableGuid Id { get; set; }
    public List<ShelfStateData> Shelfs = new();
    public List<BuildableStateData> Buildables = new();
}

[Serializable]
public class BuildableStateData : ISaveable
{
    [field: SerializeField] public SerializableGuid Id { get; set; }
    public BuildableData BuildableData;
    public SerializableGuid BuildableDataId;
    public Vector2Int GridPosition;
    public BuildableRotation Rotation;
}

[Serializable]
public class ShelfStateData : BuildableStateData
{
    public List<ShelfSectionStateData> Sections = new();
}

[Serializable]
public class ShelfSectionStateData : ISaveable
{
    [field: SerializeField] public SerializableGuid Id { get; set; }
    public List<ProductData> Products = new();
    public List<SerializableGuid> ProductIds = new();
    public int Index;
}
