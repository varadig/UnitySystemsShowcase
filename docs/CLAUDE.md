# CLAUDE.md – UnitySystemsShowcase

Guidance for AI coding agents working in this repository. The product spec is in [SPEC.md](SPEC.md).

## What this repo is

A public portfolio sample (Unity 6000.3.10f1, C#) that a hiring manager should be able to read in
about ten minutes. Readability beats feature count. Every change must keep the code small, clean
and self-explanatory.

## Layout

| Path | Assembly | Notes |
| --- | --- | --- |
| `Assets/Showcase/Scripts/Binding` | `Showcase.Binding` | Pure C#, `noEngineReferences: true`. Never add `UnityEngine` here. |
| `Assets/Showcase/Scripts/Binding.UGUI` | `Showcase.Binding.UGUI` | uGUI adapters, `BindableView<T>`. |
| `Assets/Showcase/Scripts/CameraControl` | `Showcase.CameraControl` | `CameraMath`, `PanZoomController` (pure), `PanZoomCamera` (thin MonoBehaviour). |
| `Assets/Showcase/Scripts/UI` | `Showcase.UI` | Dynamic UI: `UiService` (floating, screens, overlays), pure `UiStack<T>` / `UiVisibilityPolicy` / `UiClosePolicy` / `FloatingProjection`, `UiCatalog` + validator. No VContainer. |
| `Assets/Showcase/Scripts/Production` | `Showcase.Production` | Config SO, validator, `Wallet`, `ProductionBuilding`, view-model. |
| `Assets/Showcase/Scripts/DebugTools` | `Showcase.DebugTools` | Registry, attribute, IMGUI menu. Dev-only code behind `#if DEVELOPMENT_BUILD \|\| UNITY_EDITOR`. |
| `Assets/Showcase/Scripts/Demo` | `Showcase.Demo` | Composition layer: VContainer scopes, installers, entry points, UI view-models and views (`Ui/`), visuals, cheats, board. |
| `Assets/Showcase/Editor` | `Showcase.Editor` | Config inspector, `DemoSceneBuilder`, `ReadmeScreenshot`. |
| `Assets/Showcase/Tests/EditMode` | `Showcase.Tests.EditMode` | Pure logic + composition tests. |
| `Assets/Showcase/Tests/PlayMode` | `Showcase.Tests.PlayMode` | Scene smoke tests. |

## Rules

- **Only `Showcase.Demo` (and Editor/tests) may reference VContainer.** Models, camera, binding
  and debug tools stay container-agnostic: constructor parameters or `Initialize(...)`, no
  `[Inject]`, no statics/singletons.
- **Logic lives in plain C# classes** driven by `Tick(deltaTime)`; MonoBehaviours only adapt.
  New logic gets EditMode tests.
- **UI is created from the catalog.** Inject `IUiService` (root scope) and ask it for floating, screen or overlay UI by view-model; never place panels in the scene or reference prefabs from game code. New UI = view-model + `BindableView` + prefab in `DemoSceneBuilder` + catalog entry.
- **Views have no game logic.** They bind to view-model observables and signals through
  `UGuiBindings` and put every subscription into the `DisposeBag`. Data never flows through
  `Update`; only pure animation (bounce, bob, floating text) may use it.
- **State vs. events:** use `Observable<T>` for state and `Signal<T>` for one-shot events.
- **Lifetimes are deliberate.** Root = Singleton services that survive scene loads; building
  scope = Scoped model; view-model = Transient (the view disposes it). Explain any new lifetime
  choice in the README table.
- **Project-wide services are registered in one place:** `ProjectInstaller`, in the root scope on the `ProjectLifetimeScope` prefab (kept across scene loads; the UI canvas is its child). Scene and building scopes register only what is scene- or building-local.
- **Installers split `InstallServices` from entry points** so `CompositionTests` can build
  containers without the player loop.
- **Cheats** are registered by container-built entry points and compiled out of release builds.
  Hotkeys must not clash (the registry throws).
- **The scene, configs and root scope prefab are generated** by `DemoSceneBuilder`. Change the
  builder and re-run it instead of editing `Main.unity` by hand.
- **Code style:** English, namespaces `Showcase.*`, `_camelCase` private fields, comments only
  for a non-obvious *why*. No AI attribution in commits, code or PRs.
- **Commits:** small and logical, imperative subject line, pushed to `main`.

## Commands

Unity Hub must be running, otherwise batch mode fails with "No valid Unity Editor license found".

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe"
```

```powershell
& $unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults-EditMode.xml
```

```powershell
& $unity -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults TestResults-PlayMode.xml
```

```powershell
& $unity -batchmode -nographics -quit -projectPath . -executeMethod Showcase.Editor.DemoSceneBuilder.Build
```

```powershell
& $unity -batchmode -projectPath . -executeMethod Showcase.Editor.ReadmeScreenshot.Capture
```

The screenshot tool enters Play mode, writes `docs/screenshot.png`, `docs/screenshot-panel.png` and `docs/screenshot-modal.png`,
and exits the editor itself: no `-quit`, no `-nographics`. Batch mode fails if the project is
open in an editor; starting Unity Hub may reopen the last project automatically.
The editor log contains an internal `SearchDatabase` `ArgumentOutOfRangeException` on startup; it
is harmless.

## Definition of done

1. EditMode and PlayMode suites pass in batch mode (currently 85 + 15).
2. No new compiler warnings from `Showcase.*` assemblies.
3. If the scene, UI or visuals changed: scene rebuilt, screenshots regenerated and looked at.
4. README updated when a system, lifetime, hotkey or test count changes.
