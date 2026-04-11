using System.Collections.Generic;
using System.Linq;
using Commands;
using Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class SaveFilesView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject _viewPanel;
        [SerializeField] private SavedItemButton[] _savedItemButtons;
        [SerializeField] private TMP_InputField _saveNameInputField;
        [SerializeField] private Button _saveButton;
        [SerializeField] private Button _loadButton;
        [SerializeField] private Button _closeButton;
        
        [Header("Button Labels")]
        [SerializeField] private TextMeshProUGUI _saveButtonText;
        
        private SavedItemButton _selectedButton;
        private bool _isSaveMode;
        
        void Awake()
        {
            _saveButton.onClick.AddListener(OnSaveButtonClicked);
            _loadButton.onClick.AddListener(OnLoadButtonClicked);
            _closeButton.onClick.AddListener(CloseView);
            _saveNameInputField.onValueChanged.AddListener(OnInputFieldChanged);
            
            foreach (var button in _savedItemButtons)
            {
                button.OnButtonClicked += OnSavedItemSelected;
            }
            
            CloseView();
        }
        
        void OnDestroy()
        {
            _saveButton.onClick.RemoveListener(OnSaveButtonClicked);
            _loadButton.onClick.RemoveListener(OnLoadButtonClicked);
            _closeButton.onClick.RemoveListener(CloseView);
            _saveNameInputField.onValueChanged.RemoveListener(OnInputFieldChanged);
            
            foreach (var button in _savedItemButtons)
            {
                button.OnButtonClicked -= OnSavedItemSelected;
            }
        }
        
        public void OpenSaveView()
        {
            _isSaveMode = true;
            _viewPanel.SetActive(true);
            
            _loadButton.gameObject.SetActive(false);
            _saveButton.gameObject.SetActive(true);
            _saveButton.interactable = false;
            _saveNameInputField.gameObject.SetActive(true);
            _saveNameInputField.text = "";
            
            RefreshSaveFilesList();
            DeselectAll();
            UpdateSaveButtonLabel();
        }
        
        public void OpenLoadView()
        {
            _isSaveMode = false;
            _viewPanel.SetActive(true);
            
            _saveButton.gameObject.SetActive(false);
            _loadButton.gameObject.SetActive(true);
            _loadButton.interactable = false;
            _saveNameInputField.gameObject.SetActive(false);
            
            RefreshSaveFilesList();
            DeselectAll();
        }
        
        public void CloseView()
        {
            _viewPanel.SetActive(false);
            DeselectAll();
            _saveNameInputField.text = "";
        }
        
        private void RefreshSaveFilesList()
        {
        }
        
        private void OnSavedItemSelected(SavedItemButton button)
        {
            DeselectAll();
            
            _selectedButton = button;
            button.SetSelected(true);
            
            if (_isSaveMode)
            {
                _saveNameInputField.SetTextWithoutNotify(button.SaveName);
                _saveButton.interactable = !string.IsNullOrWhiteSpace(_saveNameInputField.text);
                UpdateSaveButtonLabel();
            }
            else
            {
                _loadButton.interactable = !button.IsEmpty;
            }
        }
        
        private void OnInputFieldChanged(string text)
        {
            if (!_isSaveMode) return;
            
            _saveButton.interactable = !string.IsNullOrWhiteSpace(text);
            
            if (_selectedButton != null && text != _selectedButton.SaveName)
            {
                DeselectAll();
            }
            
            UpdateSaveButtonLabel();
        }
        
        private void UpdateSaveButtonLabel()
        {
            if (_selectedButton != null && !_selectedButton.IsEmpty && !string.IsNullOrWhiteSpace(_saveNameInputField.text) && 
                _saveNameInputField.text == _selectedButton.SaveName)
            {
                _saveButtonText.text = "SAVE GAME (OVERWRITE)";
            }
            else
            {
                _saveButtonText.text = "SAVE GAME";
            }
        }
        
        private void OnSaveButtonClicked()
        {
            if (string.IsNullOrWhiteSpace(_saveNameInputField.text))
            {
                Debug.LogWarning("Cannot save: Save name is empty");
                return;
            }
            
            string saveName = _saveNameInputField.text.Trim();
            bool isOverwrite = _selectedButton != null && !_selectedButton.IsEmpty && saveName == _selectedButton.SaveName;
            
            var saveCommand = new SaveGameCommand(saveName, isOverwrite);
            CommandManager.Instance.ExecuteCommand(saveCommand);
            
            Debug.Log($"Game saved as '{saveName}' (Overwrite: {isOverwrite})");
            
            CloseView();
        }
        
        private void OnLoadButtonClicked()
        {
            if (_selectedButton == null)
            {
                Debug.LogWarning("Cannot load: No save file selected");
                return;
            }
            
            var loadCommand = new LoadGameCommand(_selectedButton.SaveName);
            CommandManager.Instance.ExecuteCommand(loadCommand);
            
            Debug.Log($"Loading game '{_selectedButton.SaveName}'");
            
            CloseView();
        }
        
        private void DeselectAll()
        {
            _selectedButton = null;
            
            foreach (var button in _savedItemButtons)
            {
                button.SetSelected(false);
            }
        }
    }
}
