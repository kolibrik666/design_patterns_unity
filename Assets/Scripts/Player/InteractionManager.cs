using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class InteractionManager : PersistentSingleton<InteractionManager>
{
    [SerializeField] private GameData _gameData;
    
    private Player _player;
    private IInteractable _currentInteractable;
    private Camera _camera;
    private InputManager _inputManager;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
		SceneManager.sceneUnloaded += OnSceneUnloaded;
        GridManager.Instance.OnObjectRemoved += ResetInteractable;
    }
    
    private void OnSceneLoaded(Scene arg0, LoadSceneMode arg1)
    {
        _player = Player.WaitForInstance().Result;
        _inputManager = InputManager.WaitForInstance().Result;
        _inputManager.InteractAction.performed += HandleInteractionInput;
    }

	private void OnSceneUnloaded(Scene arg0)
	{
		_currentInteractable = null;
        _inputManager.InteractAction.performed -= HandleInteractionInput;
	}

    private void OnDestroy()
    {
        GridManager.Instance.OnObjectRemoved -= ResetInteractable;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    private void Update()
    {
        if (!_player.CanInteract || !_player) return;
        HandleInteractionCheck();
    }

    private void HandleInteractionCheck()
    {
        if (Physics.Raycast(_player.CameraController.Camera.ViewportPointToRay(_gameData.InteractionRayPoint), out RaycastHit hit, _gameData.InteractionRaycastRange))
        {
            if (hit.collider.gameObject.layer != 9) return;
            if (hit.collider.TryGetComponent(out IInteractable newInteractable))
            {
                if (_currentInteractable != null && _currentInteractable != newInteractable)
                {
                    _currentInteractable.OnLoseFocus();
                }
                
                _currentInteractable = newInteractable;
                _currentInteractable.OnFocus();
                HUD.Instance.SetInteractionIcon(_gameData.UIData.CanInteractDot);
            }
            else ResetInteraction();
        }
        else ResetInteraction();
    }
    
    private void ResetInteractable(IBuildable buildable)
    {
        if (buildable.GameObject.layer != 9) return;
        if (_currentInteractable != null && buildable.GameObject.GetInstanceID() == _currentInteractable.gameObject.GetInstanceID()) ResetInteraction();
    }
    
    private void ResetInteraction()
    {
        if (_currentInteractable != null)
        {
            _currentInteractable.OnLoseFocus();
            _currentInteractable = null;
        }
        HUD.Instance.SetInteractionIcon(_gameData.UIData.Dot);
    }

    private void HandleInteractionInput(InputAction.CallbackContext _)
    {
        _currentInteractable?.OnInteract();
    }
}
