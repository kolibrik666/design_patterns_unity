using System;
using Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HUD : Singleton<HUD>
{
    [SerializeField] private Image _interactionIcon;
    [SerializeField] private TextMeshProUGUI _moneyText;
    [SerializeField] private TextMeshProUGUI _dayText;
    [SerializeField] private TextMeshProUGUI _timeText;

    private GameManager _gameManager;

    private void OnEnable()
    {
        _gameManager = GameManager.Instance;
        _gameManager.OnMoneyChanged += UpdateMoney;
        _gameManager.OnDayChanged += UpdateDay;
        
        UpdateMoney(_gameManager.Money);
        UpdateDay(_gameManager.Day);
    }
    
    private void OnDisable()
    {
        if (_gameManager != null) {
            _gameManager.OnMoneyChanged -= UpdateMoney;
            _gameManager.OnDayChanged -= UpdateDay;
            _gameManager = null;
        }
    }

    private void UpdateDay(int day)
    {
        _dayText.text = $"Day: {day}";
    }

    private void UpdateMoney(int amount)
    {
        _moneyText.text = $"{amount}€";
    }

    public void Update() 
    {
        if (_gameManager == null) {
            _gameManager = GameManager.TryGetInstance();
            if (_gameManager == null) return;
        }

        var time = _gameManager.Time;
        var hours = Mathf.FloorToInt(time);
        var minutes = Mathf.FloorToInt((time - hours) * 60);
        _timeText.text = $"{hours:D2}:{minutes:D2}";
    }

    public void SetInteractionIcon(Sprite icon)
    {
        _interactionIcon.sprite = icon;
    }
    
    

}
