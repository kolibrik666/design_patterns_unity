using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SavedItemButton : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _saveNameText;
    [SerializeField] private Button _button;
    [SerializeField] private GameObject _selectedIndicator;
    
    private string _saveName;
    public string SaveName => _saveName;
    
    public bool IsEmpty { get; private set; }
    
    public event Action<SavedItemButton> OnButtonClicked;
    
    void Awake()
    {
        _button.onClick.AddListener(HandleClick);
        _selectedIndicator.SetActive(false);
    }
    
    void OnDestroy()
    {
        _button.onClick.RemoveListener(HandleClick);
    }
    
    public void Initialize(string saveName, bool isEmpty = false)
    {
        _saveName = saveName;
        IsEmpty = isEmpty;
        _saveNameText.text = isEmpty ? "- EMPTY -" : saveName;
        gameObject.SetActive(true);
    }
    
    public void SetSelected(bool selected)
    {
        _selectedIndicator.SetActive(selected);
    }
    
    public void Hide()
    {
        gameObject.SetActive(false);
    }
    
    private void HandleClick()
    {
        OnButtonClicked?.Invoke(this);
    }
}
