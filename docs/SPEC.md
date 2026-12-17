# SPEC – Unity Systems Showcase

## 1. Purpose

A public, original Unity sample that shows the client-side systems the author built on shipped
mobile games, whose code is under NDA. It is linked from the author's portfolio and LinkedIn,
so the audience is hiring managers and senior engineers who will spend about ten minutes reading it.

**Success criteria**

- A reader understands each system from the README and one or two files.
- Pure logic is covered by EditMode tests; the scene wiring by PlayMode smoke tests.
- The project opens and runs in Unity 6 with no extra setup beyond package resolution.
- No code or assets from any employer's game.

**Non-goals:** art, audio, save/load, networking, monetization, production-scale content.

## 2. Demo experience

A portrait mobile-style screen with an isometric 12x12 board and two animated production
buildings (Bakery, Mill). The UI is a slim HUD so the board stays visible: a coin counter at the
top, and at the bottom one button per building with a live storage badge (`3/5`, or an orange
`FULL`). A building's detail panel opens as a popup above the HUD; at most one is open at a time.

| Action | Result |
| --- | --- |
| Drag (mouse or one finger) | Camera pans; on release it keeps gliding and slows down (inertia). |
| Mouse wheel / pinch | Zooms towards the cursor or pinch centre, within min/max limits. |
| Gesture started on a UI panel | Camera ignores it. |
| Tap a building / its HUD button | Opens its panel (tapping it again closes it; another building switches). |
| Tap empty board / **X** | Closes the open panel. |
| Time passes | Each building bobs while working and fills the progress bar above it. When a batch completes it bounces and a `+N Product` text floats up. When storage is full it stops, the bar is replaced by a bobbing `!` bubble and the HUD badge turns orange. |
| **Collect** | Stored goods become coins (`units × coinsPerUnit`); storage empties; `+N c` floats up from the building. |
| **Upgrade (N c)** | Spends coins, moves to the next level (faster, more output, more storage); the building grows taller with a bounce and `Level N!`. Disabled when unaffordable or at max level. |
| <kbd>`</kbd> / <kbd>F1</kbd> / three-finger tap | Toggles the debug menu (dev builds and editor only). |
| <kbd>F2</kbd> / <kbd>F5</kbd> | Add 100 coins / toggle 10x game speed. |

## 3. Systems

### 3.1 Pan / zoom camera (`Showcase.CameraControl`)

- Input arrives as a `PointerFrame` (pressed count, two positions, scroll, over-UI flag) from an
  `IPointerInput`. The default implementation uses the legacy Input Manager (touch first, mouse fallback).
- `PanZoomController` is a pure state machine:
  - one pointer: drag after a pixel threshold, velocity sampled from the last movement;
  - zero pointers: inertia with exponential, frame-rate independent decay and a stop speed;
  - two pointers: pinch zoom by distance ratio plus pan by midpoint movement;
  - scroll: multiplicative zoom around the cursor.
- After every tick: ortho size clamped to `[min, min(max, size that fits the bounds)]`, position
  clamped so the view stays inside the padded board bounds (centred if the view is larger),
  velocity zeroed on any clamped axis.
- `TapDetector`: one pointer pressed and released within the drag threshold and 0.4 s, not over
  UI, not part of a pinch. Shares the threshold with the camera, so a press is a tap or a pan, never both.
- Tuning lives in the `CameraRigConfig` ScriptableObject (`PanZoomSettings`), live-editable in Play mode.

### 3.2 Reactive UI binding (`Showcase.Binding`, `Showcase.Binding.UGUI`)

- `Observable<T>` notifies only on real changes (equality comparer); subscribers get the
  current value immediately by default; unsubscribing during notification is safe.
- `IReadOnlyObservable<T>` is what models expose and views consume.
- `Select` and `CombineWith` create `DerivedObservable<T>`s that own their upstream subscriptions.
- `Command` = action + observable `CanExecute`; `TryExecute` refuses when disabled.
- `Signal<T>` / `ISignal<T>`: one-shot events with disposable subscriptions and `Select`; no replay.
- `DisposeBag` collects subscriptions; `BindableView<TViewModel>` releases them on re-bind and destroy.
- uGUI bindings: text, formatted text, image fill, colour, active state, interactable, button-to-command.

### 3.3 ScriptableObject feature config (`Showcase.Production`)

- `ProductionBuildingConfig`: display name, product name, tint, coins per unit, list of levels
  (`cycleSeconds`, `outputPerCycle`, `storageCapacity`, `upgradeCost`).
- Validation rules (`ProductionConfigValidator`): non-empty name; coins per unit > 0; at least
  one level; cycle > 0; output > 0; storage ≥ output; upgrade cost > 0 on every level but the
  last; storage never decreases between levels.
- Custom inspector shows the errors plus per-level units/min, coins/min, time to fill and time
  to afford the next level.
- Runtime model `ProductionBuilding`: `Tick` accumulates time, completes as many cycles as fit,
  stops at capacity (progress 0 while full); `Collect`, `TryUpgrade`, `CompleteCurrentCycle`.
  Signals: `Produced(units)` once per tick that added goods, `Collected(coins)`, `Upgraded(levelIndex)`.
- `ProductionBuildingViewModel` exposes display-ready strings (title, rate, storage, badge,
  upgrade label), `Progress`, `IsFull`, `LevelNumber`, formatted signals (`+1 Bread`, `+10 c`,
  level) and two commands.

### 3.4 Debug / cheat tooling (`Showcase.DebugTools`)

- `[DebugCommand(path, hotkey)]` on parameterless instance or static methods; the attribute is
  `[Conditional]` so usages vanish from release builds.
- `DebugCommandRegistry`: explicit or reflection-based registration, disposable handles,
  all-or-nothing `RegisterMethods`, errors on duplicate paths, hotkey clashes and methods with parameters.
- `DebugMenu`: IMGUI window grouped by category, DPI-scaled, hotkey dispatch, receives its
  registry via `Initialize`.
- Everything except the attribute is compiled only with `DEVELOPMENT_BUILD || UNITY_EDITOR`.

### 3.5 Dependency injection (`Showcase.Demo`, VContainer 1.20.0)

| Scope | Created by | Registrations |
| --- | --- | --- |
| `ProjectLifetimeScope` (root) | `VContainerSettings` preloaded asset, `DontDestroyOnLoad` | `Wallet` (Singleton, starting coins), `IPointerInput` (Singleton), `CameraRigConfig` (instance); dev: `DebugCommandRegistry` (Singleton), `GlobalCheats` (entry point), `DebugMenu` (component on new GameObject) |
| `DemoSceneScope` | scene object | board, camera, wallet view (components); `UiPopups`, `BuildingDirectory` (Singleton per scene); `DemoSceneStartup` (`IStartable`), `BoardTapRouter` (`ITickable`) |
| Building scope ×N | `DemoSceneStartup` via `CreateChild(BuildingScopeInstaller)` | config (instance), `ProductionBuilding` (Scoped), `ProductionBuildingViewModel` (Transient, one per view), `ProductionTicker` (`ITickable`), popup panel, HUD button and board visual (components); dev: `BuildingCheats` |

Start-up order (inside `DemoSceneStartup.Start`): validate configs → build board → initialize
camera with config, input and board bounds → for each `BuildingSlot`: create the board visual,
create the child scope (which injects the panel, HUD button and visual, and registers the visual
in the `BuildingDirectory`).

### 3.6 Demo composition and tooling

- `IsometricBoard` generates diamond tiles procedurally (no art assets).
- `BuildingVisualView` draws each building as a stack of diamond slices (solid block, lighter
  roof) whose height grows with level, plus a world-space progress bar, a `!` bubble and
  `FloatingText` effects; sorting order derives from tile depth so nearer buildings draw on top.
- UI: `WalletView` (top), `BuildingHudButton` per building (bottom bar), `BuildingPanelView`
  popups (start hidden) managed by `UiPopups`.
- `DemoSceneBuilder` generates `Demo.unity`, the config assets, the root scope prefab and
  `VContainerSettings`, and registers the scene in build settings.
- `ReadmeScreenshot` enters Play mode, drives a known state through cheats, renders
  `docs/screenshot.png` (board) and `docs/screenshot-panel.png` (popup open) at 1080x1920 and exits.

## 4. Default balance

| Building | Level | Cycle | Output | Storage | Upgrade cost | Coins/unit |
| --- | --- | --- | --- | --- | --- | --- |
| Bakery (Bread) | 1 | 5 s | 1 | 5 | 20 | 2 |
| | 2 | 4 s | 2 | 10 | 60 | |
| | 3 | 3 s | 3 | 20 | – | |
| Mill (Flour) | 1 | 8 s | 1 | 4 | 40 | 5 |
| | 2 | 6 s | 2 | 8 | – | |

Starting coins: 10. Camera defaults: ortho size 2–12, wheel speed 0.15, inertia damping 5,
stop speed 0.05, drag threshold 8 px, bounds padding 1.

## 5. Quality requirements

- One asmdef per system; dependencies point inward (Demo → systems → Binding).
- No VContainer outside the composition layer; no static mutable state in runtime systems.
- Tests: EditMode for binding and signals, camera math, gestures and taps, validation,
  production and its events, view-model, popups and tap directory, debug registry and DI
  composition; PlayMode for scope hierarchy, shared wallet, HUD/popup behaviour, building
  visuals and UI/cheat wiring.
- Batch-mode test runs must pass before pushing.
- README covers each system, architecture and scope diagrams, run/test instructions and an
  AI-assistance note.

## 6. Open items

- Record `docs/demo.gif` (pan, pinch/wheel zoom, debug menu) and replace the README placeholder.
- Optional: Input System backend implementing `IPointerInput`.
- Optional: GitHub Actions workflow running the test suites (needs a Unity license secret).
