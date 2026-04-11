using UnityEngine;

public class RemoveBuildableCommand : ICommand
{
    private IBuildable _buildable;
    private Vector2Int _originalPosition;
    private BuildableRotation _originalRotation;
    private GridManager _gridManager;

    public bool IsUndoable => true;

    public RemoveBuildableCommand(IBuildable buildable, GridManager gridManager)
    {
        _buildable = buildable;
        _originalPosition = buildable.GridPosition;
        _originalRotation = buildable.Rotation;
        _gridManager = gridManager;
    }

    public void Execute()
    {
        _gridManager.RemoveObject(_buildable);
    }

    public void Undo()
    {
        _gridManager.PlaceObject(_buildable, _originalPosition, _originalRotation, true);
    }
}
