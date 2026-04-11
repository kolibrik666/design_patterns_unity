using UnityEngine;

public class NpcWaypoint : MonoBehaviour
{
    [SerializeField] private NpcWaypointType _pointType;

    public NpcWaypointType PointType => _pointType;
}
