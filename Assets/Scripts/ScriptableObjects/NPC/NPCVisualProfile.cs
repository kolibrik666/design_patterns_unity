using Flyweight;
using UnityEngine;

[CreateAssetMenu(fileName = "NPCVisualProfile", menuName = "Data/NPC/NPCVisualProfile")]
public class NPCVisualProfile : FlyweightSettings
{
    [SerializeField] private NpcAgeGroup _ageGroup;
    [SerializeField] private Material _ageMaterial;

    [SerializeField] private float _baseSpeed = 3.2f;
    [SerializeField] private float _acceleration = 8f;
    [SerializeField] private float _angularSpeed = 180f;
    [SerializeField] private float _stoppingDistance = 0.2f;

    public NpcAgeGroup AgeGroup => _ageGroup;
    public Material AgeMaterial => _ageMaterial;

    public float BaseSpeed => _baseSpeed;
    public float Acceleration => _acceleration;
    public float AngularSpeed => _angularSpeed;
    public float StoppingDistance => _stoppingDistance;

    public override IFlyweight CreateFlyweight()
    {
        IFlyweight flyweight = base.CreateFlyweight();
        if (flyweight is NpcCustomerFlyweight npc)
        {
            npc.ApplyVisualProfile(this);
        }

        return flyweight;
    }

    public override void OnGet(IFlyweight flyweight)
    {
        base.OnGet(flyweight);

        if (flyweight is NpcCustomerFlyweight npc)
        {
            npc.ApplyVisualProfile(this);
        }
    }

    public override void OnRelease(IFlyweight flyweight)
    {
        if (flyweight is NpcCustomerFlyweight npc)
        {
            npc.StopMovement();
        }

        base.OnRelease(flyweight);
    }
}
