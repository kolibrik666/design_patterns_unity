using UnityEngine;

public class TravelingShoppingSubstate : IShoppingSubstate
{
    private const float ShelfReachDistanceMeters = 0.5f;
    private const int MaxRetargetAttempts = 3;

    public void Enter(NpcContext context)
    {
        if (!TryAssignTargetAndTravel(context))
        {
            context?.RequestShoppingSubState(ShoppingSubState.Leaving);
        }
    }

    public void Tick(NpcContext context)
    {
        if (context?.LiveNpc == null) return;
        
        if (context.TargetShelf == null)
        {
            if (!TryAssignTargetAndTravel(context)) context.RequestShoppingSubState(ShoppingSubState.Leaving);
            return;
        }

        float sqrDistanceToShelf = (context.LiveNpc.transform.position - context.TargetShelf.position).sqrMagnitude;
        if (sqrDistanceToShelf <= ShelfReachDistanceMeters * ShelfReachDistanceMeters)
        {
            context.LiveNpc.StopMovement();
            context.RequestShoppingSubState(ShoppingSubState.Browsing);
            return;
        }

        if (!context.LiveNpc.HasReachedDestination(ShelfReachDistanceMeters)) return;
        
        context.RequestShoppingSubState(ShoppingSubState.Browsing);
    }

    public void Exit(NpcContext context)
    {
    }

    private static bool TryAssignTargetAndTravel(NpcContext context)
    {
        if (context?.LiveNpc == null || context.PersonData == null)
        {
            return false;
        }

        for (int i = 0; i < MaxRetargetAttempts; i++)
        {
            bool hasTarget = context.LifecycleManager.TryGetShoppingTarget(context.PersonData, out ProductData targetProduct, out Transform shelfTransform);
            if (!hasTarget || shelfTransform == null)
            {
                continue;
            }

            context.TargetProduct = targetProduct;
            context.TargetShelf = shelfTransform;

            if (context.LiveNpc.SetDestination(shelfTransform.position))
            {
                return true;
            }
        }

        return false;
    }
}