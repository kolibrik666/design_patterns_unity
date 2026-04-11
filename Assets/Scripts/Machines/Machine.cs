using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Flyweight;
using UnityEngine;

namespace Machines
{
    public class Machine : BuildableObject
    {
        [SerializeField] private MachineData _machineData;
        [SerializeField] private List<CollisionHandler> _inputHandlers = new();
        [SerializeField] private CollisionHandler _outputHandler;

        private readonly HashSet<ConveyorBelt> _inputBelts = new();
        private ConveyorBelt _outputBelt;

        private Dictionary<ProductData, int> _inputQueues = new();
        private CancellationTokenSource _cts;

        public override void OnPlaced() 
        {
            base.OnPlaced();
            _outputBelt = null;
            _inputBelts.Clear();

            InitInputQueues();

            if (_outputHandler) 
            {
                _outputHandler.OnTargetEnter += OnOutputTargetEnter;
                _outputHandler.OnTargetExit += OnOutputTargetExit;
            }
            
            foreach (var handler in _inputHandlers) 
            {
                if (handler == null) continue;
                handler.OnTargetEnter += OnInputTargetEnter;
                handler.OnTargetExit += OnInputTargetExit;
            }

            _cts = new CancellationTokenSource();
            ProductionLoop(_cts.Token).Forget();
        }

        public override void OnRemoved() 
        {
            base.OnRemoved();

            if (_outputHandler) 
            {
                _outputHandler.OnTargetEnter -= OnOutputTargetEnter;
                _outputHandler.OnTargetExit -= OnOutputTargetExit;
            }
            
            foreach (var handler in _inputHandlers) 
            {
                if (handler == null) continue;
                handler.OnTargetEnter -= OnInputTargetEnter;
                handler.OnTargetExit -= OnInputTargetExit;
            }

            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        private void InitInputQueues() 
        {
            _inputQueues.Clear();
            if (_machineData == null) return;
            foreach (var product in _machineData.InputProducts) 
            {
                if (product != null && !_inputQueues.ContainsKey(product)) _inputQueues[product] = 0;
            }
        }

        private void OnOutputTargetEnter(Component component) 
        {
            if (component is ConveyorBelt conveyorBelt) _outputBelt = conveyorBelt;
        }

        private void OnOutputTargetExit(Component component) 
        {
            if (component is ConveyorBelt conveyorBelt && conveyorBelt == _outputBelt) _outputBelt = null;
        }

        private void OnInputTargetEnter(Component component) 
        {
            if (component is ConveyorBelt conveyorBelt) _inputBelts.Add(conveyorBelt);
        }

        private void OnInputTargetExit(Component component) 
        {
            if (component is ConveyorBelt conveyorBelt) _inputBelts.Remove(conveyorBelt);
        }

        public virtual void ReceiveItem(ProductFlyweight productFlyweight) 
        {
            var data = productFlyweight.ProductData;
            FlyweightFactory.ReturnToPool(productFlyweight);
            if (data != null && _inputQueues.ContainsKey(data)) _inputQueues[data]++;
        }

        public virtual bool CanReceiveItem(ProductData productData) 
        {
            if (_machineData == null || productData == null) return false;
            return _inputQueues.TryGetValue(productData, out var count) && count < _machineData.MaxQueueSize;
        }

        private bool AllInputsReady() 
        {
            foreach (var kvp in _inputQueues) 
            {
                if (kvp.Value <= 0) return false;
            }
            return _inputQueues.Count > 0;
        }

        private void ConsumeInputs() 
        {
            foreach (var key in new List<ProductData>(_inputQueues.Keys)) _inputQueues[key]--;
        }

        private async UniTaskVoid ProductionLoop(CancellationToken ct) 
        {
            if (_machineData == null) 
            {
                Debug.LogError($"[Machine] {name}: MachineData is not assigned.");
                return;
            }

            try 
            {
                while (true) 
                {
                    if (_machineData.RequiresInput) 
                    {
                        await UniTask.WaitUntil(AllInputsReady, cancellationToken: ct);
                        ConsumeInputs();
                    }

                    await UniTask.WaitForSeconds(_machineData.ProductionTime, cancellationToken: ct);

                    await UniTask.WaitUntil(() => _outputBelt != null && _outputBelt.CanReceiveItem(), cancellationToken: ct);

                    // Defensive double-check after await in case belt was removed in the same frame
                    if (_outputBelt == null || !_outputBelt.CanReceiveItem()) continue;

                    var flyweight = FlyweightFactory.SpawnIFlyweight(_machineData.OutputProduct);
                    if (flyweight is not ProductFlyweight product) 
                    {
                        Debug.LogError($"[Machine] {name}: Spawned flyweight is not a ProductFlyweight.");
                        continue;
                    }

                    _outputBelt.ReceiveItem(product);
                }
            }
            catch (System.OperationCanceledException) { }
        }
    }
}
