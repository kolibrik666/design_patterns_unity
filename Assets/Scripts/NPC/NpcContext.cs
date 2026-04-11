using UnityEngine;

public class NpcContext
{
    private ShoppingSubState? _requestedSubState;

    public NpcContext(NpcPersonData personData, NpcCustomerFlyweight liveNpc, NPCLifecycleManager lifecycleManager, NPCSimulationManager simulationManager)
    {
        PersonData = personData;
        LiveNpc = liveNpc;
        LifecycleManager = lifecycleManager;
        SimulationManager = simulationManager;
        ShoppingStateMachine = new ShoppingStateMachine();
    }

    public NpcPersonData PersonData { get; }
    public NpcCustomerFlyweight LiveNpc { get; }
    public NPCLifecycleManager LifecycleManager { get; }
    public NPCSimulationManager SimulationManager { get; }
    public ShoppingStateMachine ShoppingStateMachine { get; }

    public ProductData TargetProduct { get; set; }
    public Transform TargetShelf { get; set; }

    public NpcCheckoutPoint CheckoutPoint { get; set; }
    public int ReservedCheckoutSlot { get; set; } = -1;
    public Vector3 CheckoutQueuePosition { get; set; }
    public float CheckoutServiceTimer { get; set; }

    public bool ShoppingFinished { get; set; }
    public bool DespawnRequested { get; private set; }

    public void RequestShoppingSubState(ShoppingSubState subState)
    {
        _requestedSubState = subState;
    }

    public bool TryConsumeRequestedShoppingSubState(out ShoppingSubState subState)
    {
        if (_requestedSubState.HasValue)
        {
            subState = _requestedSubState.Value;
            _requestedSubState = null;
            return true;
        }

        subState = default;
        return false;
    }

    public void MarkForDespawn()
    {
        DespawnRequested = true;
    }

    public void ResetShoppingRuntime()
    {
        TargetProduct = null;
        TargetShelf = null;
        CheckoutPoint = null;
        ReservedCheckoutSlot = -1;
        CheckoutServiceTimer = 0f;
        ShoppingFinished = false;
        DespawnRequested = false;
        _requestedSubState = null;
    }
}
