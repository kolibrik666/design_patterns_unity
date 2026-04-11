using Persistence;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI
{
    public class MenuView : MonoBehaviour
    {
        [SerializeField] private Button _newGameButton;
        [SerializeField] private Button _loadGameButton;
        [SerializeField] private Button _saveGameButton;
        [SerializeField] private Button _closeMenuButton;
        [SerializeField] private Button _quitButton;
        [SerializeField] private SaveFilesView _saveFilesView;
        [SerializeField] private GameObject _menuPanel;

        private void OnEnable()
        {
            _newGameButton.onClick.AddListener(OnNewGameClicked);
            _loadGameButton.onClick.AddListener(OnLoadGameClicked);
            _saveGameButton.onClick.AddListener(OnSaveGameClicked);
            if (_closeMenuButton != null)
            {
                _closeMenuButton.onClick.AddListener(OnCloseMenuClicked);
            }
            _quitButton.onClick.AddListener(OnQuitClicked);
            InputManager.Instance.MenuAction.performed += OnMenuActionPerformed;
            SetMenuState(true);
        }
        
        private void OnDisable()
        {
            _newGameButton.onClick.RemoveListener(OnNewGameClicked);
            _loadGameButton.onClick.RemoveListener(OnLoadGameClicked);
            _saveGameButton.onClick.RemoveListener(OnSaveGameClicked);
            if (_closeMenuButton != null)
            {
                _closeMenuButton.onClick.RemoveListener(OnCloseMenuClicked);
            }
            _quitButton.onClick.RemoveListener(OnQuitClicked);
            InputManager.Instance.MenuAction.performed -= OnMenuActionPerformed;
        }

        private void OnMenuActionPerformed(InputAction.CallbackContext obj)
        {
            bool isMenuActive = _menuPanel == null || !_menuPanel.activeInHierarchy;
            SetMenuState(isMenuActive);
        }
        
        private void OnNewGameClicked()
        {
            SetMenuState(false);
            PersistenceManager.Instance.NewGame();
        }

        private void OnCloseMenuClicked()
        {
            SetMenuState(false);
        }
        
        private void OnLoadGameClicked()
        {
            PersistenceManager.Instance.LoadGame(PersistenceManager.DEFAULT_SAVE_NAME);
        }
        
        private void OnSaveGameClicked()
        {
            PersistenceManager.Instance.SaveGame();
        }
        
        private void OnQuitClicked()
        {
            Application.Quit();
        }

        private void SetMenuState(bool isMenuActive)
        {
            if (_menuPanel != null)
            {
                _menuPanel.SetActive(isMenuActive);
            }

            ApplyMenuState(isMenuActive);
        }

        private void ApplyMenuState(bool isMenuActive)
        {
            if (Player.HasInstance) {
                Player.Instance.ShowCursor(isMenuActive);
                Player.Instance.CanMove = !isMenuActive;
                return;
            }
            
            Cursor.lockState = isMenuActive ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = isMenuActive;
        }
    }
}
