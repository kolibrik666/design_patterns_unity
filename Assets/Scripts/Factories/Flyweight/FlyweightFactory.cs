using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

namespace Flyweight
{
    public class FlyweightFactory : PersistentSingleton<FlyweightFactory>{
        [SerializeField] private bool _collectionCheck = true;
        [SerializeField] private int _defaultCapacity = 10;
        [SerializeField] private int _maxPoolSize = 100;

        private readonly Dictionary<SerializableGuid, IObjectPool<IFlyweight>> _iFlyweightPools = new();
        private readonly Dictionary<SerializableGuid, FlyweightSettings> _flyweightSettingsById = new();

        private IObjectPool<IFlyweight> GetPoolForIFlyweight(FlyweightSettings settings)
        {
            IObjectPool<IFlyweight> pool;

            if (_iFlyweightPools.TryGetValue(settings.FlyweightID, out pool)) {
                _flyweightSettingsById[settings.FlyweightID] = settings;
                return pool;
            }

            pool = new ObjectPool<IFlyweight>(settings.CreateFlyweight, settings.OnGet, settings.OnRelease, settings.OnDestroyPoolObject, _collectionCheck, _defaultCapacity, _maxPoolSize);

            _iFlyweightPools.Add(settings.FlyweightID, pool);
            _flyweightSettingsById[settings.FlyweightID] = settings;

            return pool;
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;
        
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) 
        {
            CleanupPools();
        }
        
        private void CleanupPools() 
        {
            foreach (var pool in _iFlyweightPools.Values) {
                if (pool is System.IDisposable disposable)
                    disposable.Dispose();
            }
            _iFlyweightPools.Clear();
            _flyweightSettingsById.Clear();
        }

        public static IFlyweight SpawnIFlyweight(FlyweightSettings settings) => instance.GetPoolForIFlyweight(settings)?.Get();

        public static void ReturnToPool(IFlyweight flyweight)
        {
            if (flyweight == null) return;
            instance.GetPoolForIFlyweight(flyweight.Settings)?.Release(flyweight);
            flyweight.gameObject.transform.SetParent(null);
        }

        public int ClearInactiveProductFlyweights()
        {
            int clearedPoolCount = 0;

            foreach (var pair in _iFlyweightPools) {
                if (!_flyweightSettingsById.TryGetValue(pair.Key, out var settings) || settings is not ProductData) {
                    continue;
                }

                pair.Value.Clear();
                clearedPoolCount++;
            }

            Debug.Log($"[FlyweightFactory] Cleared inactive product flyweights in {clearedPoolCount} pool(s).");
            return clearedPoolCount;
        }

        public static int ClearInactiveProductFlyweightsInFactory()
        {
            if (!HasInstance) {
                Debug.LogWarning("[FlyweightFactory] No factory instance found. Nothing was cleared.");
                return 0;
            }

            return Instance.ClearInactiveProductFlyweights();
        }

        public static int DestroyInactiveProductFlyweightsFromScene()
        {
            if (HasInstance) {
                Instance.ClearInactiveProductFlyweights();
            }

            int destroyedCount = 0;
            var sceneProducts = Resources.FindObjectsOfTypeAll<ProductFlyweight>();

            foreach (var product in sceneProducts) {
                if (product == null || product.gameObject == null) {
                    continue;
                }

                var productObject = product.gameObject;
                if (productObject.activeInHierarchy) {
                    continue;
                }

                if (!productObject.scene.IsValid()) {
                    continue;
                }

#if UNITY_EDITOR
                if (UnityEditor.EditorUtility.IsPersistent(productObject)) {
                    continue;
                }
#endif

                if (Application.isPlaying) {
                    Destroy(productObject);
                }
#if UNITY_EDITOR
                else {
                    DestroyImmediate(productObject);
                }
#endif

                destroyedCount++;
            }

            Debug.Log($"[FlyweightFactory] Destroyed {destroyedCount} inactive ProductFlyweight object(s) from scene.");
            return destroyedCount;
        }
    }
}
