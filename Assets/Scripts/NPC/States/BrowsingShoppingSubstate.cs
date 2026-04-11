using UnityEngine;

public class BrowsingShoppingSubstate : IShoppingSubstate
{
    private const float BrowseDurationSeconds = 0.2f;
    private const int MinItemsPerVisit = 1;
    private const int MaxItemsPerVisit = 5;

    private bool _processed;
    private float _browseTimer;

    public void Enter(NpcContext context)
    {
        _processed = false;
        _browseTimer = 0f;
        context?.LiveNpc?.SetMoving(false);
    }

    public void Tick(NpcContext context)
    {
        if (_processed || context?.PersonData == null) return;
        
        _browseTimer += Time.deltaTime;
        if (_browseTimer < BrowseDurationSeconds) return;
        
        _processed = true;

        ProductData productData = context.TargetProduct;
        if (productData == null)
        {
            context.RequestShoppingSubState(ShoppingSubState.Leaving);
            return;
        }

        int itemPrice = Mathf.CeilToInt(Mathf.Max(1f, productData.Price));
        int maxAffordable = context.PersonData.Budget / itemPrice;
        if (maxAffordable <= 0)
        {
            context.RequestShoppingSubState(ShoppingSubState.Leaving);
            return;
        }

        int plannedCount = context.PersonData.DailyPlan != null
            ? Mathf.Max(MinItemsPerVisit, context.PersonData.DailyPlan.PlannedItemsToBuy - context.PersonData.ItemsBoughtToday)
            : MaxItemsPerVisit;

        int randomCount = Random.Range(MinItemsPerVisit, MaxItemsPerVisit + 1);
        int desiredCount = Mathf.Clamp(Mathf.Min(plannedCount, randomCount), MinItemsPerVisit, MaxItemsPerVisit);
        int requestedCount = Mathf.Min(desiredCount, maxAffordable);

        int collected = 0;
        for (int i = 0; i < requestedCount; i++)
        {
            bool taken = TryTakeProductFromTargetShelf(context, productData);
            if (!taken && BuildManager.HasInstance) taken = TryTakeProductFromAnyShelf(context, productData);
            if (!taken) break;
            
            collected++;
        }

        context.PersonData.CartItemCount = collected;

        if (collected <= 0)
        {
            context.RequestShoppingSubState(ShoppingSubState.Leaving);
            return;
        }

        context.RequestShoppingSubState(ShoppingSubState.Checkout);
    }

    public void Exit(NpcContext context)
    {
    }

    private static bool TryTakeProductFromTargetShelf(NpcContext context, ProductData productData)
    {
        if (context?.TargetShelf == null || productData == null)
        {
            return false;
        }

        Shelf targetShelf = context.TargetShelf.GetComponent<Shelf>();
        if (targetShelf == null)
        {
            return false;
        }

        return targetShelf.TryRemoveProduct(productData);
    }

    private static bool TryTakeProductFromAnyShelf(NpcContext context, ProductData productData)
    {
        if (context == null || productData == null || !BuildManager.HasInstance)
        {
            return false;
        }

        Transform shelfTransform = BuildManager.Instance.CanGetProduct(productData);
        if (shelfTransform == null)
        {
            return false;
        }

        Shelf shelf = shelfTransform.GetComponent<Shelf>();
        if (shelf == null)
        {
            return false;
        }

        bool taken = shelf.TryRemoveProduct(productData);
        if (taken)
        {
            context.TargetShelf = shelfTransform;
        }

        return taken;
    }
}