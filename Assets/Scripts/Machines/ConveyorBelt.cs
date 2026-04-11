using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Flyweight;
using Machines;
using UnityEngine;

public class ConveyorBelt : BuildableObject
{
    [SerializeField] private float _transportSpeed = 1f;

    private ProductFlyweight _currentItem;
    private IBuildable _frontIBuildable;
    private IBuildable _backIBuildable;
    private float _itemProgress;
    
    private static HashSet<SerializableGuid> _visitedBelts = new();

    public override void OnPlaced()
    {
        base.OnPlaced();
        _itemProgress = 0;
        UpdateInfo();
    }

    private Vector2Int GetForwardUnitVector()
    {
        return Rotation switch
        {
            BuildableRotation.North => new Vector2Int(0, 1),
            BuildableRotation.East => new Vector2Int(1, 0),
            BuildableRotation.South => new Vector2Int(0, -1),
            BuildableRotation.West => new Vector2Int(-1, 0),
            _ => Vector2Int.zero
        };
    }

    private IBuildable FindNeighborAlongEdge(Vector2Int direction)
    {
        var occupied = new HashSet<Vector2Int>(GetOccupiedCells());

        foreach (var cell in occupied)
        {
            var checkPos = cell + direction;
            if (occupied.Contains(checkPos)) continue;

            var neighbor = GridManager.Instance.GetObjectAtPosition(checkPos);
            if (neighbor != null && !ReferenceEquals(neighbor, this))
                return neighbor;
        }
        return null;
    }

    public void UpdateInfo()
    {
        bool isRoot = _visitedBelts.Count == 0;
        if (isRoot) _visitedBelts = new HashSet<SerializableGuid>();
        if (!_visitedBelts.Add(Id)) return;

        _frontIBuildable = null;
        _backIBuildable = null;

        var fwdUnit = GetForwardUnitVector();
        var frontIBuildable = FindNeighborAlongEdge(fwdUnit);
        var backIBuildable = FindNeighborAlongEdge(-fwdUnit);

        if (frontIBuildable is ConveyorBelt frontBelt)
        {
            var myFwd = GetForwardOffset();
            var theirFwd = frontBelt.GetForwardOffset();
            bool isReverse = (myFwd.x * theirFwd.x + myFwd.y * theirFwd.y) < 0;
            if (!isReverse)
                _frontIBuildable = frontIBuildable;
            frontBelt.UpdateInfo();
        }
        else if (frontIBuildable != null)
        {
            _frontIBuildable = frontIBuildable;
        }

        if (backIBuildable is ConveyorBelt backBelt)
        {
            _backIBuildable = backIBuildable;
            backBelt.UpdateInfo();
        }

        // Propagate to all adjacent belts around the full perimeter
        var occupied = new HashSet<Vector2Int>(GetOccupiedCells());
        var cardinalOffsets = new[] {
            new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 0), new Vector2Int(-1, 0)
        };
        foreach (var cell in occupied)
        {
            foreach (var offset in cardinalOffsets)
            {
                var neighborPos = cell + offset;
                if (occupied.Contains(neighborPos)) continue;
                var neighbor = GridManager.Instance.GetObjectAtPosition(neighborPos);
                if (neighbor is ConveyorBelt neighborBelt)
                    neighborBelt.UpdateInfo();
            }
        }

        if (isRoot) _visitedBelts.Clear();
    }
    
    public override void OnRemoved()
    {
        base.OnRemoved();

        if (_currentItem != null)
        {
            FlyweightFactory.ReturnToPool(_currentItem);
            _currentItem = null;
        }
        UpdateInfo();

    }
    
    private void OnDestroy()
    {
        // Pri zničení upozorni susedov, aby sa prepočítali

    }
    
    public void ReceiveItem(ProductFlyweight item, float startProgress = 0f)
    {
        _currentItem = item;
        item.transform.SetParent(transform);
        item.SetLocalPosition(new Vector3(0, 0.4f, Mathf.Lerp(0.04f, 0.96f, startProgress)));
        item.SetLocalRotation(new Quaternion(0, 0, 0, 1));
        _itemProgress = startProgress;
        TransportItem(this.GetCancellationTokenOnDestroy()).Forget();
    }
    
    public bool CanReceiveItem()
    {
        return _currentItem == null;
    }
    
    public void TryTransferItem()
    {
        if (_frontIBuildable is ConveyorBelt nextBelt)
        {
            if (nextBelt == null) { _frontIBuildable = null; return; }
            if (nextBelt.CanReceiveItem())
            {
                var myFwd = GetForwardOffset();
                var theirFwd = nextBelt.GetForwardOffset();
                bool isPerpendicular = (myFwd.x * theirFwd.x + myFwd.y * theirFwd.y) == 0;
                nextBelt.ReceiveItem(_currentItem, isPerpendicular ? 0.5f : 0f);
                _currentItem = null;
                _itemProgress = 0f;
            }
        }
        else if (_frontIBuildable is Machine machine)
        {
            if (machine == null) { _frontIBuildable = null; return; }
            if (machine.CanReceiveItem(_currentItem.ProductData))
            {
                machine.ReceiveItem(_currentItem);
                _currentItem = null;
                _itemProgress = 0f;
            }
        }
    }

    private async UniTask TransportItem(CancellationToken ct)
    {
        try
        {
            // Phase 1: move to center (progress 0.5, Z=0.5)
            while (_itemProgress < 0.5f)
            {
                await UniTask.Yield(ct);
                if (_currentItem == null) return;
                _itemProgress = Mathf.Clamp01(_itemProgress + Time.deltaTime / _transportSpeed);
                _currentItem.SetLocalPosition(new Vector3(0, 0.4f, Mathf.Lerp(0.04f, 0.96f, _itemProgress)));
            }

            // Phase 2: if next belt is perpendicular (90° turn), stop at center; else continue to Z=0.96
            ConveyorBelt frontConveyor = _frontIBuildable as ConveyorBelt;
            bool isTurn = false;
            if (frontConveyor != null && frontConveyor != this)
            {
                var myFwd = GetForwardOffset();
                var theirFwd = frontConveyor.GetForwardOffset();
                isTurn = (myFwd.x * theirFwd.x + myFwd.y * theirFwd.y) == 0;
            }

            if (!isTurn)
            {
                while (_itemProgress < 1f)
                {
                    await UniTask.Yield(ct);
                    if (_currentItem == null) return;
                    _itemProgress = Mathf.Clamp01(_itemProgress + Time.deltaTime / _transportSpeed);
                    _currentItem.SetLocalPosition(new Vector3(0, 0.4f, Mathf.Lerp(0.04f, 0.96f, _itemProgress)));
                }
            }

            // Phase 3: wait for next belt/machine to accept the item
            while (_currentItem != null)
            {
                TryTransferItem();
                if (_currentItem == null) return;
                await UniTask.Yield(ct);
            }
        }
        catch (OperationCanceledException) { }
    }

}