using System;
using Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Managers 
{
    public class GameManager : Singleton<GameManager>, IPreSave, IBind<GameManagerData> 
    {
        [field: SerializeField] public SerializableGuid Id { get; set; }
        
        [Header("Game State")]
        [SerializeField] private int _money = 8000;
        [SerializeField] private int _day = 1;
        [SerializeField] private float _time = 8f;

        private GameManagerData _gameManagerData = new();
        public GameManagerData GameManagerData => _gameManagerData;

        private float _timeSpeed = 1f;
        private readonly float _hoursPerDay = 24f;
        private readonly float _minutesPerHour = 60f;
        
        public int Money => _money;
        public int Day => _day;
        public float Time => _time;
        
        public event Action<int> OnMoneyChanged;
        public event Action<int> OnDayChanged;
        

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        public void OnDestroy() 
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) 
        {
            if (scene.name == "Menu") return;
            
            _gameManagerData ??= new GameManagerData();

            if (_gameManagerData.Id == default) {
                _gameManagerData.Id = SerializableGuid.NewGuid();
            }
        }
        
        private void Update() 
        {
            UpdateTime();
        }
        
        private void UpdateTime() 
        {
            float timeIncrement = _timeSpeed * UnityEngine.Time.deltaTime / _minutesPerHour;
            _time += timeIncrement;
            
            if (_time >= _hoursPerDay) 
            {
                _time = 0f;
                _day++;
                OnDayChanged?.Invoke(_day);
            }
        }
        
        public void AddMoney(int amount) 
        {
            if (amount < 0) 
            {
                Debug.LogWarning("Use RemoveMoney() for negative amounts");
                return;
            }
            
            _money += amount;
            OnMoneyChanged?.Invoke(_money);
        }
        
        public bool RemoveMoney(int amount) 
        {
            if (amount < 0) {
                Debug.LogWarning("Amount cannot be negative");
                return false;
            }
            
            if (_money < amount) {
                Debug.LogWarning($"Insufficient funds. Required: ${amount}, Available: ${_money}");
                return false;
            }
            
            _money -= amount;
            OnMoneyChanged?.Invoke(_money);
            return true;
        }
        
        public bool HasMoney(int amount) 
        {
            return _money >= amount;
        }
        
        public void SetDay(int day) 
        {
            _day = Mathf.Max(1, day);
            OnDayChanged?.Invoke(_day);
        }

        public void SetTime(float time) 
        {
            _time = Mathf.Clamp(time, 0f, _hoursPerDay);
        }
        
        public void SetTimeSpeed(float speed) 
        {
            _timeSpeed = Mathf.Max(0, speed);
        }

        public void PreSaveData() 
        {
            _gameManagerData.Money = _money;
            _gameManagerData.Day = _day;
            _gameManagerData.Time = _time;
        }

        public void Bind(GameManagerData data) 
        {
            if (data == null) {
                Debug.LogWarning("GameManager.Bind received null data, keeping current runtime values.");
                return;
            }
            
            _gameManagerData = data;
            _money = data.Money;
            _day = data.Day;
            _time = data.Time;
            
            OnMoneyChanged?.Invoke(_money);
            OnDayChanged?.Invoke(_day);
        }
    }
}
