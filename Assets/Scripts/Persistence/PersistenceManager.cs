using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.SceneManagement;

namespace Persistence
{
    public class PersistenceManager : PersistentSingleton<PersistenceManager>
    {
        public const string DEFAULT_SAVE_NAME = "Game";

        [SerializeField] public GameStateData GameStateData;

        private IDataService _dataService;
        private bool _hasBootstrappedSession;

        public override void Awake()
        {
            base.Awake();
            _dataService = new FileDataService(new JsonSerializer());
        }

        private void Start() => BootstrapSession();

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        public void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            //if (scene.name == "Menu") return;
            GridManager.Instance.EnsureGridInitialized();
            Bind<Player, PlayerData>(GameStateData.PlayerData);
            Bind<BuildManager, BuildablesStateData>(GameStateData.BuildablesStateData);
            Bind<InventoryManager, InventoryData>(GameStateData.InventoryData);
            Bind<Managers.GameManager, GameManagerData>(GameStateData.GameManagerData);
            Bind<NPCLifecycleManager, NpcWorldStateData>(GameStateData.NpcWorldStateData);
        }

        private void Bind<T, TData>(TData data)
            where T : MonoBehaviour, IBind<TData>
            where TData : ISaveable, new()
        {
            T entity = FindObjectsByType<T>(FindObjectsSortMode.None).FirstOrDefault();
            if (entity == null)
            {
                return;
            }

            if (data == null)
            {
                data = new TData { Id = entity.Id };
            }

            entity.Bind(data);
        }

        private void Bind<T, TData>(List<TData> datas)
            where T : MonoBehaviour, IBind<TData>
            where TData : ISaveable, new()
        {
            var entities = FindObjectsByType<T>(FindObjectsSortMode.None);

            foreach (T entity in entities)
            {
                TData data = datas.FirstOrDefault(item => item.Id == entity.Id);
                if (data == null)
                {
                    data = new TData { Id = entity.Id };
                    datas.Add(data);
                }

                entity.Bind(data);
            }
        }

        public void NewGame()
        {
            GameStateData = new GameStateData
            {
                Name = "Game",
                CurrentScene = GameStartData.MAIN_SCENE,
                PlayerData = new PlayerData
                {
                    Id = SerializableGuid.NewGuid(),
                    Position = new Vector3(-3.63f, 1.41f, 2.7f),
                    Rotation = Quaternion.Euler(0f, 82f, 0f),
                },
                BuildablesStateData = new BuildablesStateData
                {
                    Id = SerializableGuid.NewGuid(),
                    Shelfs = new List<ShelfStateData>(),
                    Buildables = new List<BuildableStateData>()
                },
                InventoryData = new InventoryData
                {
                    Id = SerializableGuid.NewGuid()
                },
                GameManagerData = new GameManagerData
                {
                    Id = SerializableGuid.NewGuid(),
                    Money = 8000,
                    Day = 1,
                    Time = 8f
                },
                NpcWorldStateData = new NpcWorldStateData
                {
                    Id = SerializableGuid.NewGuid(),
                    Npcs = new List<NpcPersonData>(),
                    LastSimulationDay = 1,
                    LastSimulationHour = 8f
                }
            };

            SceneManager.LoadScene(GameStateData.CurrentScene);
        }

        public void SaveGame()
        {
            GameStateData.CurrentScene = SceneManager.GetActiveScene().name;
            
            var preSaveEntities = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .OfType<IPreSave>();

            foreach (IPreSave entity in preSaveEntities)
            {
                entity.PreSaveData();
            }

            GameStateData.BuildablesStateData = BuildManager.Instance.BuildablesStateData;
            GameStateData.InventoryData = InventoryManager.Instance.InventoryData;
            GameStateData.NpcWorldStateData = NPCLifecycleManager.Instance.NpcWorldStateData;

            _dataService.Save(GameStateData);
        }

        public void LoadGame(string gameName)
        {
            GameStateData = _dataService.Load(gameName);

            if (String.IsNullOrWhiteSpace(GameStateData.CurrentScene))
            {
                GameStateData.CurrentScene = GameStartData.MAIN_SCENE;
            }

            SceneManager.LoadScene(GameStateData.CurrentScene);
        }

        public void ReloadGame() => LoadGame(GameStateData.Name);

        public void DeleteGame(string gameName) => _dataService.Delete(gameName);

        private void BootstrapSession()
        {
            if (_hasBootstrappedSession)
            {
                return;
            }

            _hasBootstrappedSession = true;

            string saveName = String.IsNullOrWhiteSpace(GameStateData?.Name)
                ? DEFAULT_SAVE_NAME
                : GameStateData.Name;

            try
            {
                LoadGame(saveName);
            }
            catch (ArgumentException)
            {
                Debug.Log($"No save file '{saveName}' found. Starting new game.");
                NewGame();
            }
        }
    }
}
