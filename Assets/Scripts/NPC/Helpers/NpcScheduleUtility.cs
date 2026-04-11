using UnityEngine;

public static class NpcScheduleUtility
{
    public static float NormalizeHour(float hour)
    {
        float normalized = hour % 24f;
        if (normalized < 0f)
        {
            normalized += 24f;
        }

        return normalized;
    }

    public static float GetHoursBetween(int fromDay, float fromHour, int toDay, float toHour)
    {
        if (toDay < fromDay)
        {
            return 0f;
        }

        float fromNormalized = NormalizeHour(fromHour);
        float toNormalized = NormalizeHour(toHour);

        int dayDelta = toDay - fromDay;
        float hourDelta = toNormalized - fromNormalized + dayDelta * 24f;

        return Mathf.Max(0f, hourDelta);
    }

    public static void AdvanceClock(float hoursToAdvance, ref int day, ref float hour)
    {
        if (hoursToAdvance <= 0f)
        {
            return;
        }

        float updatedHour = hour + hoursToAdvance;

        while (updatedHour >= 24f)
        {
            updatedHour -= 24f;
            day++;
        }

        while (updatedHour < 0f)
        {
            updatedHour += 24f;
            day = Mathf.Max(1, day - 1);
        }

        hour = updatedHour;
        day = Mathf.Max(1, day);
    }
}
