using System;
using Managers;
using Reflex.Attributes;
using UnityEngine;
using UnityEngine.InputSystem;

public class BuildingController : MonoBehaviour
{
    [SerializeField] private GameData _gameData;
    [SerializeField] private LayerMask _groundLayer = 1;
    [SerializeField] private Material _validPlacementMaterial;
    [SerializeField] private Material _invalidPlacementMaterial;
    private BuildableData _selectedBuildable;

    private Player _player;
    private InputManager _inputManager;
    
    private GameObject _currentPreview;
    private BuildableRotation _currentRotation = BuildableRotation.North;
    private bool _isBuildingMode = false;

    private void OnEnable()
    {
        var input = InputManager.WaitForInstance();
        _inputManager = input.Result;
        
        if (!_inputManager) return;
        
        _inputManager.BuildingAction.performed += HandleBuildingAction;
        _inputManager.BuildingPlaceAction.performed += TryPlaceObject;
        _inputManager.BuildingRemoveAction.performed += TryRemoveObject;
        _inputManager.BuildingRotateAction.performed += TryRotateObject;
        _inputManager.BuildingUndoAction.performed += UndoLastAction;
    }

    private void OnDisable()
    {
        if (_inputManager == null) return;
        
        _inputManager.BuildingAction.performed -= HandleBuildingAction;
        _inputManager.BuildingPlaceAction.performed -= TryPlaceObject;
        _inputManager.BuildingRemoveAction.performed -= TryRemoveObject;
        _inputManager.BuildingRotateAction.performed -= TryRotateObject;
        _inputManager.BuildingUndoAction.performed -= UndoLastAction;
        
        DestroyPreview();
    }

    private void Update()
    {
        if (_isBuildingMode && _selectedBuildable)
        {
            UpdatePreview();
        }
    }

    private void UpdatePreview()
    {
        Vector2Int gridPosition = GetMouseGridPosition();
        
        if (gridPosition == new Vector2Int(-1, -1))
        {
            if (_currentPreview) _currentPreview.SetActive(false);
            return;
        }

        CreateOrUpdatePreview(gridPosition);
    }

    private Vector2Int GetMouseGridPosition()
    {
        Ray ray = Player.Instance.CameraController.Camera.ScreenPointToRay(Mouse.current.position.ReadValue());
        
        if (Physics.Raycast(ray, out RaycastHit hit, _gameData.BuildableRaycastRange, _groundLayer))
        {
            return GridManager.Instance.WorldToGridPosition(hit.point);
        }

        return new Vector2Int(-1, -1);
    }

    private void CreateOrUpdatePreview(Vector2Int gridPosition)
    {
        if (!_currentPreview)
        {
            _currentPreview = Instantiate(_selectedBuildable.BuildablePrefab.GameObject);
            // Make it a preview (disable colliders and buildable scripts)
            Collider[] colliders = _currentPreview.GetComponentsInChildren<Collider>();
            foreach (Collider col in colliders)
            {
                col.enabled = false;
            }
            BuildableObject[] buildableScripts = _currentPreview.GetComponentsInChildren<BuildableObject>();
            foreach (BuildableObject script in buildableScripts)
            {
                script.enabled = false;
            }
        }

        _currentPreview.SetActive(true);
        Vector3 worldPosition = GridManager.Instance.GridToWorldPosition(gridPosition);
        _currentPreview.transform.position = worldPosition;
        _currentPreview.transform.rotation = Quaternion.Euler(_currentRotation.ToEulerAngles());

        // Update preview material based on placement validity
        bool canPlace = GridManager.Instance.CanPlaceObject(_selectedBuildable.BuildablePrefab, gridPosition, _currentRotation);
        Material previewMaterial = canPlace ? _validPlacementMaterial : _invalidPlacementMaterial;
        
        Renderer[] renderers = _currentPreview.GetComponentsInChildren<Renderer>();
        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = previewMaterial;
            }
            renderer.materials = materials;
        }
    }
    
    private void HandleBuildingAction(InputAction.CallbackContext _)
    {
        if (_isBuildingMode)
        {
            ToggleBuildingMode();
        }
    }
    
    public void ToggleBuildingMode()
    {
        _isBuildingMode = !_isBuildingMode;
        if (!_isBuildingMode) DestroyPreview();
    }
    
    private void TryRotateObject(InputAction.CallbackContext _)
    {
        if (_selectedBuildable && _selectedBuildable.CanRotate)
        {
            _currentRotation = _currentRotation.GetNext();
            if (_currentPreview != null)
            {
                _currentPreview.transform.rotation = Quaternion.Euler(_currentRotation.ToEulerAngles());
            }
        }
    }

    private void TryPlaceObject(InputAction.CallbackContext _)
    {
        if (!_selectedBuildable || !_isBuildingMode) return;

        Vector2Int gridPosition = GetMouseGridPosition();
        if (gridPosition == new Vector2Int(-1, -1)) return;

        if (GridManager.Instance.CanPlaceObject(_selectedBuildable.BuildablePrefab, gridPosition, _currentRotation))
        {
            GameObject newObject = _gameData.BuildingsFactory.CreateBuilding(_selectedBuildable, gridPosition, _currentRotation);
            BuildableObject buildable = newObject.GetComponent<BuildableObject>();
            
            PlaceBuildableCommand command = new PlaceBuildableCommand(buildable, gridPosition, _currentRotation, GridManager.Instance, _selectedBuildable);
            CommandManager.Instance.ExecuteCommand(command);
        }
    }

    private void TryRemoveObject(InputAction.CallbackContext _)
    {
        if (!_isBuildingMode) return;
        
        // TODO: Add a confirmation dialog before removing
        
        Vector2Int gridPosition = GetMouseGridPosition();
        if (gridPosition == new Vector2Int(-1, -1)) return;

        IBuildable buildable = GridManager.Instance.GetObjectAtPosition(gridPosition);
        if (buildable != null)
        {
            
            RemoveBuildableCommand command = new RemoveBuildableCommand(buildable, GridManager.Instance);
            CommandManager.Instance.ExecuteCommand(command);
        }
    }
    
    private void UndoLastAction(InputAction.CallbackContext _)
    {
        CommandManager.Instance.Undo();
    }

    private void DestroyPreview()
    {
        if (_currentPreview != null)
        {
            Destroy(_currentPreview);
            _currentPreview = null;
        }
    }

    public void SetSelectedPrefab(BuildableData buildable)
    {
        _selectedBuildable = buildable;
        _currentRotation = BuildableRotation.North;
        DestroyPreview();
    }
}