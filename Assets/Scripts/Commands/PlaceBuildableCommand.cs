using Managers;
using UnityEngine;

public class PlaceBuildableCommand : ICommand
{
    private IBuildable _buildable;
    private Vector2Int _position;
    private BuildableRotation _rotation;
    private GridManager _gridManager;
    private BuildableData _buildableData;

    public bool IsUndoable => true;

    public PlaceBuildableCommand(IBuildable buildable, Vector2Int position, BuildableRotation rotation, GridManager gridManager, BuildableData data)
    {
        _buildable = buildable;
        _position = position;
        _rotation = rotation;
        _gridManager = gridManager;
        _buildableData = data;
    }

    public void Execute()
    {
        bool wasPlaced = _gridManager.PlaceObject(_buildable, _position, _rotation, true);
        if (wasPlaced)
        {
            GameManager.Instance.RemoveMoney(_buildableData.Price);
        }
    }

    public void Undo()
    {
        _gridManager.RemoveObject(_buildable);
        GameManager.Instance.AddMoney(_buildableData.Price);
    }
}
