using Managers;
using UnityEngine;

public class CheckoutShoppingSubstate : IShoppingSubstate
{
    private const float QueueReachDistanceMeters = 0.35f;

    private bool _hasQueueSlot;
    private bool _hasQueueDestination;
    private bool _isWaitingAtCheckoutArea;
    private Vector3 _queueDestination;

    public void Enter(NpcContext context)
    {
        _hasQueueSlot = false;
        _hasQueueDestination = false;
        _isWaitingAtCheckoutArea = false;
        _queueDestination = Vector3.zero;

        if (context == null) return;
        
        context.CheckoutServiceTimer = 0f;
    }

    public void Tick(NpcContext context)
    {
        if (context?.PersonData == null || context.LiveNpc == null) return;

        if (context.PersonData.CartItemCount <= 0)
        {
            context.RequestShoppingSubState(ShoppingSubState.Leaving);
            return;
        }

        if (!_hasQueueSlot)
        {
            bool reserved = context.LifecycleManager.TryEnterCheckoutQueue(context.PersonData.Id, out NpcCheckoutPoint checkoutPoint, out int slotIndex, out Vector3 queuePosition);
            if (!reserved)
            {
                if (!_isWaitingAtCheckoutArea && context.LifecycleManager.TryGetCheckoutApproachPosition(out Vector3 approachPosition))
                {
                    context.LiveNpc.SetDestination(approachPosition);
                    _isWaitingAtCheckoutArea = true;
                }

                context.CheckoutServiceTimer += Time.deltaTime;
                if (context.CheckoutServiceTimer >= 8f)
                {
                    CompleteCheckout(context);
                    context.RequestShoppingSubState(ShoppingSubState.Leaving);
                }

                return;
            }

            context.CheckoutPoint = checkoutPoint;
            context.ReservedCheckoutSlot = slotIndex;
            context.CheckoutQueuePosition = queuePosition;
            _hasQueueSlot = true;
            _hasQueueDestination = true;
            _queueDestination = queuePosition;
            _isWaitingAtCheckoutArea = false;
            context.CheckoutServiceTimer = 0f;
            context.LiveNpc.SetDestination(queuePosition);
        }

        if (context.CheckoutPoint == null)
        {
            ClearQueueReservation(context);
            return;
        }

        if (!context.CheckoutPoint.TryGetAssignedPosition(context.PersonData.Id, out Vector3 updatedQueuePosition))
        {
            ClearQueueReservation(context);
            return;
        }

        context.CheckoutQueuePosition = updatedQueuePosition;

        if (!_hasQueueDestination || (updatedQueuePosition - _queueDestination).sqrMagnitude > 0.04f)
        {
            _queueDestination = updatedQueuePosition;
            _hasQueueDestination = true;
            context.LiveNpc.SetDestination(updatedQueuePosition);
        }

        if (!context.LiveNpc.HasReachedDestination(QueueReachDistanceMeters)) return;
        if (!context.CheckoutPoint.IsFrontOfQueue(context.PersonData.Id)) return;

        context.CheckoutServiceTimer += Time.deltaTime;
        if (context.CheckoutServiceTimer < context.LifecycleManager.CheckoutServiceDuration) return;

        CompleteCheckout(context);
        context.RequestShoppingSubState(ShoppingSubState.Leaving);
    }

    public void Exit(NpcContext context)
    {
        if (context?.CheckoutPoint != null && context.PersonData != null)
        {
            context.LifecycleManager.ReleaseCheckoutQueueSlot(context.PersonData.Id, context.CheckoutPoint);
        }

        context.CheckoutPoint = null;
        context.ReservedCheckoutSlot = -1;

        _hasQueueSlot = false;
        _hasQueueDestination = false;
        _isWaitingAtCheckoutArea = false;
        _queueDestination = Vector3.zero;
    }

    private void ClearQueueReservation(NpcContext context)
    {
        context.CheckoutPoint = null;
        context.ReservedCheckoutSlot = -1;

        _hasQueueSlot = false;
        _hasQueueDestination = false;
        _queueDestination = Vector3.zero;
    }

    private static void CompleteCheckout(NpcContext context)
    {
        if (context?.PersonData == null || context.TargetProduct == null)
        {
            return;
        }

        int cartItems = Mathf.Max(0, context.PersonData.CartItemCount);
        if (cartItems == 0)
        {
            return;
        }

        int itemPrice = Mathf.CeilToInt(Mathf.Max(1f, context.TargetProduct.Price));
        int affordableCount = itemPrice <= 0 ? 0 : context.PersonData.Budget / itemPrice;
        int purchased = Mathf.Min(cartItems, affordableCount);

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