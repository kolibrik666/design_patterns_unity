using Managers;
using UnityEngine;

public class LeavingShoppingSubstate : IShoppingSubstate
{
    public void Enter(NpcContext context)
    {
        if (context?.LiveNpc == null)
        {
            return;
        }

        SettleUnpaidCartIfNeeded(context);

        Vector3 fallback = context.LiveNpc.transform.position;
        Vector3 despawnPoint = context.LifecycleManager.GetRandomWaypoint(NpcWaypointType.Despawn, fallback);
        bool destinationSet = context.LiveNpc.SetDestination(despawnPoint);
        if (!destinationSet)
        {
            context.ShoppingFinished = true;
            context.MarkForDespawn();
        }
    }

    public void Tick(NpcContext context)
    {
        if (context?.LiveNpc == null) return;
        if (!context.LiveNpc.HasReachedDestination()) return;
        
        context.ShoppingFinished = true;
        context.MarkForDespawn();
    }

    public void Exit(NpcContext context)
    {
    }

    private static void SettleUnpaidCartIfNeeded(NpcContext context)
    {
        if (context?.PersonData == null || context.TargetProduct == null)
        {
            return;
        }

        if (context.PersonData.CartItemCount <= 0)
        {
            return;
        }

        int itemPrice = Mathf.CeilToInt(Mathf.Max(1f, context.TargetProduct.Price));
        int affordableCount = itemPrice <= 0 ? 0 : context.PersonData.Budget / itemPrice;
        int purchased = Mathf.Min(context.PersonData.CartItemCount, affordableCount);

        if (purchased > 0)
        {
            int totalPrice = purchased * itemPrice;
            context.PersonData.Budget -= totalPrice;
            context.PersonData.HomeStock += purchased;
            context.PersonData.ItemsBoughtToday += purchased;
            context.PersonData.HasCheckedOutToday = true;

            if (GameManager.HasInstance)
            {
                GameManager.Instance.AddMoney(totalPrice);
            }
        }

        context.PersonData.CartItemCount = 0;
    }
}


