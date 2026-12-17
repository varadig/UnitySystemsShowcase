# Prompt: dynamic UI system

Copy everything below the line into a coding-agent session started in the repository root.

---

Implement the dynamic UI system specified in `docs/SPEC.md`, section 7, in this Unity 6
project (6000.3.10f1). Read `docs/CLAUDE.md`, `docs/SPEC.md` and `README.md` first and follow
their rules: English only, `Showcase.*` namespaces, one asmdef per system, comments only for a
non-obvious why, no AI attribution in commits, small logical commits pushed to `main`.

## What to build

A UI system that creates UI elements at runtime from a catalog and manages three element types:

1. **FloatingUI**: attached to a world object. Follows a world anchor (Transform + world offset
   + screen offset) after the camera moves; hides or clamps when the anchor is off-screen;
   optional zoom scaling; pooled; disposing the returned handle hides it; a destroyed anchor
   hides it automatically.
2. **Screen**: full-screen persistent layers such as the HUD. A stack with `Push`, `Pop`,
   `PopToRoot` and `Replace`. The root screen (HUD) cannot be popped. Only the top screen is
   visible unless `keepPreviousVisible` is set.
3. **Overlay**: opened over the current scene and screen, centered. A stack with `Push`, `Pop`
   and `PopToRoot` (closes all overlays). `Push` returns a handle with a `Closed` signal and an
   optional result. Options: `modal` (backdrop blocks all input behind it, including camera and
   board taps), `hideOtherUi` (hides FloatingUI and Screen layers while the overlay is in the
   stack, restores them on pop), `closeOnOutsideClick`, `closeOnBackdropClick` (modal only),
   `closeOnContentClick`, `backdropColor`. Only the top overlay reacts to outside or backdrop
   clicks, and one click closes at most one overlay.

Layer order back to front: FloatingUI, Screen, Overlay. Back (Escape / Android back) pops the
top overlay, otherwise the top screen, never the root. Lock input during show/hide transitions.

## Constraints

- New assembly `Showcase.UI` (references `Showcase.Binding`, `Showcase.Binding.UGUI`,
  `Unity.ugui`). It must not reference VContainer.
- Pure C# for the stack (`UiStack<T>`) and for a visibility policy that computes what is visible
  and interactive from both stacks and the open floating elements. Unit-test both in EditMode
  without a scene.
- `UiCatalog` ScriptableObject: view-model type → prefab + element type. Add a validator and a
  custom inspector like `ProductionBuildingConfigEditor`, with EditMode tests.
- Instantiate views through an `IUiViewFactory` interface. In `Showcase.Demo`, implement it with
  VContainer's `IObjectResolver.Instantiate` so views keep `[Inject]`, and register the UI
  service (scene-scope Singleton) and the catalog (instance) in a `UiInstaller`.
- Views stay `BindableView<TViewModel>`: no game logic, data only through bindings. The caller
  owns the view-model unless it passes `owned: true`.
- Use the existing `Observable<T>`, `Signal<T>`, `Command` and `DisposeBag`. Do not add
  third-party UI or tween packages.
- Generate prefabs and the catalog asset from code (extend `DemoSceneBuilder` or add a
  `UiPrefabBuilder`), so they stay reproducible like the scene.

## Demo migration

- HUD → root Screen. Building panels → non-modal Overlays with `closeOnOutsideClick: true`,
  opened by tapping the building or its HUD button.
- Progress bar and `!` bubble above buildings → FloatingUI. The building block stays a sprite.
- New modal Overlay: upgrade confirmation (`hideOtherUi: true`, `closeOnBackdropClick: true`),
  pushed on top of the building panel. Confirm upgrades and closes everything (`PopToRoot`).
- New Screen: production statistics pushed from a HUD button, closed with Back or a close button.
- Remove `UiPopups` and the hand-built panels; keep `BuildingDirectory` and `BoardTapRouter`,
  but route through the new overlay stack and respect the modal input block.

## Workflow

1. Before writing code, write a short plan (types, files, assemblies, test list) and check it
   against SPEC section 7. If the spec is ambiguous, pick the simplest reading, state it in the
   plan, and record it in the spec.
2. Implement in small commits: pure stack and policy with tests → catalog and validator →
   runtime service and layers → FloatingUI → Screen stack → Overlay stack and options → demo
   migration → docs.
3. Unity Hub must be running, and the project must not be open in an editor. Then run:
   - `-executeMethod Showcase.Editor.DemoSceneBuilder.Build` (batch mode, `-quit`)
   - EditMode and PlayMode tests (`-runTests -testPlatform EditMode|PlayMode`)
   - `-executeMethod Showcase.Editor.ReadmeScreenshot.Capture` (no `-quit`, no `-nographics`),
     extended with a third screenshot showing the modal confirmation.
   Look at every screenshot before committing.
4. Done when every acceptance criterion in SPEC 7.11 is met, all tests pass, no new compiler
   warnings come from `Showcase.*`, and README, SPEC (mark section 7 as implemented) and
   `docs/CLAUDE.md` are updated.
