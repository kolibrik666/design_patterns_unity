# design_patterns_unity | Factory automation in Unity

Build a production line, move goods along conveyors, and stock shelves for AI customers. I built this first-person 3D game for my master's thesis to explore how design patterns hold up when several systems have to work together in a running simulation.

**Unity 6 · C# · ScriptableObjects · Unity Profiler · Profile Analyzer**

One question shaped the project. **As the factory grows, what actually slows it down?** In my largest factory test, 281 conveyors connected a production network with 61 factories and 13 storage modules. A separate scene with over four times as many active flyweight objects ran faster. That finding changed where I would focus the next round of optimization.

## Project scope and delivery

I took the project from requirements and interface mockups through implementation and performance testing. I used a complete production cycle as the scope for a playable version.

| Goal | What I built | How to check it |
| --- | --- | --- |
| Give the player control over the layout | Grid placement, rotation, placement validation and undo | Try an occupied cell, then undo a valid placement. |
| Automate production | Resource extraction, processing machines, conveyors and storage | Follow a product from its source to storage. |
| Connect production to demand | Inventory, shelves and AI customers | Stock a shelf and observe a customer looking for goods. |
| Preserve progress | Save and load for the player, buildings, inventory and NPCs | Save a layout, change it and reload the saved game. |
| Evaluate performance | Three profiling scenarios with different workloads | Compare frame times and inspect the most expensive operations. |

I developed the systems iteratively. Alongside the gameplay requirements, I defined quality goals for frame time, maintainability and UI behavior at different resolutions.

## Architecture in practice

### What happens when you stock a shelf?

A shelf contains several sections. The player should be able to interact with the whole shelf and undo a placement without having to know which section received the product.

1. `Shelf.OnInteract` checks the player's inventory, the requested quantity and the available shelf space.
2. If the checks pass, the shelf sends a `PlaceProductOnShelfCommand` to `CommandManager`.
3. Both `Shelf` and `ShelfSection` implement `IProductContainerNode`. The shelf delegates placement to a section and keeps track of where the product went.
4. **Ctrl+Z** reverses the most recent eligible action. The manager skips commands such as saving and loading, so they never consume an extra undo keystroke.

This is where **Composite** and **Command** work together. The container hierarchy decides where the product fits. The command records the action so it can be reversed.

### Six design patterns and the decisions behind them

| Pattern | Implementation | Design decision |
| --- | --- | --- |
| **Command** | `ICommand`, `CommandManager` | Route building, stocking and persistence actions through one execution path. Each command declares whether it supports undo. |
| **Composite** | `IProductContainerNode`, `Shelf`, `ShelfSection` | Let callers query capacity and place goods through the same interface at either level. |
| **Strategy** | `FileDataService`, `ISerializer`, `JsonSerializer` | Separate file access from data encoding so the save format can change independently. |
| **State** | `INpcState`, `ShoppingMainState` | Split shopping into smaller steps with their own transitions, keeping individual behaviors easier to change. |
| **Flyweight** | `FlyweightFactory`, `FlyweightSettings` | Share common settings across instances. Object pools separately handle reuse as products enter and leave the simulation. |
| **Singleton** | `Singleton<T>`, `PersistentSingleton<T>` | Give managers an explicit lifetime. Scene managers expire with the scene, while selected services survive a scene change. |

Another important decision was how to represent customers. In `LiveMode`, a customer has an active scene object. In `SimMode`, the simulation can advance that customer's state after the visual object returns to the pool.

### Strategy in the save system

Saving a game involves two independent decisions. **Where does the save go?** The manager delegates storage to `IDataService`. **How is the game state represented?** The file service delegates conversion to `ISerializer`.

The game uses **local files and JSON**. The diagram also shows how cloud storage, PlayerPrefs, XML or binary serialization could fit into the design. These alternatives are extension examples.

<p align="center">
  <img src="./diplomovka_strategy.drawio.png" width="650" alt="Strategy pattern in the save system showing IDataService and ISerializer">
</p>

<p align="center">
  <em>Figure 1. UML class diagram showing the Strategy pattern in the game's data persistence and serialization system.</em>
</p>

The manager selects both strategies in `Awake()` with a single line.

```csharp
_dataService = new FileDataService(new JsonSerializer());
```

For example, adding XML support would require a new `ISerializer` implementation. The file service would still read and write files in the same way, and gameplay code would keep calling `Save` and `Load`. Reading existing JSON saves would still require the JSON serializer or a migration step.

## Performance findings

I captured three workloads in the Unity Editor with **Unity Profiler** and compared them in **Profile Analyzer**. Lower times are better.

| Workload | Active flyweight objects | Median frame time | Mean frame time | Median PlayerLoop |
| --- | ---: | ---: | ---: | ---: |
| Small factory · 19 conveyors, 3 milk factories, 3 converters | ~10 | 13.31 ms | 14.23 ms | 6.13 ms |
| Large factory · 281 conveyors, 61 factories, 13 storage modules | ~180 | 15.25 ms | 16.11 ms | 7.81 ms |
| Separate flyweight stress test | ~820 | 6.31 ms | 6.52 ms | 2.61 ms |

**Median frame time increased by 1.94 ms (14.6%)** between the small and large factories. The third scene had the most active flyweights and the shortest frame time. It also lacked the expensive NPC search operations seen in the factory captures. These measurements compare different workloads in the Editor. They include profiling overhead and cannot isolate the speedup from any one pattern or predict standalone build performance.

### What I would optimize next

| Priority | Evidence from profiling | Proposed change | How I would verify it |
| --- | --- | --- | --- |
| 1. Customer searches | Active NPCs repeatedly searched for products, shelves and free positions every frame. | Limit searches to nearby areas and stagger updates across frames. | Compare CPU time at a fixed customer count and check how long customers take to find goods. |
| 2. Building cleanup | `BuildManager.CleanupDestroyedBuildables()` repeatedly scanned the full list of buildings. | Unregister each building when the player removes it. | Repeat a build/remove sequence and check both frame time and stale references. |

## Getting started

You need **Unity 6 (6000.1.4f1)** and **Odin Inspector**.

```bash
git clone https://github.com/kolibrik666/design_patterns_unity.git
```

1. In Unity Hub, add the cloned `design_patterns_unity` folder containing `Assets`, `Packages` and `ProjectSettings`.
2. Open the project with the specified Editor version. Import Odin Inspector if it is missing and let Unity finish compiling.
3. Open the project's startup scene and press **Play**.

**First run:** Press **B** to open the build menu and select a building. Rotate the preview with **R**, place it with **E**, then press **Ctrl+Z** to undo the placement. Press **I** to open your inventory.

## Thesis

**Alex Pavlišin** · Master's thesis in Applied Informatics · Constantine the Philosopher University in Nitra · 2026  
*Využitie návrhových vzorov v Unity* (*Applying Design Patterns in Unity*)  
Supervisor: RNDr. Ján Skalka, PhD. For the full design rationale, see Chapter 3 (requirements and methodology), Section 4.1 (implementation) and Section 4.3, Table 1 (performance measurements).
