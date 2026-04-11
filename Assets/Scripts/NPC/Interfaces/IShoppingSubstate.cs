public interface IShoppingSubstate
{
    void Enter(NpcContext context);
    void Tick(NpcContext context);
    void Exit(NpcContext context);
}
