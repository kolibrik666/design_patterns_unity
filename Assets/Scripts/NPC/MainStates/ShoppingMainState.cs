public class ShoppingMainState : INpcState
{
    public void Enter(NpcContext context)
    {
        if (context?.PersonData == null)
        {
            return;
        }

        context.PersonData.CurrentShoppingSubState = ShoppingSubState.Traveling;
        context.ResetShoppingRuntime();
        context.ShoppingStateMachine.Initialize(context, ShoppingSubState.Traveling);
    }

    public void Tick(NpcContext context)
    {
        if (context?.PersonData == null)
        {
            return;
        }

        context.ShoppingStateMachine.Tick(context);
    }

    public void Exit(NpcContext context)
    {
        if (context?.CheckoutPoint == null)
        {
            return;
        }

        context.LifecycleManager.ReleaseCheckoutQueueSlot(context.PersonData.Id, context.CheckoutPoint);
        context.CheckoutPoint = null;
        context.ReservedCheckoutSlot = -1;
    }
}
