# AGENTS.md - Coding Guidelines for AI Agents

## Project Overview

**Project Type:** Unity 6 (6000.1.4f1) C# Game - Factory/Building Management System  
**Project Name:** meatGrinderrr  
**Architecture Focus:** SOLID principles + Design Patterns (Command, Factory, Flyweight, Singleton, Strategy, Observer)  
**Key Packages:** UniTask (async operations), DOTween (animations), Universal Render Pipeline (URP)  
**Dependency Injection:** NO DI frameworks - use manual dependency injection via constructors/factories

## Build, Test & Run Commands

### Building & Running
- **Open Project:** Launch Unity Hub → Open project at `/DATA/UNITY_PROJECTS/meatGrinderrr/meatGrinderrr`
- **Build Game:** Unity Editor → File → Build Settings → Build
- **Run in Editor:** Press Play button in Unity Editor (Ctrl+P / Cmd+P)
- **Run Standalone:** `Unity.exe -projectPath "C:\DATA\UNITY_PROJECTS\meatGrinderrr\meatGrinderrr"`

### Testing (Unity Test Framework)
- **Open Test Runner:** Unity Editor → Window → General → Test Runner
- **Run All Tests:** Test Runner → Run All (Play Mode or Edit Mode tabs)
- **Run Single Test:** Right-click test → Run Selected
- **Command Line (All Tests):** `Unity.exe -runTests -batchmode -projectPath <path> -testResults results.xml -testPlatform PlayMode`
- **Note:** Unity tests are primarily GUI-based. For single test execution, use Test Runner window.

### Code Quality
- **No traditional linting:** Unity uses Rider/Visual Studio code analyzers
- **Code Inspection:** Open .sln in Rider/VS, use built-in analyzers
- **Format Code:** Rider: Ctrl+Alt+L | VS: Ctrl+K, Ctrl+D

## Code Style & Conventions

### Naming Conventions
- **Public members:** `PascalCase` (properties, methods, classes)
- **Private fields:** `_camelCase` with underscore prefix
- **Interfaces:** `IPascalCase` (I prefix MANDATORY)
- **Constants/Static readonly:** `PascalCase`
- **Local variables:** `camelCase`
- **MonoBehaviour lifecycle methods:** `PascalCase` (Awake, Start, OnEnable, OnDestroy)

### Using Statements Order
```csharp
using System;                           // 1. System namespaces
using System.Collections.Generic;

using UnityEngine;                      // 2. Unity namespaces
using UnityEngine.SceneManagement;

using Cysharp.Threading.Tasks;          // 3. Third-party packages
using Reflex.Attributes;

using Persistence;                      // 4. Project namespaces
using Flyweight;
                                        // 5. Blank line before class
public class MyClass { }
```

### Formatting Style
- **Indentation:** 4 spaces (no tabs)
- **Braces:** Opening brace on same line (K&R style)
```csharp
public void MyMethod() {
    // code here
}
```
- **Expression-bodied members:** Use for simple getters/methods
```csharp
public float CellSize => _cellSize;
public bool IsGrounded => _isGrounded;
```
- **Pattern matching:** Prefer modern C# features
```csharp
if (buildable is not Shelf shelf) continue;
return rotation is BuildableRotation.North or BuildableRotation.South;
```
- **Null operators:** Use `??`, `?.`, null-coalescing
```csharp
if (entity == null) return;
var result = _items?.FirstOrDefault() ?? defaultValue;
```

### Unity-Specific Attributes
- `[SerializeField]` - Private fields exposed to Inspector
- `[field: SerializeField]` - Auto-properties serialized to Inspector
```csharp
[SerializeField] private float _speed = 5f;
[field: SerializeField] public SerializableGuid Id { get; set; }
```
- `[RequireComponent(typeof(Rigidbody))]` - Component dependencies
- `[CreateAssetMenu]` - ScriptableObject creation menu

### Properties vs Fields
- **Public access:** Always use properties
```csharp
public Vector2Int GridSize => _gridSize;  // Good
public Vector2Int GridSize;               // Bad - use property
```
- **Private data:** Use fields with underscore prefix
```csharp
[SerializeField] private Vector2Int _gridSize;
```

### Error Handling
- **Unity Console:** Use Debug.Log/LogWarning/LogError
```csharp
Debug.LogError($"Product {productData.name} not found");
Debug.LogWarning("Attempted to remove null buildable object");
```
- **Guard clauses:** Validate at method start
```csharp
public void RemoveObject(IBuildable buildable) {
    if (buildable == null) {
        Debug.LogWarning("Attempted to remove a null buildable object.");
        return;
    }
    // method logic
}
```
- **Null checks:** Always validate before operations
```csharp
if (!CanPlaceObject(buildable, position, rotation))
    return false;
```

## Architecture Rules (STRICT)

### Command Pattern - REQUIRED FOR:
**Use Cases:** All user actions requiring undo/redo, building placement, removal, player interactions

**Rules:**
- ALL commands MUST implement `ICommand` interface (Execute/Undo methods)
- Execute commands via `CommandManager.Instance.ExecuteCommand(command)`
- Store all data needed for undo in command constructor
- Commands should be stateless after execution (data stored, not references)

**Example:**
```csharp
public class PlaceBuildableCommand : ICommand {
    private IBuildable _buildable;
    private Vector2Int _position;
    private BuildableRotation _rotation;
    
    public PlaceBuildableCommand(IBuildable buildable, Vector2Int position, BuildableRotation rotation) {
        _buildable = buildable;
        _position = position;
        _rotation = rotation;
    }
    
    public void Execute() => _gridManager.PlaceObject(_buildable, _position, _rotation);
    public void Undo() => _gridManager.RemoveObject(_buildable);
}
```

### Factory Pattern - REQUIRED FOR:
**Use Cases:** ALL object instantiation (buildings, items, entities)

**Rules:**
- NEVER instantiate prefabs with `Instantiate()` directly in game logic
- Use ScriptableObject-based factories (inherit from ScriptableObject)
- Factory receives configuration via ScriptableObject data containers
- Return fully configured objects from factory methods

**Example:**
```csharp
[CreateAssetMenu(fileName = "BuildableFactory", menuName = "Factories/BuildableFactory")]
public class BuildableFactory : ScriptableObject, IBuildingFactory {
    public GameObject CreateBuilding(Vector2Int position, BuildableRotation rotation, BuildableData buildableData) {
        var instance = Instantiate(buildableData.BuildablePrefab.GameObject, GridToWorld(position), rotation.ToQuaternion());
        var building = instance.GetComponent<BuildableObject>();
        building.BuildableData = buildableData;
        building.GridPosition = position;
        building.Rotation = rotation;
        return instance;
    }
}
```

### Flyweight Pattern - REQUIRED FOR:
**Use Cases:** Pooled objects (projectiles, effects, items, frequent spawns)

**Rules:**
- Use `FlyweightFactory.SpawnIFlyweight(settings)` for spawning
- Return objects to pool: `FlyweightFactory.ReturnToPool(flyweight)`
- Shared intrinsic state stored in `FlyweightSettings` ScriptableObject
- Objects MUST implement `IFlyweight` interface
- Reset extrinsic state in `OnGet()` callback

### Singleton Pattern - USE ONLY FOR:
**Use Cases:** Manager classes, system-level controllers

**Rules:**
- Managers only: `GridManager`, `BuildManager`, `CommandManager`, `PersistenceManager`
- Scene-persistent systems: Inherit `PersistentSingleton<T>` (survives scene loads)
- Scene-local systems: Inherit `Singleton<T>` (destroyed on scene change)
- Access via `ManagerName.Instance`
- NEVER use for game entities (players, enemies, items)

**Example:**
```csharp
public class GridManager : PersistentSingleton<GridManager> {
    // Manager implementation
}
```

### Strategy Pattern - USE FOR:
**Use Cases:** Interchangeable algorithms, pluggable behaviors

**Rules:**
- Define interface for strategy (e.g., `ISerializer`, `IDataService`)
- Concrete implementations (e.g., `JsonSerializer`, `FileDataService`)
- Inject strategy via constructor or property
- Used in: Serialization system, AI behaviors, data services

### Observer Pattern - USE FOR:
**Use Cases:** Event-driven systems, decoupled communication

**Rules:**
- Use C# events: `Action`, `Action<T>`, custom delegates
- Subscribe in `OnEnable()`, ALWAYS unsubscribe in `OnDestroy()`
- Null-check before invocation: `OnObjectPlaced?.Invoke(buildable)`

**Example:**
```csharp
public event Action<IBuildable> OnObjectPlaced;
public event Action<IBuildable> OnObjectRemoved;

void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

private void TriggerEvent() {
    OnObjectPlaced?.Invoke(buildable);
}
```

### Interface-Based Design
**Rules:**
- Prefer interfaces over abstract classes where possible
- Mandatory interfaces: `IBuildable`, `IInteractable`, `ICommand`, `IFlyweight`, `ISaveable`
- All persistence entities MUST implement `ISaveable` (requires `SerializableGuid Id`)
- Use interfaces for polymorphism and testability

### Dependency Management (NO DI FRAMEWORK)
**CRITICAL:** DO NOT use Reflex `[Inject]` attribute or any DI framework for new code

**Rules:**
- Constructor injection for required dependencies
```csharp
public class BuildingController {
    private readonly GridManager _gridManager;
    private readonly IBuildingFactory _factory;
    
    public BuildingController(GridManager gridManager, IBuildingFactory factory) {
        _gridManager = gridManager;
        _factory = factory;
    }
}
```
- Factory pattern for complex object creation with dependencies
- Manager classes accessed via Singleton pattern
- Pass dependencies explicitly through constructors/methods
- Property injection only for optional dependencies

### MonoBehaviour Lifecycle
**Execution Order:**
1. `Awake()` - Initialize component-level data, set internal references, initialize Singleton
2. `Start()` - Initialize scene-level data (after all Awake() calls complete)
3. `OnEnable()` - Subscribe to events, register with managers
4. `OnDisable()` / `OnDestroy()` - Unsubscribe from events, unregister from managers

**Rules:**
- Scene cleanup: Subscribe to `SceneManager.sceneLoaded` in `OnEnable()`
```csharp
void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
    InitializeGrid();
    _cells.Clear();
}
```
- Always call `base.Awake()` when overriding in derived MonoBehaviours

## Project-Specific Guidelines

### Grid-Based Building System
- All buildable objects MUST implement `IBuildable` interface
- Extend `BuildableObject` abstract class for game buildings
- Use `GridManager.Instance` for placement validation and cell tracking
- Rotation via `BuildableRotation` enum (North = 0°, East = 90°, South = 180°, West = 270°)
- Override `GetOccupiedCells()` for multi-cell objects (2x2, 3x1, etc.)
- Placement flow: `GridManager.CanPlaceObject()` → `GridManager.PlaceObject()` → `buildable.OnPlaced()`

### Persistence System
- All saveable entities implement `ISaveable` with `SerializableGuid Id` property
- Pre-save preparation: Implement `IPreSave` interface with `PreSaveData()` method
- Data binding: Implement `IBind<TData>` for runtime data restoration
- Serialization handled by `PersistenceManager` (Strategy pattern with `ISerializer`)
- Each persistent entity needs corresponding Data class (e.g., `PlayerData`, `BuildablesStateData`, `ShelfStateData`)

**Example:**
```csharp
public class BuildManager : PersistentSingleton<BuildManager>, IPreSave, IBind<BuildablesStateData> {
    [field: SerializeField] public SerializableGuid Id { get; set; }
    private BuildablesStateData _buildablesStateData = new();
    
    public void PreSaveData() {
        _buildablesStateData.Shelfs.Clear();
        // Populate data from runtime objects
    }
    
    public void Bind(BuildablesStateData data) {
        _buildablesStateData = data;
        // Restore runtime objects from data
    }
}
```

### SerializableGuid Usage
- Use `SerializableGuid.NewGuid()` for generating new unique IDs
- All saveable entities MUST have unique persistent ID
- ID property pattern: `[field: SerializeField] public SerializableGuid Id { get; set; }`
- IDs generated once during object creation (in `OnPlaced()` or factory)

### ScriptableObjects
- Use for configuration data: `BuildableData`, `ProductData`, `GameData`, `UIData`
- Create via `[CreateAssetMenu(fileName = "...", menuName = "...")]` attribute
- Store shared/immutable game data (prefab references, stats, settings)
- ScriptableObjects act as data containers, not logic controllers

## Code Organization

### Folder Structure
```
/Assets/Scripts/
├── Managers/              # Singleton managers (BuildManager, InputManager, AIManager)
├── BuildingSystem/        # Building logic, grid system, IBuildable interface
├── Commands/              # Command pattern implementations (ICommand interface)
├── Factories/             # Factory pattern implementations (BuildableFactory, FlyweightFactory)
├── Persistence/           # Save/load system with interfaces (ISaveable, IPreSave, IBind)
├── ScriptableObjects/     # ScriptableObject data containers
├── Generics/              # Reusable base classes (Singleton, PersistentSingleton, Extensions, Enums)
├── Player/                # Player controller, camera, interaction system
├── Datas/                 # Data classes for serialization (GameStateData, PlayerData)
├── Helpers/               # Utility classes (SerializableGuid, custom drawers)
└── UI/                    # UI controllers and HUD
```

### Namespaces
- Use namespaces for subsystems: `Persistence`, `Flyweight`
- No namespace for main game scripts (Unity convention for root Assets/Scripts/)
- Keep related classes in same namespace

---

**Version:** 1.0  
**Last Updated:** 2025-01-27  
**Unity Version:** 6000.1.4f1