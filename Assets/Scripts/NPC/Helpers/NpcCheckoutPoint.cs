using System.Collections.Generic;
using System.Linq;

using UnityEngine;

public class NpcCheckoutPoint : MonoBehaviour
{
    [SerializeField] private Transform _servicePoint;
    [SerializeField] private Transform[] _queuePoints;

    private readonly Dictionary<SerializableGuid, int> _slotByNpcId = new();

    public int QueueCount => _slotByNpcId.Count;

    public bool TryReserveSlot(SerializableGuid npcId, out int slotIndex, out Vector3 queuePosition)
    {
        if (_slotByNpcId.TryGetValue(npcId, out int existingSlot))
        {
            slotIndex = existingSlot;
            queuePosition = GetSlotPosition(existingSlot);
            return true;
        }

        int maxSlots = Mathf.Max(1, _queuePoints?.Length ?? 0);
        HashSet<int> occupiedSlots = _slotByNpcId.Values.ToHashSet();

        for (int i = 0; i < maxSlots; i++)
        {
            if (occupiedSlots.Contains(i))
            {
                continue;
            }

            _slotByNpcId[npcId] = i;
            slotIndex = i;
            queuePosition = GetSlotPosition(i);
            return true;
        }

        slotIndex = -1;
        queuePosition = transform.position;
        return false;
    }

    public bool TryGetAssignedPosition(SerializableGuid npcId, out Vector3 queuePosition)
    {
        if (_slotByNpcId.TryGetValue(npcId, out int slotIndex))
        {
            queuePosition = GetSlotPosition(slotIndex);
            return true;
        }

        queuePosition = transform.position;
        return false;
    }

    public bool IsFrontOfQueue(SerializableGuid npcId)
    {
        return _slotByNpcId.TryGetValue(npcId, out int slotIndex) && slotIndex == 0;
    }

    public void ReleaseSlot(SerializableGuid npcId)
    {
        if (!_slotByNpcId.TryGetValue(npcId, out int releasedSlot))
        {
            return;
        }

        _slotByNpcId.Remove(npcId);

        List<SerializableGuid> keys = _slotByNpcId.Keys.ToList();
        foreach (SerializableGuid key in keys)
        {
            if (_slotByNpcId[key] > releasedSlot)
            {
                _slotByNpcId[key]--;
            }
        }
    }

    private Vector3 GetSlotPosition(int slotIndex)
    {
        if (_queuePoints != null && slotIndex >= 0 && slotIndex < _queuePoints.Length && _queuePoints[slotIndex] != null)
        {
            return _queuePoints[slotIndex].position;
        }

        if (_servicePoint != null)
        {
            return _servicePoint.position;
        }

        return transform.position;
    }
}
