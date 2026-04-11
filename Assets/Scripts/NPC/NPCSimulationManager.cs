using System.Collections.Generic;

using UnityEngine;

public class NPCSimulationManager : PersistentSingleton<NPCSimulationManager>
{
    [Header("Simulation Tick")]
    [SerializeField] private float _tickIntervalInGameMinutes = 10f;

    private bool _clockInitialized;
    private int _lastSimulationDay = 1;
    private float _lastSimulationHour = 8f;

    public int LastSimulationDay => _lastSimulationDay;
    public float LastSimulationHour => _lastSimulationHour;

    public void InitializeClock(int day, float hour)
    {
        _lastSimulationDay = Mathf.Max(1, day);
        _lastSimulationHour = NpcScheduleUtility.NormalizeHour(hour);
        _clockInitialized = true;
    }

    public void TickSimulatedNpcs(IReadOnlyList<NpcPersonData> npcs, int targetDay, float targetHour)
    {
        if (!_clockInitialized)
        {
            InitializeClock(targetDay, targetHour);
            return;
        }

        if (npcs == null || npcs.Count == 0)
        {
            return;
        }

        float stepHours = Mathf.Max(0.01f, _tickIntervalInGameMinutes / 60f);
        float remainingHours = NpcScheduleUtility.GetHoursBetween(_lastSimulationDay, _lastSimulationHour, targetDay, targetHour);

        int safety = 0;
        while (remainingHours >= stepHours && safety < 4096)
        {
            StepClock(stepHours, ref _lastSimulationDay, ref _lastSimulationHour);

            for (int i = 0; i < npcs.Count; i++)
            {
                NpcPersonData npc = npcs[i];
                if (npc == null || npc.SimulationMode != NpcSimulationMode.SimMode)
                {
                    continue;
                }

                SimulateNpcForHours(npc, _lastSimulationDay, _lastSimulationHour);
            }

            remainingHours = NpcScheduleUtility.GetHoursBetween(_lastSimulationDay, _lastSimulationHour, targetDay, targetHour);
            safety++;
        }
    }

    public void CatchUpNpc(NpcPersonData npc, int targetDay, float targetHour)
    {
        if (npc == null)
        {
            return;
        }

        float stepHours = Mathf.Max(0.01f, _tickIntervalInGameMinutes / 60f);
        float remainingHours = NpcScheduleUtility.GetHoursBetween(npc.LastSimulatedDay, npc.LastSimulatedHour, targetDay, targetHour);

        int safety = 0;
        while (remainingHours > 0.0001f && safety < 4096)
        {
            float delta = Mathf.Min(stepHours, remainingHours);

            int nextDay = npc.LastSimulatedDay;
            float nextHour = npc.LastSimulatedHour;
            StepClock(delta, ref nextDay, ref nextHour);

            SimulateNpcForHours(npc, nextDay, nextHour);
            remainingHours = NpcScheduleUtility.GetHoursBetween(npc.LastSimulatedDay, npc.LastSimulatedHour, targetDay, targetHour);
            safety++;
        }
    }

    public void SimulateLiveNpcFrame(NpcPersonData npc, float deltaHours, int currentDay, float currentHour)
    {
        if (npc == null || deltaHours <= 0f)
        {
            return;
        }

        npc.CurrentState = NpcMainState.Shopping;
        npc.LastSimulatedDay = currentDay;
        npc.LastSimulatedHour = currentHour;
    }

    private static void SimulateNpcForHours(NpcPersonData npc, int day, float hour)
    {
        if (npc == null)
        {
            return;
        }

        npc.CurrentState = NpcMainState.Shopping;
        npc.LastSimulatedDay = day;
        npc.LastSimulatedHour = hour;
    }

    private static void StepClock(float deltaHours, ref int day, ref float hour)
    {
        NpcScheduleUtility.AdvanceClock(deltaHours, ref day, ref hour);
    }
}
