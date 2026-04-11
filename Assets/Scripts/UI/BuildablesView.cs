using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI
{
    public class BuildablesView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameData _gameData;
        [SerializeField] private BuildingController _buildingController;
        [SerializeField] private InventoryView _inventoryView;

        [Header("UI References")]
        [SerializeField] private GameObject _buildablesPanel;
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private Transform _scrollViewContent;
        [SerializeField] private BuildableItemView _buildableItemPrefab;

        private InputManager _inputManager;
        private List<BuildableItemView> _spawnedItems = new List<BuildableItemView>();
        private bool _isViewActive = false;
        private bool _itemsSpawned = false;
        
        public bool IsViewActive => _isViewActive;

        private void Start() {
            SpawnAllBuildables();
            if (_buildablesPanel != null)
                _buildablesPanel.SetActive(false);
        }

        private void OnEnable()
        {
            var input = InputManager.WaitForInstance();
            _inputManager = input.Result;

            if (!_inputManager) return;

            _inputManager.BuildingAction.performed += ToggleView;
        }

        private void OnDisable()
        {
            if (_inputManager == null) return;
            _inputManager.BuildingAction.performed -= ToggleView;
        }

        private void ToggleView(InputAction.CallbackContext _)
        {
            // Don't allow opening build menu if inventory is open
            if (!_isViewActive && _inventoryView != null && _inventoryView.IsViewActive) {
                Debug.Log("Cannot open Build Menu while Inventory is open.");
                return;
            }
            
            _isViewActive = !_isViewActive;

            if (_buildablesPanel != null)
                _buildablesPanel.SetActive(_isViewActive);

            if (_isViewActive && _scrollRect != null)
                _scrollRect.horizontalNormalizedPosition = 0f;

            Player.Instance.ShowCursor(_isViewActive);
            Player.Instance.CanMove = !_isViewActive;
        }

        private void SpawnAllBuildables()
        {
            if (_itemsSpawned) return;

            var buildableDefs = _gameData.BuildablesData;

            foreach (var def in buildableDefs)
            {
                SpawnOneBuildable(def);
            }

            _itemsSpawned = true;
        }

        private void SpawnOneBuildable(BuildableData buildableData)
        {
            if (buildableData == null) return;
            BuildableItemView itemView = Instantiate(_buildableItemPrefab, _scrollViewContent);
            itemView.Initialize(buildableData, OnBuildableSelected);
            _spawnedItems.Add(itemView);
        }

        private void OnBuildableSelected(BuildableData buildableData)
        {
            _buildingController.SetSelectedPrefab(buildableData);
            _buildingController.ToggleBuildingMode();

            _isViewActive = false;
            if (_buildablesPanel != null)
                _buildablesPanel.SetActive(false);

            Player.Instance.ShowCursor(_isViewActive);
            Player.Instance.CanMove = true;
        }
    }
}
