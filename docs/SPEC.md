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
`FULL`), plus a **Stats** button. A building's detail panel opens as an overlay in the middle of the screen; at most one is open at a time.

| Action | Result |
| --- | --- |
| Drag (mouse or one finger) | Camera pans; on release it keeps gliding and slows down (inertia). |
| Mouse wheel / pinch | Zooms towards the cursor or pinch centre, within min/max limits. |
| Gesture started on a UI panel | Camera ignores it. |
| Tap a building / its HUD button | Opens its panel (tapping it again closes it; another building switches). |
| Tap outside the panel / **X** / Back | Closes the open panel. |
| **Stats** | Opens the production statistics screen; **Close** or Back returns to the HUD. |
| Time passes | Each building bobs while working and fills the progress bar above it. When a batch completes it bounces and a `+N Product` text floats up. When storage is full it stops, the bar is replaced by a bobbing `!` bubble and the HUD badge turns orange. |
| **Collect** | Stored goods become coins (`units × coinsPerUnit`); storage empties; `+N c` floats up from the building. |
| **Upgrade (N c)** | Asks for confirmation in a modal overlay (HUD and floating UI hidden; tap the backdrop or **Cancel** to cancel). **Upgrade** spends coins, moves to the next level (faster, more output, more storage), closes every overlay; the building grows taller with a bounce and `Level N!`. Disabled when unaffordable or at max level. |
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
| `ProjectLifetimeScope` (root) | `VContainerSettings` preloaded asset, `DontDestroyOnLoad` | `Wallet` (Singleton, starting coins), `IPointerInput` (Singleton), `CameraRigConfig` (instance); `IUiService` → `UiService` (Singleton), `UiGatedInput` (Singleton), `UiCatalog` (instance), `UiRoot` canvas (child of the root prefab); all registered in `ProjectInstaller`; dev: `DebugCommandRegistry` (Singleton), `GlobalCheats` (entry point), `DebugMenu` (component on new GameObject) |
| `DemoSceneScope` | scene object | board, camera (components); `ProductionStatistics`, `BuildingDirectory` (Singleton per scene); `DemoSceneStartup`, `HudPresenter` (`IStartable`, in this order), `BoardTapRouter` (`ITickable`) |
| Building scope ×N | `DemoSceneStartup` via `CreateChild(BuildingScopeInstaller)` | config (instance), `ProductionBuilding` (Scoped), `BuildingUiController` (Scoped), `ProductionBuildingViewModel` (Transient, one per view), `ProductionTicker` (`ITickable`), board visual (component); dev: `BuildingCheats` |

Start-up order (inside `DemoSceneStartup.Start`): validate configs → build board → initialize
camera with config, input and board bounds → for each `BuildingSlot`: create the board visual,
create the child scope (which injects the visual, whose floating status comes from the UI system,
and registers the visual in the `BuildingDirectory`) → push the HUD as the root screen.

### 3.6 Demo composition and tooling

- `IsometricBoard` generates diamond tiles procedurally (no art assets).
- `BuildingVisualView` draws each building as a stack of diamond slices (solid block, lighter
  roof) whose height grows with level, plus `FloatingText` effects (the progress bar and `!`
  bubble are FloatingUI, section 7); sorting order derives from tile depth so nearer buildings draw on top.
- UI: all of it comes from the `UiCatalog` (section 7): `HudView` (root screen with the coin
  counter and a `BuildingHudButton` per building), `StatisticsView`, `BuildingPanelView` and
  `UpgradeConfirmView` overlays, `BuildingStatusView` floating above each building.
- `DemoSceneBuilder` generates `Main.unity`, the config assets, the UI prefabs and catalog, the
  root scope prefab and `VContainerSettings`, and registers the scene in build settings.
- `ReadmeScreenshot` enters Play mode, drives a known state through cheats and the UI, renders
  `docs/screenshot.png` (board), `docs/screenshot-panel.png` (building overlay) and
  `docs/screenshot-modal.png` (upgrade confirmation) at 1080x1920 and exits.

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
  production and its events, view-model, UI stack, visibility and close policies, floating
  projection, catalog validation, statistics, tap directory, debug registry and DI composition;
  PlayMode for scope hierarchy, shared wallet, HUD, overlay, modal, Back and floating behaviour
  and UI/cheat wiring.
- Batch-mode test runs must pass before pushing.
- README covers each system, architecture and scope diagrams, run/test instructions and an
  AI-assistance note.

## 6. Open items

- Record `docs/demo.gif` (pan, pinch/wheel zoom, debug menu) and replace the README placeholder.
- Optional: Input System backend implementing `IPointerInput`.
- Optional: GitHub Actions workflow running the test suites (needs a Unity license secret).

## 7. Dynamic UI system

Status: **implemented** (`Showcase.UI`, demo migrated). Implementation prompt: [prompts/ui-system.md](prompts/ui-system.md).

Where the text below left room, the implementation reads it as follows:

- **Click handling.** Outside, backdrop and content clicks are evaluated on pointer *press*. For a modal overlay an outside click is a backdrop click (`closeOnBackdropClick || closeOnOutsideClick`). A pointer press that closes a modal keeps world input blocked until it is released, so the release cannot become a board tap. `UiService.ClosedByCurrentPress` lets the building controller tell "tap again to close" from "reopen".
- **Pop timing.** The stack changes and `Closed` fires immediately; the view is destroyed (and an owned view-model disposed) after the hide animation. Animations are a fade plus scale, per element via `animate` on the options, and `UiService.TransitionSeconds` sets the length.
- **Input lock.** While a view animates, a full-screen blocker swallows pointer input and Back / click handling is skipped. Programmatic `Push` / `Pop` are never refused; duplicate pushes of the same view-model are the guard against double taps.
- **Duplicate push.** A second push of a view-model that is already open brings it to the top; `allowDuplicate` on the options opens another copy.
- **Scope.** The UI service lives in the root scope as `IUiService`, together with its canvas (a child of the root scope prefab, which survives scene loads), so any manager can inject it. The scene sets `WorldCamera` and removes its root screen on dispose (`Screens.Reset`). Views are created by the root container and can inject root services only.
- **Root screen.** `Screens.SetRoot` is called once; `Replace` refuses to replace the root.
- **Catalog.** Entries store the view-model type as `"Namespace.Type, Assembly"` text; lookup is by the static type passed to `Push` / `Show`.
- **Floating placement.** Zoom scaling is relative to the orthographic size when the element was shown. Positions go through the canvas camera, so the UI works in overlay and camera canvases.

### 7.1 Goal

Create UI elements at runtime from a catalog instead of placing them in the scene, and manage
them through three element types with clear rules for layering, stacking, input and visibility.
Game code asks for UI by view-model ("show this building's panel"), never by prefab or path.

### 7.2 Element types

| Type | Purpose | Position | Stack | Examples in the demo |
| --- | --- | --- | --- | --- |
| **FloatingUI** | Information attached to a world object | Follows a world anchor (`Transform` + world offset + screen offset) every frame | No; any number at once, pooled | Progress bar, `!` bubble, name tag above a building |
| **Screen** | Persistent, full-screen UI layers | Full screen | Yes: push / pop / pop to root; the root cannot be popped | HUD (root), a statistics screen |
| **Overlay** | Content opened over the current scene and screen | Centered on screen | Yes: push / pop / pop to root (closes all overlays) | Building panel, upgrade confirmation |

### 7.3 Layering

Back to front: `FloatingUI` → `Screen` → `Overlay` (each overlay on its own sub-layer with its
own backdrop). A pushed overlay or screen is always in front of the previous one.

### 7.4 FloatingUI

- `Show(viewModel, anchor, options)` returns a handle; disposing the handle hides it and returns the view to the pool.
- Position is updated after the camera moves (`LateUpdate`, after `PanZoomCamera`), via the world-to-screen projection of the active camera.
- Options: world offset, screen offset (pixels), hide when the anchor is off-screen or clamp to the screen edge, optional scaling with camera zoom (min/max).
- Destroying the anchor hides the floating element automatically.
- Floating elements never block camera input except on their own interactive parts.

### 7.5 Screen stack

- `Push(viewModel, options)`, `Pop()`, `PopToRoot()`, `Replace(viewModel)`.
- By default only the top screen is visible; option `keepPreviousVisible` keeps the one below visible (for partial screens).
- The root screen (HUD) is set at start-up and cannot be popped; `PopToRoot()` leaves only the root.

### 7.6 Overlay stack

- `Push(viewModel, options)` returns a handle with a `Closed` signal (and an optional result value); `Pop()`, `PopToRoot()` close the top or all overlays.
- Centered over the current screen; content size comes from the prefab.
- `OverlayOptions`:

| Option | Default | Meaning |
| --- | --- | --- |
| `modal` | `false` | A backdrop blocks input to everything behind the overlay (scene, floating UI, screens, lower overlays). |
| `hideOtherUi` | `false` | While this overlay is in the stack, FloatingUI and Screen layers are hidden (and non-interactive); they come back when it is popped. |
| `closeOnOutsideClick` | `false` | A click/tap outside the overlay content closes it. With `modal: false` the click also passes through to whatever is behind it. |
| `closeOnBackdropClick` | `true` when modal | For modal overlays: tapping the backdrop closes the overlay. |
| `closeOnContentClick` | `false` | Tapping anywhere on the overlay content closes it (info/toast-style overlays). |
| `backdropColor` | semi-transparent black | Backdrop color for modal overlays. |

- Only the top overlay reacts to outside/backdrop clicks; one click closes at most one overlay.
- While any modal overlay is open, camera pan/zoom and board taps are disabled.

### 7.7 Navigation and input

- Back (Escape on desktop, the Android back button): pops the top overlay; if there is none, pops the top screen; on the root screen it does nothing.
- Input is locked during show/hide transitions so a double tap cannot push twice.
- `Push` of a view that is already open in the same stack brings it to the top instead of opening a second copy (configurable).

### 7.8 Dynamic creation

- A `UiCatalog` ScriptableObject maps each view-model type to a view prefab and an element type (Floating / Screen / Overlay). The catalog has a validator (missing prefab, duplicate entries, prefab without a matching view component) with the same custom-inspector treatment as the production config.
- Views are instantiated through an `IUiViewFactory` interface. The UI assembly does not depend on VContainer; the Demo layer implements the factory with `IObjectResolver.Instantiate`, so views still receive `[Inject]`.
- View-models are created by the caller and passed in; the UI system binds them (`BindableView`) and disposes the view's bindings when the element closes. The caller owns the view-model's lifetime unless it is passed with `owned: true`.
- FloatingUI views are pooled; Screen and Overlay views are created on push and destroyed on pop (optional pooling per catalog entry).
- Optional show/hide animations (fade/scale) per element; `Pop` completes after the hide animation.

### 7.9 Architecture constraints

- New assembly `Showcase.UI` (references `Showcase.Binding`, `Showcase.Binding.UGUI`, `Unity.ugui`; no VContainer).
- Stack and visibility logic are pure C# (`UiStack<T>`, a visibility policy that computes "what is visible and interactive" from both stacks and the open floating elements), unit-tested in EditMode.
- Registration: `ProjectInstaller` in `Showcase.Demo` registers the UI service (`IUiService`) as a root-scope Singleton and the catalog as an instance, next to every other project-wide service.

### 7.10 Demo migration

- HUD becomes the root Screen; building panels become non-modal Overlays with `closeOnOutsideClick: true`.
- The progress bar and `!` bubble above buildings become FloatingUI (the building block itself stays a world sprite).
- New: an upgrade confirmation as a modal Overlay with `hideOtherUi: true` and `closeOnBackdropClick: true`, pushed on top of the building panel (shows stacking and `PopToRoot`).
- New: a statistics Screen pushed from the HUD, showing production totals (shows the Screen stack and Back).
- `UiPopups` and the hand-built panels in `DemoSceneBuilder` are removed.

### 7.11 Acceptance criteria

- EditMode tests: stack operations (push, pop, pop to root, replace, root protection, duplicate push), visibility policy (modal, `hideOtherUi`, nested overlays), close rules (outside, backdrop, content, only top overlay), catalog validation, floating-anchor projection math (on-screen, off-screen, clamping).
- PlayMode tests: HUD is the root screen; tapping a building opens its overlay; outside click closes it; the modal confirmation hides HUD and floating UI and restores them on close; Back pops in the right order; `PopToRoot` closes everything.
- No scene-placed panels remain; all UI comes from the catalog.
- README, this spec and `docs/CLAUDE.md` updated; screenshots regenerated, including one with the modal open.
