using System.Collections.Generic;

public class ShoppingStateMachine
{
    private readonly Dictionary<ShoppingSubState, IShoppingSubstate> _substates = new();

    private ShoppingSubState _currentSubStateType;
    private IShoppingSubstate _currentSubState;

    public ShoppingStateMachine()
    {
        _substates[ShoppingSubState.Traveling] = new TravelingShoppingSubstate();
        _substates[ShoppingSubState.Browsing] = new BrowsingShoppingSubstate();
        _substates[ShoppingSubState.Checkout] = new CheckoutShoppingSubstate();
        _substates[ShoppingSubState.Leaving] = new LeavingShoppingSubstate();
    }

    public void Initialize(NpcContext context, ShoppingSubState initialState)
    {
        _currentSubStateType = initialState;
        _currentSubState = _substates[_currentSubStateType];
        _currentSubState.Enter(context);
    }

    public void Tick(NpcContext context)
    {
        if (_currentSubState == null)
        {
            Initialize(context, context.PersonData.CurrentShoppingSubState);
        }

        _currentSubState.Tick(context);

        if (context.TryConsumeRequestedShoppingSubState(out ShoppingSubState requestedState))
        {
            ChangeSubState(context, requestedState);
        }

        context.PersonData.CurrentShoppingSubState = _currentSubStateType;
    }

    private void ChangeSubState(NpcContext context, ShoppingSubState nextState)
    {
        _currentSubState.Exit(context);

        _currentSubStateType = nextState;
        _currentSubState = _substates[_currentSubStateType];

        _currentSubState.Enter(context);
    }
}
