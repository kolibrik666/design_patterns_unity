using System;
using System.Collections.Generic;

using Persistence;
using UnityEngine;

[Serializable]
public class NpcDailyPlanData
{
    public int DayIndex;
    public int PlannedItemsToBuy;
}

[Serializable]
public class NpcPersonData : ISaveable
{
    [field: SerializeField] public SerializableGuid Id { get; set; }

    public string DisplayName;
    public NpcAgeGroup AgeGroup;
    public int Seed;

    public Vector3 HomePosition;

    public int Budget;
    public int HomeStock;

    public NpcMainState CurrentState = NpcMainState.Shopping;
    public ShoppingSubState CurrentShoppingSubState = ShoppingSubState.Traveling;
    public NpcSimulationMode SimulationMode = NpcSimulationMode.SimMode;

    public int LastSimulatedDay = 1;
    public float LastSimulatedHour = 8f;

    public bool HasCheckedOutToday;
    public int CartItemCount;
    public int ItemsBoughtToday;

    public int LastPlanDay = -1;

    public NpcDailyPlanData DailyPlan = new();
    public List<string> PreferredProductNames = new();
}

[Serializable]
public class NpcWorldStateData : ISaveable
{
    [field: SerializeField] public SerializableGuid Id { get; set; }

    public List<NpcPersonData> Npcs = new();

    public int LastSimulationDay = 1;
    public float LastSimulationHour = 8f;
}
