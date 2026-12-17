# Unity Systems Showcase

A small, readable Unity 6 project that shows how I structure the kind of client systems I have
built on shipped mobile games: touch camera control, type-safe UI data binding,
ScriptableObject-driven designer config, debug/QA tooling, and VContainer dependency injection
with deliberate lifetime scopes tying it all together.

My production code from shipped titles is under NDA, so this repository is an original,
self-contained sample written to show the same patterns in a form you can read in about ten minutes.

<p>
  <img src="docs/screenshot.png" alt="Board with animated buildings, floating status and the HUD" width="30%">
  <img src="docs/screenshot-panel.png" alt="Building panel opened as an overlay" width="30%">
  <img src="docs/screenshot-modal.png" alt="Modal upgrade confirmation on top of the panel" width="30%">
</p>

> **GIF placeholder** – a short capture of panning, pinch-zooming and the debug menu goes here
> (`docs/demo.gif`).

## What's inside

| System | What it shows | Key files |
| --- | --- | --- |
| **Pan / zoom camera** | Drag-pan with inertia, pinch zoom, mouse-wheel zoom towards the cursor, drag threshold so taps stay taps, bounds clamping that never lets the view leave the board, input ignored when a gesture starts on UI, and tap recognition that never fires during a pan. All gesture logic is a pure C# state machine fed by an input abstraction, so it is unit-tested without a scene. | [`PanZoomController`](Assets/Showcase/Scripts/CameraControl/PanZoomController.cs), [`CameraMath`](Assets/Showcase/Scripts/CameraControl/CameraMath.cs), [`PanZoomCamera`](Assets/Showcase/Scripts/CameraControl/PanZoomCamera.cs), [`TapDetector`](Assets/Showcase/Scripts/CameraControl/TapDetector.cs) |
| **Reactive UI binding (MVVM)** | `Observable<T>` / `IReadOnlyObservable<T>`, derived values (`Select`, `CombineWith`), `Command` with an observable *can execute* flag, `Signal<T>` for one-shot events (a batch was produced, coins were collected), and typed uGUI binding extensions. Views have no `Update`, no string lookups and no game logic; every binding is an `IDisposable` collected in a `DisposeBag`, so re-binding or destroying a view never leaks subscriptions. | [`Observable`](Assets/Showcase/Scripts/Binding/Observable.cs), [`UGuiBindings`](Assets/Showcase/Scripts/Binding.UGUI/UGuiBindings.cs), [`ProductionBuildingViewModel`](Assets/Showcase/Scripts/Production/ProductionBuildingViewModel.cs), [`BuildingPanelView`](Assets/Showcase/Scripts/Demo/BuildingPanelView.cs) |
| **ScriptableObject feature config** | A timed production building (cycle time, output, storage, upgrade cost per level) tuned entirely in a `ProductionBuildingConfig` asset. A validator catches broken data, and a custom inspector shows errors plus derived balance numbers (units/min, coins/min, time to fill, time to afford the next level) so designers see the effect of a change without pressing Play. | [`ProductionBuildingConfig`](Assets/Showcase/Scripts/Production/ProductionBuildingConfig.cs), [`ProductionConfigValidator`](Assets/Showcase/Scripts/Production/ProductionConfigValidator.cs), [`ProductionBuildingConfigEditor`](Assets/Showcase/Editor/ProductionBuildingConfigEditor.cs) |
| **Debug / cheat menu** | Attribute-based commands (`[DebugCommand("Economy/Add 100 coins", KeyCode.F2)]`) discovered by reflection on instance or static methods, plus explicit registration. Duplicate paths and hotkey clashes fail loudly at registration. Everything is compiled out of release builds: the runtime code sits behind `#if DEVELOPMENT_BUILD \|\| UNITY_EDITOR`, and the attribute is `[Conditional]`, so its usages are stripped too. | [`DebugCommandRegistry`](Assets/Showcase/Scripts/DebugTools/DebugCommandRegistry.cs), [`DebugCommandAttribute`](Assets/Showcase/Scripts/DebugTools/DebugCommandAttribute.cs), [`DebugMenu`](Assets/Showcase/Scripts/DebugTools/DebugMenu.cs), [`GlobalCheats`](Assets/Showcase/Scripts/Demo/Cheats/GlobalCheats.cs), [`BuildingCheats`](Assets/Showcase/Scripts/Demo/Cheats/BuildingCheats.cs) |
| **Dependency injection (VContainer)** | A root `LifetimeScope` for project-wide services, a scene scope, and one child scope per building, each with deliberate Singleton / Scoped / Transient lifetimes. ScriptableObject configs are registered as instances, simulation runs from `ITickable` entry points instead of `MonoBehaviour.Update`, view-models are injected into views, and cheat commands are registered by container-built entry points. See [Dependency injection & scopes](#dependency-injection--scopes). | [`ProjectLifetimeScope`](Assets/Showcase/Scripts/Demo/Scopes/ProjectLifetimeScope.cs), [`DemoSceneScope`](Assets/Showcase/Scripts/Demo/Scopes/DemoSceneScope.cs), [`BuildingScopeInstaller`](Assets/Showcase/Scripts/Demo/Scopes/BuildingScopeInstaller.cs), [`DemoSceneStartup`](Assets/Showcase/Scripts/Demo/EntryPoints/DemoSceneStartup.cs) |
| **Dynamic UI system** | UI is created at runtime from a `UiCatalog` (view-model type to prefab) and managed as three element types: pooled **FloatingUI** that follows a world anchor (progress bar, `!` bubble), a **Screen** stack with a protected root (HUD, statistics), and an **Overlay** stack with modal backdrop, `hideOtherUi`, outside/backdrop/content close rules and input lock during transitions. Stack and visibility rules are pure C# (`UiStack<T>`, `UiVisibilityPolicy`, `UiClosePolicy`, `FloatingProjection`) and unit-tested; views are created through an `IUiViewFactory`, which the demo implements with VContainer so views keep `[Inject]`. See [Dynamic UI system](#dynamic-ui-system). | [`UiService`](Assets/Showcase/Scripts/UI/UiService.cs), [`UiStack`](Assets/Showcase/Scripts/UI/UiStack.cs), [`UiVisibilityPolicy`](Assets/Showcase/Scripts/UI/UiVisibilityPolicy.cs), [`UiCatalog`](Assets/Showcase/Scripts/UI/UiCatalog.cs), [`UiInstaller`](Assets/Showcase/Scripts/Demo/Scopes/UiInstaller.cs) |
| **Demo scene** | An isometric board generated at runtime (no art assets) with two animated production buildings (Bakery and Mill) sharing one wallet. Buildings bob while working, bounce and show floating `+1 Bread` text when a batch is done, show a progress bar, a `!` bubble when full, `+coins` on collect and grow taller on upgrade. The UI is a slim HUD (coins, one button per building with a live storage badge, a statistics button); a building's detail panel opens as an overlay from the HUD or by tapping the building, and upgrading asks for confirmation in a modal overlay. The scene, configs and root scope prefab are generated by [`DemoSceneBuilder`](Assets/Showcase/Editor/DemoSceneBuilder.cs), so they are reproducible and reviewable as code. | `Assets/Showcase/Scenes/Main.unity` |

## Architecture

Each system is its own assembly definition. Dependencies point one way: game features depend on
the binding library, never the reverse, and the binding core has no reference to `UnityEngine` at
all (`noEngineReferences: true`). Only the composition layer (`Showcase.Demo`) knows about
VContainer; the systems themselves are container-agnostic plain classes with constructor
parameters, so they are tested without any container.

```mermaid
flowchart LR
    subgraph Core["Pure C# (EditMode-tested)"]
        Binding["Showcase.Binding<br/>Observable, Command, DisposeBag"]
        Production["Showcase.Production<br/>Config + Validator, Wallet,<br/>ProductionBuilding, ViewModel"]
        Camera["Showcase.CameraControl<br/>CameraMath, PanZoomController"]
        Debug["Showcase.DebugTools<br/>DebugCommandRegistry"]
    end

    UGUI["Showcase.Binding.UGUI<br/>typed uGUI bindings, BindableView"]
    Demo["Showcase.Demo<br/>Scopes, Entry points, Views, Board, Cheats"]
    VContainer(["VContainer"])
    Editor["Showcase.Editor<br/>Config inspector, Scene builder"]

    UI["Showcase.UI<br/>UiService, UiStack, policies, UiCatalog"]

    Production --> Binding
    UGUI --> Binding
    UI --> UGUI
    Demo --> UI
    Demo --> UGUI
    Demo --> Production
    Demo --> Camera
    Demo --> Debug
    Demo --> VContainer
    Editor --> Demo
    Editor --> Production
```

Data flow for one frame of the demo:

```mermaid
sequenceDiagram
    participant Clock as ProductionTicker (ITickable)
    participant Model as ProductionBuilding
    participant VM as ProductionBuildingViewModel
    participant View as Panel / HUD button / Building visual

    Clock->>Model: Tick(deltaTime)
    Model-->>VM: Stored / Progress observables change, Produced signal fires
    VM-->>View: Storage text, Badge, IsFull, Collect.CanExecute, "+1 Bread"
    View->>View: label.text, fillAmount, interactable, bounce + floating text
    Note over View: Click -> Command.TryExecute -> Model.Collect -> Wallet.Coins -> HUD
```

## Dependency injection & scopes

The demo is composed with [VContainer](https://github.com/hadashiA/VContainer) (1.20.0, via git
URL in `Packages/manifest.json`). There are three levels of scope, and each registration's
lifetime is chosen for a reason:

```mermaid
flowchart TB
    subgraph Root["ProjectLifetimeScope (root, prefab via VContainerSettings, DontDestroyOnLoad)"]
        direction LR
        R1["Wallet · Singleton<br/>coins survive scene loads"]
        R2["IPointerInput → LegacyPointerInput · Singleton"]
        R3["CameraRigConfig · instance"]
        R4["DebugCommandRegistry · Singleton (dev only)"]
        R5["GlobalCheats · entry point (dev only)"]
        R6["DebugMenu · component on new GameObject (dev only)"]
        R7["IUiService → UiService, UiCatalog, UiGatedInput · Singleton<br/>UiRoot canvas is a child of the root prefab"]
    end

    subgraph Scene["DemoSceneScope (scene, parent = root)"]
        direction LR
        S1["IsometricBoard, PanZoomCamera, WalletView<br/>scene components, injected"]
        S2["ProductionStatistics, BuildingDirectory<br/>Singleton per scene"]
        S3["DemoSceneStartup · IStartable<br/>board → camera → building scopes"]
        S5["HudPresenter · IStartable<br/>opens the HUD through IUiService"]
        S4["BoardTapRouter · ITickable<br/>tap → building panel"]
    end

    subgraph Bakery["Bakery scope (child, created at runtime)"]
        direction LR
        B1["ProductionBuildingConfig · instance"]
        B2["ProductionBuilding · Scoped"]
        B3["ProductionBuildingViewModel · Transient"]
        B4["ProductionTicker · ITickable"]
        B5["BuildingCheats · IStartable + IDisposable"]
        B6["BuildingUiController · Scoped<br/>board visual + UI views from the catalog<br/>one Transient view-model each"]
    end

    Mill["Mill scope (child)<br/>same installer, different config"]

    Root --> Scene
    Scene --> Bakery
    Scene --> Mill
```

| Lifetime | Used for | Why |
| --- | --- | --- |
| **Singleton** (root) | `Wallet`, input, `DebugCommandRegistry` | One per app session; the player's coins and the cheat registry must outlive scene loads. |
| **Singleton** (root) | `IUiService`, `UiGatedInput` | Any manager, in any scope or scene, injects `IUiService` and opens its UI through it. The canvas is a child of the root scope prefab, so it is kept across loads with it, and screens and overlays are not tied to a scene; a scene that sets the root screen removes it on dispose. |
| **Singleton** (scene scope) | `ProductionStatistics`, `BuildingDirectory` | A Singleton registered in a child scope is one instance for that scope and its children: one statistics model and one tap directory per scene, shared by every building scope. |
| **Instance** | `CameraRigConfig`, `ProductionBuildingConfig`, `UiCatalog` | ScriptableObject assets authored by designers; the container hands out the asset, never a copy. Each building scope registers its own config, so the same installer serves every building. |
| **Scoped** (building) | `ProductionBuilding`, `BuildingUiController` | Exactly one per building scope, shared by its ticker, cheats, view-models and UI controller, and isolated from other buildings. |
| **Transient** | `ProductionBuildingViewModel` | Each building has four views (panel overlay, HUD button, floating status, board visual). Each gets its own view-model, and whoever shows the view owns its disposal (VContainer does not track transient disposables; the UI disposes it when the view closes), so views never share subscriptions. |

How the pieces use it:

- **Entry points instead of `Update`.** `ProductionTicker` is an `ITickable` driven by
  VContainer's player loop; `DemoSceneStartup` is an `IStartable` that runs the scene start-up
  in an explicit order rather than relying on `Start()` ordering between MonoBehaviours.
- **Views receive their view-model.** The UI system binds view-models to catalog views
  (`BuildingPanelView`, `HudView`, ...); the container injects whatever else a view needs, because
  `ContainerUiViewFactory` instantiates prefabs with `IObjectResolver.Instantiate`.
  `BuildingVisualView` is the one scene-created view with an `[Inject]` method.
- **Taps go through the container too.** `BoardTapRouter` turns a `TapDetector` tap into a world
  point, asks the scene's `BuildingDirectory` which building is there (each building's visual
  registers itself and unregisters on destroy) and toggles its panel through that building's `BuildingUiController`.
- **Child scopes per feature instance.** `DemoSceneStartup` calls
  `CreateChild(new BuildingScopeInstaller(config, panel))` for each building slot. Destroying the
  scene disposes every child scope, which unregisters that building's cheats automatically.
- **Cheats through the container.** `GlobalCheats` (attribute-discovered, root scope) and
  `BuildingCheats` (explicit, per-building paths like `Bakery/Fill storage`) are entry points
  that receive the `DebugCommandRegistry` by injection. All of it is behind
  `#if DEVELOPMENT_BUILD || UNITY_EDITOR`, so release builds register nothing.
- **Installers are testable.** `ProjectInstaller` and `BuildingScopeInstaller` split
  `InstallServices` from entry points, so [`CompositionTests`](Assets/Showcase/Tests/EditMode/CompositionTests.cs)
  build real containers in EditMode and assert the lifetimes above without touching the player loop.
- **DI stays at the edge.** `DebugMenu`, `PanZoomCamera` and all models have no VContainer
  dependency; they take plain constructor or `Initialize` arguments.

## Running it

1. Open the folder with **Unity 6000.3.10f1** (any Unity 6 version should work).
2. Open `Assets/Showcase/Scenes/Main.unity` and press Play.
3. Tap a building or its HUD button to open its panel; tap outside it or **X** to close it. **Upgrade** asks for confirmation
   (modal; tap the backdrop to cancel). **Stats** opens the statistics screen; Escape (Android back) closes the top overlay, then the top screen.
   Drag to pan, scroll or pinch to zoom, press <kbd>`</kbd> or <kbd>F1</kbd> (three-finger tap on a device) for the debug menu.
   Hotkeys: <kbd>F2</kbd> add coins, <kbd>F5</kbd> 10x speed; per-building cheats (finish cycle, fill storage, free upgrade) are in the menu.
4. Select `Assets/Showcase/Config/BakeryConfig.asset` or `MillConfig.asset` and change the levels. The inspector
   validates the data and previews the balance.

The project uses the legacy Input Manager (`Active Input Handling: Input Manager (Old)`) to stay
dependency-free. Swapping to the Input System only means implementing
[`IPointerInput`](Assets/Showcase/Scripts/CameraControl/PointerFrame.cs); the controller does not change.

### Tests

100 tests: 85 EditMode tests for the pure logic (binding and signals, camera math, gestures and
taps, config validation, production rules and events, view-model, UI stack, visibility and close
policies, floating projection, catalog validation, statistics, tap directory, debug command
registry) and the DI composition (lifetimes of the installers), plus 15 PlayMode tests that load
the real scene and check the scope hierarchy, the shared wallet, the HUD as root screen, overlays
opened from buildings, outside and backdrop clicks, the modal confirmation hiding and restoring the
HUD and floating UI, Back order, `PopToRoot` after a confirmed upgrade, the statistics screen and
floating pooling.

Run them from **Window > General > Test Runner**, or headless:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults-EditMode.xml
```

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults TestResults-PlayMode.xml
```

### Regenerating the scene and screenshot

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -quit -projectPath . -executeMethod Showcase.Editor.DemoSceneBuilder.Build
```

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -projectPath . -executeMethod Showcase.Editor.ReadmeScreenshot.Capture
```

The screenshot tool enters Play mode (the scopes only build at runtime), drives a known state through
the debug commands, writes `docs/screenshot.png`, `docs/screenshot-panel.png` and `docs/screenshot-modal.png`, and exits the editor itself,
so it runs without `-quit` and without `-nographics`.

Both are also under **Tools > Showcase** in the editor. Unity Hub must be running for batch mode (licensing), and the project must not be open in another editor.

## Dynamic UI system

Game code injects `IUiService` and asks for UI by view-model (`ui.Overlays.Push(viewModel, options)`),
never by prefab or path. A new manager follows the pattern of `HudPresenter`: an entry point that
receives the service and opens its views; nothing central has to change. The [`UiCatalog`](Assets/Showcase/Scripts/UI/UiCatalog.cs) asset maps each view-model type to
a prefab and an element type; its validator and custom inspector flag missing prefabs, duplicate
entries and prefabs without a matching `BindableView<T>`.

| Type | Behaviour | In the demo |
| --- | --- | --- |
| **FloatingUI** | Follows a world anchor (`Transform` + world offset + screen offset) in `LateUpdate` after the camera; hides or clamps off-screen; optional zoom scaling; pooled; disposing the handle hides it, a destroyed anchor hides it automatically. | Progress bar / `!` bubble above each building |
| **Screen** | Full-screen stack: `Push`, `Pop`, `PopToRoot`, `Replace`; the root cannot be popped; only the top is visible unless `keepPreviousVisible`. | HUD (root), statistics |
| **Overlay** | Centered stack with `Push` (returns a handle with a `Closed` signal and result), `Pop`, `PopToRoot`; options `modal`, `hideOtherUi`, `closeOnOutsideClick`, `closeOnBackdropClick`, `closeOnContentClick`, `backdropColor`. Only the top overlay reacts to clicks and one click closes at most one. | Building panel (non-modal), upgrade confirmation (modal, `hideOtherUi`) |

Layers, back to front: FloatingUI, Screen, Overlay. Back pops the top overlay, otherwise the top
screen, never the root. Pointer input is locked while views fade in or out, so a double tap cannot
push twice, and `UiGatedInput` reports no pointer to the camera and board taps while a modal is open.

`Showcase.UI` has no VContainer reference. It creates views through
[`IUiViewFactory`](Assets/Showcase/Scripts/UI/IUiViewFactory.cs); the demo's `ContainerUiViewFactory`
uses `IObjectResolver.Instantiate`, so views keep `[Inject]`. The caller owns a view-model unless it
passes `owned: true`, in which case the UI disposes it when the element closes. Views stay
`BindableView<TViewModel>` with no game logic.

## Design notes

- **Logic outside MonoBehaviours.** Camera gestures, production and the view-model are plain
  C# classes driven by `Tick(deltaTime)`, ticked by DI entry points. MonoBehaviours only adapt them to Unity, which is what
  makes the EditMode tests possible and cheap.
- **Read-only observables at the boundary.** Models own `Observable<T>` and expose
  `IReadOnlyObservable<T>`, so views cannot write state by accident.
- **State vs. events.** Observables carry state (storage, progress); `Signal<T>` carries one-shot
  events (produced, collected, upgraded) that drive effects and are never replayed to late subscribers.
- **Equality-gated notifications.** Setting an equal value is a no-op, so derived values and UI
  are only touched when something actually changed.
- **Frame-rate independent inertia.** Camera velocity decays exponentially (`v * e^(-k*dt)`),
  so the fling feels the same at 30 and 120 FPS. There is a test for it.
- **Fail loudly on bad data.** Invalid configs show in the inspector and the console; debug
  command clashes throw at registration time instead of silently shadowing each other.

## About this project

Built with AI assistance (Claude Code); reviewed and tested by the author.

## License

[MIT](LICENSE)
