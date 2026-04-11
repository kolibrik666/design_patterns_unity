using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class InventoryItemView : MonoBehaviour {
        [Header("UI References")]
        [SerializeField] private Image _iconImage;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private TextMeshProUGUI _unitsText;
        [SerializeField] private TextMeshProUGUI _moneyPerUnitText;
        [SerializeField] private Button _selectButton;

        private ProductData _productData;
        private Action<ProductData> _onProductDataSelected;

        public void Initialize(ProductData productDataData, Action<ProductData> onProductDataSelected)
        {
            _productData = productDataData;
            _onProductDataSelected = onProductDataSelected;

            if (_iconImage && _productData.Sprite) {
                _iconImage.sprite = _productData.Sprite;
            }

            if (_nameText) {
                _nameText.text = _productData.ProductName;
            }

            if (_moneyPerUnitText) {
                _moneyPerUnitText.text = $"${_productData.Price:0.00} / unit";
            }

            if (_selectButton) {
                _selectButton.onClick.RemoveAllListeners();
                _selectButton.onClick.AddListener(OnButtonClicked);
            }
        }
    
        public void UpdateUnits(int units)
        {
            if (_unitsText) {
                _unitsText.text = $"{units} units";
            }
        }

        private void OnButtonClicked()
        {
            _onProductDataSelected?.Invoke(_productData);
        }

        private void OnDestroy()
        {
            if (_selectButton != null) {
                _selectButton.onClick.RemoveAllListeners();
            }
        }
    }
}
