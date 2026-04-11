using System.Collections.Generic;

public class NPCStateMachine
{
    private readonly Dictionary<NpcMainState, INpcState> _states = new();

    private NpcMainState _currentStateType;
    private INpcState _currentState;

    public NPCStateMachine()
    {
        _states[NpcMainState.Shopping] = new ShoppingMainState();
    }

    public void Initialize(NpcContext context)
    {
        if (context?.PersonData == null) return;
        
        _currentStateType = NpcMainState.Shopping;
        _currentState = _states[_currentStateType];
        _currentState.Enter(context);
    }

    public void Tick(NpcContext context)
    {
        if (context?.PersonData == null || _currentState == null) return;
        
        _currentState.Tick(context);
        context.PersonData.CurrentState = NpcMainState.Shopping;
    }
}
