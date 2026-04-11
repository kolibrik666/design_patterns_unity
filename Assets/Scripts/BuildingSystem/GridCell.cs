using UnityEngine;

[System.Serializable]
public class GridCell
{
    [SerializeField] private Vector2Int _position;
    [SerializeField] private bool _isOccupied;
    [SerializeField] private IBuildable _occupyingObject;

    public Vector2Int Position => _position;
    public bool IsOccupied => _isOccupied;
    public IBuildable OccupyingObject => _occupyingObject;

    public GridCell(Vector2Int position)
    {
        _position = position;
        _isOccupied = false;
        _occupyingObject = null;
    }

    public void SetOccupied(IBuildable buildable)
    {
        _isOccupied = true;
        _occupyingObject = buildable;
    }

    public void SetEmpty()
    {
        _isOccupied = false;
        _occupyingObject = null;
    }
}
