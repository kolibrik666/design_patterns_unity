using System;
using System.Collections.Generic;
using System.Linq;

using Flyweight;
using Managers;
using Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NPCLifecycleManager : PersistentSingleton<NPCLifecycleManager>, IPreSave, IBind<NpcWorldStateData>
{
    [Serializable]
    private class LiveNpcHandle
    {
        public NpcPersonData PersonData;
        public NpcCustomerFlyweight Actor;
        public NpcContext Context;
        public NPCStateMachine StateMachine;
        public float InvisibleTime;
    }

    [field: SerializeField] public SerializableGuid Id { get; set; }

    [Header("NPC Setup")]
    [SerializeField] private GameData _gameData;
    [SerializeField] private NPCSimulationManager _simulationManager;
    [SerializeField] private List<NPCVisualProfile> _visualProfiles = new();
    [SerializeField] private List<NpcWaypoint> _waypoints = new();
    [SerializeField] private List<NpcCheckoutPoint> _checkoutPoints = new();

    [Header("Population")]
    [SerializeField] private int _initialPopulation = 24;
    [SerializeField] private int _baseWorldSeed = 1337;
    [SerializeField] private int _dailyBudgetIncome = 20;

    [Header("Live Mode")]
    [SerializeField] private int _maxLiveNpcs = 12;
    [SerializeField] private int _softMaxLiveNpcs = 4;
    [SerializeField] private int _minimumLiveNpcs = 1;
    [SerializeField] private Vector2Int _spawnBatchRange = new Vector2Int(1, 4);
    [SerializeField] private float _liveEvaluationInterval = 0.5f;
    [SerializeField] private Vector2 _spawnIntervalRangeSeconds = new Vector2(8f, 18f);
    [SerializeField] private float _despawnWhenInvisibleAfterSeconds = 6f;
    [SerializeField] private float _checkoutServiceDuration = 3f;

    private readonly Dictionary<SerializableGuid, LiveNpcHandle> _liveNpcs = new();
    private readonly Dictionary<NpcAgeGroup, NPCVisualProfile> _profileByAge = new();

    private NpcWorldStateData _npcWorldStateData = new();

    private float _liveEvaluationTimer;
    private float _spawnWaveCountdown;
    private bool _isGameManagerHooked;
    private bool _missingSimulationManagerLogged;

    private readonly string[] _firstNames =
    {
        "Alex", "Mia", "Noah", "Liam", "Olivia", "Ema", "Jakub", "Nina", "Marek", "Sofia",
        "Lucas", "Emma", "Eli", "Anna", "Matej", "Lena", "Daniel", "Eva", "Adam", "Viktoria"
    };

    private readonly string[] _lastNames =
    {
        "Kovac", "Muller", "Smith", "Novak", "Horvath", "Urban", "Kral", "Svoboda", "Fischer", "Weiss"
    };

    public NpcWorldStateData NpcWorldStateData => _npcWorldStateData;
    public float CheckoutServiceDuration => _checkoutServiceDuration;

    public override void Awake()
    {
        base.Awake();

        if (Id == default)
        {
            Id = SerializableGuid.NewGuid();
        }

        BuildProfileLookup();
        EnsureSimulationManager();
        RefreshSceneReferences();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryHookGameManager();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnhookGameManager();
    }

    private void Update()
    {
        TryHookGameManager();

        if (!GameManager.HasInstance)
        {
            return;
        }

        if (SceneManager.GetActiveScene().name == "Menu")
        {
            return;
        }

        EnsureSimulationManager();
        if (_simulationManager == null)
        {
            if (!_missingSimulationManagerLogged)
            {
                Debug.LogError("NPCSimulationManager is missing. NPC lifecycle update is paused.");
                _missingSimulationManagerLogged = true;
            }

            return;
        }

        int currentDay = GameManager.Instance.Day;
        float currentTime = GameManager.Instance.Time;

        _simulationManager.TickSimulatedNpcs(_npcWorldStateData.Npcs, currentDay, currentTime);

        _liveEvaluationTimer += Time.deltaTime;
        _spawnWaveCountdown -= Time.deltaTime;

        if (_liveEvaluationTimer >= _liveEvaluationInterval)
        {
            _liveEvaluationTimer = 0f;
            EvaluateLiveModeTransitions(currentDay, currentTime);
        }

        if (_liveNpcs.Count < GetEffectiveMinimumLive())
        {
            EvaluateLiveModeTransitions(currentDay, currentTime);
        }

        UpdateLiveNpcs(currentDay, currentTime);

        _npcWorldStateData.LastSimulationDay = _simulationManager.LastSimulationDay;
        _npcWorldStateData.LastSimulationHour = _simulationManager.LastSimulationHour;
    }

    public void Bind(NpcWorldStateData data)
    {
        GetRuntimeTime(out int currentDay, out float currentTime);
        DespawnAllLiveNpcs(currentDay, currentTime);

        _npcWorldStateData = data ?? new NpcWorldStateData { Id = Id, Npcs = new List<NpcPersonData>() };
        _npcWorldStateData.Npcs ??= new List<NpcPersonData>();

        if (_npcWorldStateData.Id == default)
        {
            _npcWorldStateData.Id = Id;
        }

        if (Id == default)
        {
            Id = _npcWorldStateData.Id;
        }

        EnsurePopulationInitialized();
        EnsureUniqueDisplayNames();
        _liveEvaluationTimer = 0f;
        _spawnWaveCountdown = 0f;

        if (GameManager.HasInstance)
        {
            SyncDailyPlans(GameManager.Instance.Day);

            EnsureSimulationManager();
            _simulationManager?.InitializeClock(_npcWorldStateData.LastSimulationDay, _npcWorldStateData.LastSimulationHour);
        }
    }

    public void PreSaveData()
    {
        if (_npcWorldStateData == null)
        {
            return;
        }

        _npcWorldStateData.Id = Id;
        _npcWorldStateData.Npcs ??= new List<NpcPersonData>();

        int currentDay = GameManager.HasInstance ? GameManager.Instance.Day : _npcWorldStateData.LastSimulationDay;
        float currentTime = GameManager.HasInstance ? GameManager.Instance.Time : _npcWorldStateData.LastSimulationHour;

        foreach (LiveNpcHandle handle in _liveNpcs.Values)
        {
            if (handle?.PersonData == null)
            {
                continue;
            }

            handle.PersonData.LastSimulatedDay = currentDay;
            handle.PersonData.LastSimulatedHour = currentTime;
        }

        _npcWorldStateData.LastSimulationDay = _simulationManager != null ? _simulationManager.LastSimulationDay : currentDay;
        _npcWorldStateData.LastSimulationHour = _simulationManager != null ? _simulationManager.LastSimulationHour : currentTime;
    }

    public bool TryGetShoppingTarget(NpcPersonData personData, out ProductData targetProduct, out Transform shelfTransform)
    {
        targetProduct = null;
        shelfTransform = null;

        if (personData == null || !BuildManager.HasInstance)
        {
            return false;
        }

        BuildManager buildManager = BuildManager.Instance;
        List<ProductData> primaryCandidates = GetShuffledProductCandidates(buildManager?.AvainableProducts);
        if (TryResolveTargetFromCandidates(personData, primaryCandidates, buildManager, out targetProduct, out shelfTransform))
        {
            return true;
        }

        List<ProductData> fallbackCandidates = GetShuffledProductCandidates(_gameData != null ? _gameData.ProductsData : null);
        return TryResolveTargetFromCandidates(personData, fallbackCandidates, buildManager, out targetProduct, out shelfTransform);
    }

    private static List<ProductData> GetShuffledProductCandidates(IReadOnlyCollection<ProductData> source)
    {
        var result = new List<ProductData>();
        if (source == null || source.Count == 0)
        {
            return result;
        }

        foreach (ProductData product in source)
        {
            if (product == null || result.Contains(product))
            {
                continue;
            }

            result.Add(product);
        }

        for (int i = result.Count - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            ProductData current = result[i];
            result[i] = result[swapIndex];
            result[swapIndex] = current;
        }

        return result;
    }

    private static bool TryResolveTargetFromCandidates(
        NpcPersonData personData,
        IReadOnlyList<ProductData> candidates,
        BuildManager buildManager,
        out ProductData targetProduct,
        out Transform shelfTransform)
    {
        targetProduct = null;
        shelfTransform = null;

        if (personData == null || candidates == null || buildManager == null)
        {
            return false;
        }

        for (int i = 0; i < candidates.Count; i++)
        {
            ProductData candidate = candidates[i];
            if (candidate == null || !CanAffordAtLeastOne(personData, candidate))
            {
                continue;
            }

            Transform shelf = TryGetShelfForProduct(buildManager, candidate);
            if (shelf == null)
            {
                continue;
            }

            targetProduct = candidate;
            shelfTransform = shelf;
            return true;
        }

        return false;
    }

    private static Transform TryGetShelfForProduct(BuildManager buildManager, ProductData productData)
    {
        if (buildManager == null || productData == null)
        {
            return null;
        }

        try
        {
            return buildManager.CanGetProduct(productData);
        }
        catch (MissingReferenceException)
        {
            return null;
        }
    }

    public bool TryEnterCheckoutQueue(SerializableGuid npcId, out NpcCheckoutPoint checkoutPoint, out int slotIndex, out Vector3 queuePosition)
    {
        checkoutPoint = null;
        slotIndex = -1;
        queuePosition = Vector3.zero;

        EnsureCheckoutPointsAvailable();

        if (_checkoutPoints == null || _checkoutPoints.Count == 0)
        {
            return false;
        }

        var skipped = new HashSet<NpcCheckoutPoint>();

        while (skipped.Count < _checkoutPoints.Count)
        {
            NpcCheckoutPoint bestCandidate = null;
            int bestQueueCount = int.MaxValue;

            for (int i = 0; i < _checkoutPoints.Count; i++)
            {
                NpcCheckoutPoint candidate = _checkoutPoints[i];
                if (candidate == null || skipped.Contains(candidate))
                {
                    continue;
                }

                int candidateQueueCount = candidate.QueueCount;
                if (candidateQueueCount >= bestQueueCount)
                {
                    continue;
                }

                bestQueueCount = candidateQueueCount;
                bestCandidate = candidate;
            }

            if (bestCandidate == null)
            {
                break;
            }

            if (bestCandidate.TryReserveSlot(npcId, out int localSlotIndex, out Vector3 localPosition))
            {
                checkoutPoint = bestCandidate;
                slotIndex = localSlotIndex;
                queuePosition = localPosition;
                return true;
            }

            skipped.Add(bestCandidate);
        }

        return false;
    }

    public void ReleaseCheckoutQueueSlot(SerializableGuid npcId, NpcCheckoutPoint checkoutPoint)
    {
        if (checkoutPoint == null)
        {
            return;
        }

        checkoutPoint.ReleaseSlot(npcId);
    }

    public bool TryGetCheckoutApproachPosition(out Vector3 position)
    {
        position = Vector3.zero;

        EnsureCheckoutPointsAvailable();
        if (_checkoutPoints == null || _checkoutPoints.Count == 0)
        {
            return false;
        }

        NpcCheckoutPoint bestCandidate = null;
        int bestQueueCount = int.MaxValue;

        for (int i = 0; i < _checkoutPoints.Count; i++)
        {
            NpcCheckoutPoint candidate = _checkoutPoints[i];
            if (candidate == null)
            {
                continue;
            }

            int candidateQueueCount = candidate.QueueCount;
            if (candidateQueueCount >= bestQueueCount)
            {
                continue;
            }

            bestQueueCount = candidateQueueCount;
            bestCandidate = candidate;
        }

        if (bestCandidate == null)
        {
            return false;
        }

        position = bestCandidate.transform.position;
        return true;
    }

    public Vector3 GetRandomWaypoint(NpcWaypointType waypointType, Vector3 fallback)
    {
        EnsureWaypointsAvailable();

        if (_waypoints == null || _waypoints.Count == 0)
        {
            return fallback;
        }

        List<NpcWaypoint> candidates = _waypoints
            .Where(waypoint => waypoint != null && waypoint.PointType == waypointType)
            .ToList();

        if (candidates.Count == 0)
        {
            return fallback;
        }

        int randomIndex = UnityEngine.Random.Range(0, candidates.Count);
        return candidates[randomIndex].transform.position;
    }

    public Vector3 GetClosestWaypoint(NpcWaypointType waypointType, Vector3 targetPoint, Vector3 fallback)
    {
        EnsureWaypointsAvailable();

        if (_waypoints == null || _waypoints.Count == 0)
        {
            return fallback;
        }

        float bestDistance = float.MaxValue;
        Vector3 bestPoint = fallback;

        for (int i = 0; i < _waypoints.Count; i++)
        {
            NpcWaypoint waypoint = _waypoints[i];
            if (waypoint == null || waypoint.PointType != waypointType)
            {
                continue;
            }

            float sqrDistance = (waypoint.transform.position - targetPoint).sqrMagnitude;
            if (sqrDistance >= bestDistance)
            {
                continue;
            }

            bestDistance = sqrDistance;
            bestPoint = waypoint.transform.position;
        }

        return bestDistance < float.MaxValue ? bestPoint : fallback;
    }

    private static bool CanAffordAtLeastOne(NpcPersonData personData, ProductData productData)
    {
        if (personData == null || productData == null)
        {
            return false;
        }

        int itemPrice = Mathf.CeilToInt(Mathf.Max(1f, productData.Price));
        return personData.Budget >= itemPrice;
    }

    private void EnsureCheckoutPointsAvailable()
    {
        CleanupNullCheckoutPoints();

        if (_checkoutPoints == null || _checkoutPoints.Count == 0)
        {
            _checkoutPoints = FindObjectsByType<NpcCheckoutPoint>(FindObjectsSortMode.None).ToList();
            CleanupNullCheckoutPoints();
        }
    }

    private void EnsureWaypointsAvailable()
    {
        CleanupNullWaypoints();

        if (_waypoints == null || _waypoints.Count == 0)
        {
            _waypoints = FindObjectsByType<NpcWaypoint>(FindObjectsSortMode.None).ToList();
            CleanupNullWaypoints();
        }
    }

    private void CleanupNullWaypoints()
    {
        if (_waypoints == null)
        {
            return;
        }

        for (int i = _waypoints.Count - 1; i >= 0; i--)
        {
            if (_waypoints[i] != null)
            {
                continue;
            }

            _waypoints.RemoveAt(i);
        }
    }

    private void CleanupNullCheckoutPoints()
    {
        if (_checkoutPoints == null)
        {
            return;
        }

        for (int i = _checkoutPoints.Count - 1; i >= 0; i--)
        {
            if (_checkoutPoints[i] != null)
            {
                continue;
            }

            _checkoutPoints.RemoveAt(i);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Menu")
        {
            return;
        }

        GetRuntimeTime(out int currentDay, out float currentTime);
        DespawnAllLiveNpcs(currentDay, currentTime);

        RefreshSceneReferences();
        EnsurePopulationInitialized();
        EnsureUniqueDisplayNames();
        _liveEvaluationTimer = 0f;
        _spawnWaveCountdown = 0f;

        if (GameManager.HasInstance)
        {
            SyncDailyPlans(GameManager.Instance.Day);
        }
    }

    private void HandleDayChanged(int newDay)
    {
        if (_npcWorldStateData?.Npcs == null)
        {
            return;
        }

        for (int i = 0; i < _npcWorldStateData.Npcs.Count; i++)
        {
            NpcPersonData npc = _npcWorldStateData.Npcs[i];
            if (npc == null)
            {
                continue;
            }

            npc.HasCheckedOutToday = false;
            npc.CartItemCount = 0;
            npc.ItemsBoughtToday = 0;
            npc.Budget += _dailyBudgetIncome;
            npc.DailyPlan = GenerateDailyPlan(npc, newDay);
            npc.LastPlanDay = newDay;
        }
    }

    private void EnsurePopulationInitialized()
    {
        _npcWorldStateData ??= new NpcWorldStateData { Id = Id, Npcs = new List<NpcPersonData>() };
        _npcWorldStateData.Npcs ??= new List<NpcPersonData>();

        if (_npcWorldStateData.Npcs.Count > 0)
        {
            EnsureUniqueDisplayNames();

            if (GameManager.HasInstance)
            {
                SyncDailyPlans(GameManager.Instance.Day);
            }

            return;
        }

        int currentDay = GameManager.HasInstance ? GameManager.Instance.Day : 1;
        float currentTime = GameManager.HasInstance ? GameManager.Instance.Time : 8f;

        for (int i = 0; i < _initialPopulation; i++)
        {
            NpcPersonData npc = CreateNpc(currentDay, currentTime, i);
            _npcWorldStateData.Npcs.Add(npc);
        }

        _npcWorldStateData.LastSimulationDay = currentDay;
        _npcWorldStateData.LastSimulationHour = currentTime;
        EnsureUniqueDisplayNames();
    }

    private void EnsureUniqueDisplayNames()
    {
        if (_npcWorldStateData?.Npcs == null)
        {
            return;
        }

        var nameCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < _npcWorldStateData.Npcs.Count; i++)
        {
            NpcPersonData npc = _npcWorldStateData.Npcs[i];
            if (npc == null)
            {
                continue;
            }

            string baseName = string.IsNullOrWhiteSpace(npc.DisplayName)
                ? GenerateName(_baseWorldSeed, i)
                : npc.DisplayName.Trim();

            if (!nameCounts.TryGetValue(baseName, out int count))
            {
                nameCounts[baseName] = 1;
                npc.DisplayName = baseName;
                continue;
            }

            count++;
            nameCounts[baseName] = count;
            npc.DisplayName = $"{baseName} {count}";
        }
    }

    private NpcPersonData CreateNpc(int day, float time, int index)
    {
        int seed = _baseWorldSeed + index * 487;
        var random = new System.Random(seed);

        NpcAgeGroup ageGroup = PickAgeGroup(random.NextDouble());
        string displayName = GenerateName(seed, index);

        var npc = new NpcPersonData
        {
            Id = SerializableGuid.NewGuid(),
            DisplayName = displayName,
            AgeGroup = ageGroup,
            Seed = random.Next(int.MaxValue),
            Budget = random.Next(45, 240),
            HomeStock = random.Next(2, 8),
            LastSimulatedDay = day,
            LastSimulatedHour = time,
            SimulationMode = NpcSimulationMode.SimMode,
            CurrentState = NpcMainState.Shopping,
            HomePosition = new Vector3(random.Next(-25, 25), 0f, random.Next(-25, 25)),
            PreferredProductNames = GeneratePreferredProductNames(seed),
        };

        npc.DailyPlan = GenerateDailyPlan(npc, day);
        npc.LastPlanDay = day;

        return npc;
    }

    private NpcAgeGroup PickAgeGroup(double randomValue)
    {
        if (randomValue < 0.15d)
        {
            return NpcAgeGroup.Child;
        }

        if (randomValue < 0.33d)
        {
            return NpcAgeGroup.Teen;
        }

        if (randomValue < 0.78d)
        {
            return NpcAgeGroup.Adult;
        }

        return NpcAgeGroup.Senior;
    }

    private string GenerateName(int seed, int index)
    {
        int firstNameIndex = Mathf.Abs(seed + index) % _firstNames.Length;
        int lastNameIndex = Mathf.Abs(seed * 3 + index * 7) % _lastNames.Length;

        return _firstNames[firstNameIndex] + " " + _lastNames[lastNameIndex];
    }

    private List<string> GeneratePreferredProductNames(int seed)
    {
        if (_gameData == null || _gameData.ProductsData == null || _gameData.ProductsData.Count == 0)
        {
            return new List<string>();
        }

        var random = new System.Random(seed);
        int desiredCount = random.Next(2, Math.Min(5, _gameData.ProductsData.Count + 1));
        var result = new List<string>();

        for (int i = 0; i < desiredCount; i++)
        {
            ProductData candidate = _gameData.ProductsData[random.Next(0, _gameData.ProductsData.Count)];
            if (candidate == null || result.Contains(candidate.ProductName))
            {
                continue;
            }

            result.Add(candidate.ProductName);
        }

        return result;
    }

    private NpcDailyPlanData GenerateDailyPlan(NpcPersonData npc, int day)
    {
        int deterministicSeed = npc.Seed ^ (day * 92821) ^ (int)npc.AgeGroup * 307;
        var random = new System.Random(deterministicSeed);

        return new NpcDailyPlanData
        {
            DayIndex = day,
            PlannedItemsToBuy = random.Next(1, 6)
        };
    }

    private void SyncDailyPlans(int currentDay)
    {
        if (_npcWorldStateData?.Npcs == null)
        {
            return;
        }

        for (int i = 0; i < _npcWorldStateData.Npcs.Count; i++)
        {
            NpcPersonData npc = _npcWorldStateData.Npcs[i];
            if (npc == null)
            {
                continue;
            }

            if (npc.DailyPlan == null || npc.LastPlanDay != currentDay)
            {
                npc.DailyPlan = GenerateDailyPlan(npc, currentDay);
                npc.LastPlanDay = currentDay;
                npc.HasCheckedOutToday = false;
                npc.CartItemCount = 0;
                npc.ItemsBoughtToday = 0;
            }
        }
    }

    private void EvaluateLiveModeTransitions(int currentDay, float currentTime)
    {
        if (_npcWorldStateData?.Npcs == null || _npcWorldStateData.Npcs.Count == 0)
        {
            return;
        }

        int effectiveLiveCap = GetEffectiveLiveCap();
        EnsureMinimumOperativeNpcs(currentDay, currentTime);

        if (_liveNpcs.Count >= effectiveLiveCap || _spawnWaveCountdown > 0f)
        {
            return;
        }

        int freeSlots = effectiveLiveCap - _liveNpcs.Count;
        if (freeSlots <= 0)
        {
            return;
        }

        int batchMin = Mathf.Max(1, Mathf.Min(_spawnBatchRange.x, _spawnBatchRange.y));
        int batchMax = Mathf.Max(batchMin, Mathf.Max(_spawnBatchRange.x, _spawnBatchRange.y));
        int spawnBatch = Mathf.Clamp(UnityEngine.Random.Range(batchMin, batchMax + 1), 1, freeSlots);

        List<NpcPersonData> candidates = GetSpawnCandidates();
        for (int i = 0; i < candidates.Count && i < spawnBatch; i++)
        {
            SpawnLiveNpc(candidates[i], currentDay, currentTime);
        }

        ResetSpawnWaveCountdown();
    }

    private static bool IsLockedInShoppingLoop(LiveNpcHandle handle)
    {
        if (handle?.PersonData == null || handle.Context == null)
        {
            return false;
        }

        if (handle.Context.ShoppingFinished || handle.Context.DespawnRequested)
        {
            return false;
        }

        return handle.PersonData.CurrentState == NpcMainState.Shopping;
    }

    private int GetEffectiveLiveCap()
    {
        int hardCap = Mathf.Max(1, _maxLiveNpcs);
        int softCap = Mathf.Max(1, _softMaxLiveNpcs);
        return Mathf.Clamp(softCap, 1, hardCap);
    }

    private int GetEffectiveMinimumLive()
    {
        return Mathf.Clamp(_minimumLiveNpcs, 1, GetEffectiveLiveCap());
    }

    private void EnsureMinimumOperativeNpcs(int currentDay, float currentTime)
    {
        int targetMinimum = GetEffectiveMinimumLive();
        if (_liveNpcs.Count >= targetMinimum)
        {
            return;
        }

        int effectiveLiveCap = GetEffectiveLiveCap();
        int needed = Mathf.Clamp(targetMinimum - _liveNpcs.Count, 0, effectiveLiveCap - _liveNpcs.Count);
        if (needed <= 0)
        {
            return;
        }

        List<NpcPersonData> candidates = GetSpawnCandidates();
        for (int i = 0; i < candidates.Count && i < needed; i++)
        {
            SpawnLiveNpc(candidates[i], currentDay, currentTime);
        }

        if (_liveNpcs.Count > 0 && _spawnWaveCountdown <= 0f)
        {
            ResetSpawnWaveCountdown();
        }
    }

    private List<NpcPersonData> GetSpawnCandidates()
    {
        var candidates = new List<NpcPersonData>();
        if (_npcWorldStateData?.Npcs == null)
        {
            return candidates;
        }

        for (int i = 0; i < _npcWorldStateData.Npcs.Count; i++)
        {
            NpcPersonData npc = _npcWorldStateData.Npcs[i];
            if (npc == null || _liveNpcs.ContainsKey(npc.Id))
            {
                continue;
            }

            candidates.Add(npc);
        }

        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            NpcPersonData current = candidates[i];
            candidates[i] = candidates[swapIndex];
            candidates[swapIndex] = current;
        }

        return candidates;
    }

    private void ResetSpawnWaveCountdown()
    {
        float minInterval = Mathf.Max(0.5f, Mathf.Min(_spawnIntervalRangeSeconds.x, _spawnIntervalRangeSeconds.y));
        float maxInterval = Mathf.Max(minInterval, Mathf.Max(_spawnIntervalRangeSeconds.x, _spawnIntervalRangeSeconds.y));
        _spawnWaveCountdown = UnityEngine.Random.Range(minInterval, maxInterval);
    }

    private void SpawnLiveNpc(NpcPersonData npc, int currentDay, float currentTime)
    {
        if (npc == null || _liveNpcs.ContainsKey(npc.Id))
        {
            return;
        }

        EnsureSimulationManager();
        if (_simulationManager == null)
        {
            return;
        }

        if (!FlyweightFactory.HasInstance)
        {
            _ = FlyweightFactory.Instance;
        }

        NPCVisualProfile visualProfile = GetVisualProfileForAge(npc.AgeGroup);
        if (visualProfile == null)
        {
            Debug.LogWarning($"Missing NPCVisualProfile for age group {npc.AgeGroup}");
            return;
        }

        _simulationManager.CatchUpNpc(npc, currentDay, currentTime);

        IFlyweight flyweight = FlyweightFactory.SpawnIFlyweight(visualProfile);
        NpcCustomerFlyweight npcFlyweight = flyweight as NpcCustomerFlyweight;
        if (npcFlyweight == null)
        {
            Debug.LogError("Spawned flyweight is not NpcCustomerFlyweight.");
            return;
        }

        Vector3 entryPoint = GetRandomWaypoint(NpcWaypointType.StoreEntry, Vector3.zero);
        Vector3 spawnPoint = GetClosestWaypoint(NpcWaypointType.Spawn, entryPoint, entryPoint);
        bool placedOnNavMesh = npcFlyweight.PlaceOnNavMesh(spawnPoint);
        if (!placedOnNavMesh)
        {
            FlyweightFactory.ReturnToPool(npcFlyweight);
            return;
        }

        npcFlyweight.transform.rotation = Quaternion.identity;
        npcFlyweight.Initialize(npc, visualProfile);

        npc.SimulationMode = NpcSimulationMode.LiveMode;
        npc.CurrentState = NpcMainState.Shopping;
        npc.CurrentShoppingSubState = ShoppingSubState.Traveling;
        npc.LastSimulatedDay = currentDay;
        npc.LastSimulatedHour = currentTime;

        var context = new NpcContext(npc, npcFlyweight, this, _simulationManager);
        var stateMachine = new NPCStateMachine();
        stateMachine.Initialize(context);

        _liveNpcs[npc.Id] = new LiveNpcHandle
        {
            PersonData = npc,
            Actor = npcFlyweight,
            Context = context,
            StateMachine = stateMachine,
            InvisibleTime = 0f
        };
    }

    private void UpdateLiveNpcs(int currentDay, float currentTime)
    {
        if (_liveNpcs.Count == 0)
        {
            return;
        }

        float deltaHours = Time.deltaTime / 60f;
        List<SerializableGuid> despawnIds = new();

        foreach (KeyValuePair<SerializableGuid, LiveNpcHandle> liveEntry in _liveNpcs)
        {
            LiveNpcHandle handle = liveEntry.Value;
            if (handle?.PersonData == null || handle.Actor == null || handle.Context == null)
            {
                despawnIds.Add(liveEntry.Key);
                continue;
            }

            handle.StateMachine.Tick(handle.Context);
            _simulationManager.SimulateLiveNpcFrame(handle.PersonData, deltaHours, currentDay, currentTime);

            if (handle.Actor.IsVisible)
            {
                handle.InvisibleTime = 0f;
            }
            else
            {
                handle.InvisibleTime += Time.deltaTime;
            }

            handle.PersonData.LastSimulatedDay = currentDay;
            handle.PersonData.LastSimulatedHour = currentTime;

            bool canUseInvisibleDespawn = !IsLockedInShoppingLoop(handle);
            bool shouldDespawn = handle.Context.DespawnRequested || (canUseInvisibleDespawn && handle.InvisibleTime >= _despawnWhenInvisibleAfterSeconds);
            if (shouldDespawn)
            {
                despawnIds.Add(liveEntry.Key);
            }
        }

        foreach (SerializableGuid despawnId in despawnIds)
        {
            DespawnLiveNpc(despawnId, currentDay, currentTime);
        }

        if (_liveNpcs.Count < GetEffectiveMinimumLive())
        {
            EvaluateLiveModeTransitions(currentDay, currentTime);
        }
    }

    private void DespawnLiveNpc(SerializableGuid npcId, int currentDay, float currentTime)
    {
        if (!_liveNpcs.TryGetValue(npcId, out LiveNpcHandle handle))
        {
            return;
        }

        if (handle?.PersonData != null)
        {
            handle.PersonData.SimulationMode = NpcSimulationMode.SimMode;
            handle.PersonData.LastSimulatedDay = currentDay;
            handle.PersonData.LastSimulatedHour = currentTime;
        }

        if (handle?.Context?.CheckoutPoint != null && handle.PersonData != null)
        {
            ReleaseCheckoutQueueSlot(handle.PersonData.Id, handle.Context.CheckoutPoint);
            handle.Context.CheckoutPoint = null;
        }

        if (handle?.Actor != null)
        {
            FlyweightFactory.ReturnToPool(handle.Actor);
        }

        _liveNpcs.Remove(npcId);
    }

    private void BuildProfileLookup()
    {
        _profileByAge.Clear();

        if (_visualProfiles == null)
        {
            return;
        }

        foreach (NPCVisualProfile profile in _visualProfiles)
        {
            if (profile == null)
            {
                continue;
            }

            _profileByAge[profile.AgeGroup] = profile;
        }
    }

    private NPCVisualProfile GetVisualProfileForAge(NpcAgeGroup ageGroup)
    {
        if (_profileByAge.TryGetValue(ageGroup, out NPCVisualProfile profile))
        {
            return profile;
        }

        BuildProfileLookup();

        if (_profileByAge.TryGetValue(ageGroup, out profile))
        {
            return profile;
        }

        return _visualProfiles.FirstOrDefault(item => item != null);
    }

    private void RefreshSceneReferences()
    {
        _waypoints = FindObjectsByType<NpcWaypoint>(FindObjectsSortMode.None).ToList();
        _checkoutPoints = FindObjectsByType<NpcCheckoutPoint>(FindObjectsSortMode.None).ToList();

        CleanupNullWaypoints();
        CleanupNullCheckoutPoints();
    }

    private void EnsureSimulationManager()
    {
        if (_simulationManager != null)
        {
            return;
        }

        _simulationManager = NPCSimulationManager.Instance;
        _missingSimulationManagerLogged = false;
    }

    private void DespawnAllLiveNpcs(int currentDay, float currentTime)
    {
        if (_liveNpcs.Count == 0)
        {
            return;
        }

        List<SerializableGuid> ids = _liveNpcs.Keys.ToList();
        for (int i = 0; i < ids.Count; i++)
        {
            DespawnLiveNpc(ids[i], currentDay, currentTime);
        }
    }

    private static void GetRuntimeTime(out int currentDay, out float currentTime)
    {
        currentDay = 1;
        currentTime = 8f;

        if (!GameManager.HasInstance)
        {
            return;
        }

        currentDay = GameManager.Instance.Day;
        currentTime = GameManager.Instance.Time;
    }

    private void TryHookGameManager()
    {
        if (_isGameManagerHooked || !GameManager.HasInstance)
        {
            return;
        }

        GameManager.Instance.OnDayChanged += HandleDayChanged;
        _isGameManagerHooked = true;
    }

    private void UnhookGameManager()
    {
        if (!_isGameManagerHooked || !GameManager.HasInstance)
        {
            return;
        }

        GameManager.Instance.OnDayChanged -= HandleDayChanged;
        _isGameManagerHooked = false;
    }
}









































