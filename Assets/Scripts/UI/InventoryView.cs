using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    public class InventoryView : MonoBehaviour 
    {
        [Header("References")]
        [SerializeField] private GameData _gameData;
        [SerializeField] private BuildablesView _buildablesView;
        
        [Header("UI References")]
        [SerializeField] private GameObject _inventoryPanel;
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private Transform _scrollViewContent;
        [SerializeField] private InventoryItemView _inventoryItemPrefab;

        private InputManager _inputManager;
        private InventoryManager _inventoryManager;
        private Dictionary<ProductData, InventoryItemView> _spawnedItems = new();
        private bool _isViewActive = false;
        
        public bool IsViewActive => _isViewActive;

        public void Awake() => SceneManager.sceneLoaded += OnSceneLoaded;

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _isViewActive = false;
            if (_inventoryPanel != null) _inventoryPanel.SetActive(false);
            ClearAllItems();

            // Unsubscribe from previous manager to avoid duplicate subscriptions
            if (_inventoryManager != null) {
                _inventoryManager.OnInventoryChanged -= OnInventoryChanged;
            }

            _inventoryManager = InventoryManager.Instance;
            if (_inventoryManager != null) 
            {
                _inventoryManager.OnInventoryChanged += OnInventoryChanged;
            }
        }

        private void OnEnable() 
        {
            var input = InputManager.WaitForInstance();
            _inputManager = input.Result;

            if (!_inputManager) return;
            _inputManager.InventoryAction.performed += ToggleView;
        }

        private void OnDisable() 
        {
            if (_inputManager == null) return;
            _inputManager.InventoryAction.performed -= ToggleView;
        }

        private void OnDestroy() 
        {
            if (_inventoryManager != null) 
            {
                _inventoryManager.OnInventoryChanged -= OnInventoryChanged;
            }
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
        
        private void ToggleView(InputAction.CallbackContext _) 
        {
            // Don't allow opening inventory if build menu is open
            if (!_isViewActive && _buildablesView != null && _buildablesView.IsViewActive) {
                Debug.Log("Cannot open Inventory while Build Menu is open.");
                return;
            }
            
            _isViewActive = !_isViewActive;

            if (_inventoryPanel != null) _inventoryPanel.SetActive(_isViewActive);

            if (_isViewActive) 
            {
                if (_scrollRect != null) _scrollRect.horizontalNormalizedPosition = 0f;
                RefreshInventory();
            }

            Player.Instance.ShowCursor(_isViewActive);
            Player.Instance.CanMove = !_isViewActive;
        }

        private void OnInventoryChanged(ProductData product, int newQuantity) 
        {
            if (!_isViewActive) return;

            if (newQuantity > 0) 
            {
                UpdateOrAddItem(product, newQuantity);
            } 
            else 
            {
                RemoveItem(product);
            }
        }

        private void RefreshInventory() 
        {
            ClearAllItems();

            if (_inventoryManager == null) return;

            var allProducts = _inventoryManager.GetAllProducts();
            foreach (var kvp in allProducts) 
            {
                AddItem(kvp.Key, kvp.Value);
            }
        }

        private void ClearAllItems() 
        {
            foreach (var kvp in _spawnedItems) 
            {
                if (kvp.Value != null) 
                {
                    Destroy(kvp.Value.gameObject);
                }
            }
            _spawnedItems.Clear();
        }

        private void UpdateOrAddItem(ProductData product, int quantity) 
        {
            if (_spawnedItems.TryGetValue(product, out var existingView)) 
            {
                existingView.UpdateUnits(quantity);
            } 
            else 
            {
                // Add new view
                AddItem(product, quantity);
            }
        }

        public void AddItem(ProductData product, int quantity) 
        {
            if (product == null || _inventoryItemPrefab == null || _scrollViewContent == null) return;

            // Don't add if already exists
            if (_spawnedItems.ContainsKey(product)) 
            {
                _spawnedItems[product].UpdateUnits(quantity);
                return;
            }

            // Instantiate new inventory item view
            var itemView = Instantiate(_inventoryItemPrefab, _scrollViewContent);
            itemView.Initialize(product, OnProductSelected);
            itemView.UpdateUnits(quantity);

            _spawnedItems[product] = itemView;
        }

        public void RemoveItem(ProductData product) {
            if (product == null) return;

            if (_spawnedItems.TryGetValue(product, out var itemView)) 
            {
                if (itemView != null) {
                    Destroy(itemView.gameObject);
                }
                _spawnedItems.Remove(product);
            }
        }

        private void OnProductSelected(ProductData product) 
        {
            if (_inventoryManager == null || product == null) return;

            // Set selected product in InventoryManager for future shelf placement
            _inventoryManager.SelectedProduct = product;

            Debug.Log($"Selected product: {product.ProductName}. Walk to a shelf and press interaction key to place it.");

            // Close inventory UI
            _isViewActive = false;
            if (_inventoryPanel != null) _inventoryPanel.SetActive(false);

            Player.Instance.ShowCursor(false);
            Player.Instance.CanMove = true;
        }
    }
}
