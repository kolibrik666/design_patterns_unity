using System;
using Commands;
using Persistence;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : Singleton<InputManager>
{
    [Header("Input Actions")]
    [SerializeField] private InputActionAsset _inputActionAsset;
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private InputActionReference _lookAction;
    [SerializeField] private InputActionReference _jumpAction;
    [SerializeField] private InputActionReference _runAction;
    [SerializeField] private InputActionReference _interactAction;

	[SerializeField] private InputActionReference _saveGameAction;
    [SerializeField] private InputActionReference _loadGameAction;
    
    [SerializeField] private InputActionReference _inventoryAction;
    [SerializeField] private InputActionReference _menuAction;
    
    [SerializeField] private InputActionReference _buildingAction;
    [SerializeField] private InputActionReference _buildingRotateAction;
    [SerializeField] private InputActionReference _buildingPlaceAction;
    [SerializeField] private InputActionReference _buildingRemoveAction;
    [SerializeField] private InputActionReference _buildingUndoAction;
    
    public InputAction InventoryAction => _inventoryAction.action;
    public InputAction MenuAction => _menuAction.action;
    public InputAction BuildingAction => _buildingAction.action;
    public InputAction BuildingRotateAction => _buildingRotateAction.action;
    public InputAction BuildingPlaceAction => _buildingPlaceAction.action;
    public InputAction BuildingRemoveAction => _buildingRemoveAction.action;
    public InputAction BuildingUndoAction => _buildingUndoAction.action;
    public InputAction InteractAction => _interactAction.action;
    public Vector2 MoveInput => _moveAction.action.ReadValue<Vector2>();
    public Vector2 LookInput => _lookAction.action.ReadValue<Vector2>();
    public bool IsRunning => _runAction.action.IsPressed();
    
    public event Action JumpAction;
    
    void OnEnable()
    {
        if (_inputActionAsset == null) return;
        _moveAction.action.Enable();
        _jumpAction.action.Enable();
        _runAction.action.Enable();
		_saveGameAction.action.Enable();
        _loadGameAction.action.Enable();
        _interactAction.action.Enable();
        _inventoryAction.action.Enable();
        _menuAction.action.Enable();
        _buildingAction.action.Enable();
        _buildingRotateAction.action.Enable();
        _buildingPlaceAction.action.Enable();
        _buildingRemoveAction.action.Enable();
        _buildingUndoAction.action.Enable();

        _jumpAction.action.performed += Jumped;
        _saveGameAction.action.performed += SaveGame;
        _loadGameAction.action.performed += LoadGame;
    }
    
    void OnDestroy()
    {
        if (!_inputActionAsset) return;
        _moveAction.action.Disable();
        _jumpAction.action.Disable();
        _runAction.action.Disable();
        _interactAction.action.Disable();
		_saveGameAction.action.Disable();
        _loadGameAction.action.Disable();
        _inventoryAction.action.Disable();
        _menuAction.action.Disable();
        _buildingAction.action.Disable();
        _buildingRotateAction.action.Disable();
        _buildingPlaceAction.action.Disable();
        _buildingRemoveAction.action.Disable();
        _buildingUndoAction.action.Disable();
        
        _jumpAction.action.performed -= Jumped;
        _saveGameAction.action.performed -= SaveGame;
        _loadGameAction.action.performed -= LoadGame;
    }
    
    private void Jumped(InputAction.CallbackContext context) => JumpAction?.Invoke();
    
    private void SaveGame(InputAction.CallbackContext context) {
        var saveCommand = new SaveGameCommand();
        CommandManager.Instance.ExecuteCommand(saveCommand);
    }
    
    private void LoadGame(InputAction.CallbackContext context) {
        var loadCommand = new LoadGameCommand(PersistenceManager.Instance.GameStateData.Name);
        CommandManager.Instance.ExecuteCommand(loadCommand);
    }

}
