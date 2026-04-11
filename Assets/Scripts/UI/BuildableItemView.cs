using System;
using Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class BuildableItemView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image _iconImage;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private TextMeshProUGUI _moneyText;
        [SerializeField] private Button _selectButton;

        private BuildableData _buildableData;
        private Action<BuildableData> _onBuildableSelected;
        private GameManager _gameManager;

        public void Initialize(BuildableData buildableData, Action<BuildableData> onBuildableSelected)
        {
            _buildableData = buildableData;
            _onBuildableSelected = onBuildableSelected;

            if (_iconImage != null && _buildableData.Sprite != null)
            {
                _iconImage.sprite = _buildableData.Sprite;
            }

            if (_nameText != null)
            {
                _nameText.text = _buildableData.Name;
            }
            
            if (_moneyText != null)
            {
                _moneyText.text = $"{_buildableData.Price}€";
            }
        
            if (_selectButton != null)
            {
                _selectButton.onClick.RemoveAllListeners();
                _selectButton.onClick.AddListener(OnButtonClicked);
            }
            
            _gameManager = GameManager.Instance;
            _gameManager.OnMoneyChanged += UpdateButtonState;
            UpdateButtonState(_gameManager.Money);
        }

        private void UpdateButtonState(int money)
        {
            if (_selectButton == null || _buildableData == null) return;
            _selectButton.interactable = money >= _buildableData.Price;
        }

        private void OnButtonClicked()
        {
            _onBuildableSelected?.Invoke(_buildableData);
        }

        private void OnDestroy()
        {
            if (_selectButton != null)
            {
                _selectButton.onClick.RemoveAllListeners();
            }

            if (_gameManager != null) {
                _gameManager.OnMoneyChanged -= UpdateButtonState;
                _gameManager = null;
            }
        }
    }
}
