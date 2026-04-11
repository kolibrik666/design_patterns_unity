public class InteractCommand : ICommand
{
    private readonly IInteractable _interactable;

    public bool IsUndoable => false;
    
    public InteractCommand(IInteractable interactable)
    {
        _interactable = interactable;
    }
    
    public void Execute() // prerobit ze UpgradeCommand + relocate radsej remove a da sa ti do invetory
    {
        //InteractionManager.Instance.SetCurrentInteractable(_interactable);
    }

    public void Undo()
    {
        throw new System.NotImplementedException();
    }
}
