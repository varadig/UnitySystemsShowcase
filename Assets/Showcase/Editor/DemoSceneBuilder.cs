using System.Linq;
using Showcase.CameraControl;
using Showcase.Demo;
using Showcase.Production;
using Showcase.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VContainer.Unity;

namespace Showcase.Editor
{
    /// <summary>
    /// Builds the demo scene, its config assets and the VContainer root scope from code, so the
    /// committed scene is reproducible and reviewable. Run from the menu or in batch mode:
    /// <c>Unity -batchmode -quit -projectPath . -executeMethod Showcase.Editor.DemoSceneBuilder.Build</c>
    /// </summary>
    public static class DemoSceneBuilder
    {
        private const string ConfigFolder = "Assets/Showcase/Config";
        private const string ScenePath = "Assets/Showcase/Scenes/Main.unity";
        private const string UiPrefabFolder = "Assets/Showcase/Prefabs/Ui";
        private const string UiCatalogPath = "Assets/Showcase/Config/UiCatalog.asset";
        private const string RootScopePrefabPath = "Assets/Showcase/Prefabs/ProjectLifetimeScope.prefab";
        private const string VContainerSettingsPath = "Assets/Showcase/Config/VContainerSettings.asset";

        private static Font _font;

        [MenuItem("Tools/Showcase/Rebuild Demo Scene")]
        public static void Build()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // NewScene unloads unreferenced assets, so create the scene before touching the configs.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var bakeryConfig = LoadOrCreate<ProductionBuildingConfig>($"{ConfigFolder}/BakeryConfig.asset");
            var millConfig = LoadOrCreate<ProductionBuildingConfig>($"{ConfigFolder}/MillConfig.asset", ConfigureMill);
            var cameraConfig = LoadOrCreate<CameraRigConfig>($"{ConfigFolder}/CameraRigConfig.asset");
            var catalog = CreateUiCatalog();
            var uiRootPrefab = CreateUiRootPrefab();
            CreateRootScope(cameraConfig, catalog, uiRootPrefab);

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(PanZoomCamera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(1.25f, 2.3f, -10f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.2f, 0.26f);

            var board = new GameObject("Board", typeof(IsometricBoard)).GetComponent<IsometricBoard>();

            var sceneScope = new GameObject("DemoSceneScope", typeof(DemoSceneScope)).GetComponent<DemoSceneScope>();
            var serialized = new SerializedObject(sceneScope);
            serialized.FindProperty("board").objectReferenceValue = board;
            serialized.FindProperty("panZoomCamera").objectReferenceValue = cameraObject.GetComponent<PanZoomCamera>();
            var buildings = serialized.FindProperty("buildings");
            buildings.arraySize = 2;
            SetSlot(buildings.GetArrayElementAtIndex(0), bakeryConfig, new Vector2Int(5, 5));
            SetSlot(buildings.GetArrayElementAtIndex(1), millConfig, new Vector2Int(8, 3));
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"Demo scene written to {ScenePath}");
        }

        private static void SetSlot(SerializedProperty slot, ProductionBuildingConfig config, Vector2Int tile)
        {
            slot.FindPropertyRelative("config").objectReferenceValue = config;
            slot.FindPropertyRelative("tile").vector2IntValue = tile;
        }

        /// <summary>Builds every UI prefab and maps its view-model type to it in the catalog.</summary>
        private static UiCatalog CreateUiCatalog()
        {
            System.IO.Directory.CreateDirectory(UiPrefabFolder);
            var hud = SavePrefab(CreateHudPrefab(), "Hud");
            var statistics = SavePrefab(CreateStatisticsPrefab(), "Statistics");
            var buildingPanel = SavePrefab(CreateBuildingPanelPrefab(), "BuildingPanel");
            var upgradeConfirm = SavePrefab(CreateUpgradeConfirmPrefab(), "UpgradeConfirm");
            var buildingStatus = SavePrefab(CreateBuildingStatusPrefab(), "BuildingStatus");

            var catalog = LoadOrCreate<UiCatalog>(UiCatalogPath);
            var serialized = new SerializedObject(catalog);
            var entries = serialized.FindProperty("entries");
            var items = new (System.Type viewModel, GameObject prefab, UiElementKind kind)[]
            {
                (typeof(HudViewModel), hud, UiElementKind.Screen),
                (typeof(StatisticsViewModel), statistics, UiElementKind.Screen),
                (typeof(BuildingPanelViewModel), buildingPanel, UiElementKind.Overlay),
                (typeof(UpgradeConfirmViewModel), upgradeConfirm, UiElementKind.Overlay),
                (typeof(BuildingStatusViewModel), buildingStatus, UiElementKind.Floating)
            };
            entries.arraySize = items.Length;
            for (var i = 0; i < items.Length; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("viewModelType").stringValue = UiCatalog.TypeName(items[i].viewModel);
                entry.FindPropertyRelative("prefab").objectReferenceValue = items[i].prefab;
                entry.FindPropertyRelative("kind").enumValueIndex = (int)items[i].kind;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            foreach (var error in catalog.Validate())
                Debug.LogError($"[UiCatalog] {error}", catalog);
            return catalog;
        }

        /// <summary>The canvas and event system the root scope instantiates once and keeps across scene loads.</summary>
        private static UiRoot CreateUiRootPrefab()
        {
            var canvas = CreateCanvas();
            canvas.name = "UiRoot";
            canvas.gameObject.AddComponent<UiRoot>();
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(canvas, false);

            var prefab = PrefabUtility.SaveAsPrefabAsset(canvas.gameObject, $"{UiPrefabFolder}/UiRoot.prefab");
            Object.DestroyImmediate(canvas.gameObject);
            return prefab.GetComponent<UiRoot>();
        }

        private static GameObject SavePrefab(RectTransform root, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, $"{UiPrefabFolder}/{name}.prefab");
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        private static RectTransform CreateRoot(string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            Stretch(rect);
            return rect;
        }

        /// <summary>
        /// Creates the root LifetimeScope prefab and registers it through a preloaded
        /// VContainerSettings asset, which is how VContainer finds the project-wide parent scope.
        /// </summary>
        private static void CreateRootScope(CameraRigConfig cameraConfig, UiCatalog catalog, UiRoot uiRootPrefab)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(RootScopePrefabPath));
            var temp = new GameObject("ProjectLifetimeScope", typeof(ProjectLifetimeScope));
            SetField(temp.GetComponent<ProjectLifetimeScope>(), "cameraConfig", cameraConfig);
            SetField(temp.GetComponent<ProjectLifetimeScope>(), "uiCatalog", catalog);
            SetField(temp.GetComponent<ProjectLifetimeScope>(), "uiRootPrefab", uiRootPrefab);
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, RootScopePrefabPath);
            Object.DestroyImmediate(temp);

            var settings = LoadOrCreate<VContainerSettings>(VContainerSettingsPath);
            settings.RootLifetimeScope = prefab.GetComponent<ProjectLifetimeScope>();
            EditorUtility.SetDirty(settings);

            var preloaded = PlayerSettings.GetPreloadedAssets().Where(a => a != null && !(a is VContainerSettings)).ToList();
            preloaded.Add(settings);
            PlayerSettings.SetPreloadedAssets(preloaded.ToArray());
        }

        private static void ConfigureMill(ProductionBuildingConfig config)
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("displayName").stringValue = "Mill";
            serialized.FindProperty("productName").stringValue = "Flour";
            serialized.FindProperty("tint").colorValue = new Color(0.55f, 0.7f, 0.95f);
            serialized.FindProperty("coinsPerUnit").intValue = 5;
            var levels = serialized.FindProperty("levels");
            levels.arraySize = 2;
            SetLevel(levels.GetArrayElementAtIndex(0), 8f, 1, 4, 40);
            SetLevel(levels.GetArrayElementAtIndex(1), 6f, 2, 8, 0);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLevel(SerializedProperty level, float cycleSeconds, int output, int capacity, int upgradeCost)
        {
            level.FindPropertyRelative("cycleSeconds").floatValue = cycleSeconds;
            level.FindPropertyRelative("outputPerCycle").intValue = output;
            level.FindPropertyRelative("storageCapacity").intValue = capacity;
            level.FindPropertyRelative("upgradeCost").intValue = upgradeCost;
        }

        private static T LoadOrCreate<T>(string path, System.Action<T> initialize = null) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            initialize?.Invoke(asset);
            return asset;
        }

        private static void SetField(Object target, string fieldName, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(fieldName);
            if (property == null)
                throw new System.MissingFieldException($"{target.GetType().Name}.{fieldName}");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform CreateCanvas()
        {
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)canvasObject.transform;
        }

        private const float PanelHeight = 380f;

        private const float HudHeight = 150f;

        private static RectTransform CreateHudPrefab()
        {
            var root = CreateRoot("Hud");

            var coins = CreatePanel("Coins", root, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(420f, 100f));
            var coinsLabel = CreateText("CoinsLabel", coins, 52, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f));
            Stretch(coinsLabel.rectTransform);

            var statistics = CreateButton("StatisticsButton", root, "Stats", new Color(0.3f, 0.5f, 0.8f), out _);
            var statisticsRect = (RectTransform)statistics.transform;
            statisticsRect.anchorMin = statisticsRect.anchorMax = statisticsRect.pivot = new Vector2(1f, 1f);
            statisticsRect.anchoredPosition = new Vector2(-40f, -40f);
            statisticsRect.sizeDelta = new Vector2(220f, 100f);

            var hint = CreateText("Hint", root, 30, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.6f));
            hint.text = "Drag to pan  ·  Wheel / pinch to zoom  ·  Tap a building  ·  ` or F1: debug";
            var hintRect = hint.rectTransform;
            hintRect.anchorMin = hintRect.anchorMax = hintRect.pivot = new Vector2(0.5f, 1f);
            hintRect.anchoredPosition = new Vector2(0f, -150f);
            hintRect.sizeDelta = new Vector2(1000f, 50f);

            var bar = new GameObject("HudBar", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            bar.SetParent(root, false);
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 40f);
            bar.sizeDelta = new Vector2(900f, HudHeight);
            var layout = bar.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 30f;
            layout.childControlHeight = layout.childControlWidth = true;

            var template = CreateHudButtonTemplate(bar);

            var view = root.gameObject.AddComponent<HudView>();
            SetField(view, "coinsLabel", coinsLabel);
            SetField(view, "statisticsButton", statistics);
            SetField(view, "buttonTemplate", template);
            SetField(view, "buttonContainer", bar);
            return root;
        }

        private static BuildingHudButton CreateHudButtonTemplate(RectTransform bar)
        {
            var background = CreateImage("ButtonTemplate", bar, new Color(0.08f, 0.1f, 0.14f, 0.9f));
            background.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            background.type = Image.Type.Sliced;
            var button = background.gameObject.AddComponent<Button>();

            var accent = CreateImage("Accent", background.rectTransform, Color.white);
            var accentRect = accent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.sizeDelta = new Vector2(16f, -24f);
            accentRect.anchoredPosition = new Vector2(16f, 0f);

            var nameLabel = CreateText("Name", background.rectTransform, 44, TextAnchor.MiddleLeft, Color.white);
            Stretch(nameLabel.rectTransform);
            nameLabel.rectTransform.offsetMin = new Vector2(52f, 0f);

            var badge = CreateImage("Badge", background.rectTransform, Color.black);
            badge.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            badge.type = Image.Type.Sliced;
            badge.raycastTarget = false;
            var badgeRect = badge.rectTransform;
            badgeRect.anchorMin = badgeRect.anchorMax = badgeRect.pivot = new Vector2(1f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(-20f, 0f);
            badgeRect.sizeDelta = new Vector2(150f, 70f);
            var badgeLabel = CreateText("BadgeLabel", badgeRect, 36, TextAnchor.MiddleCenter, Color.white);
            Stretch(badgeLabel.rectTransform);

            var view = background.gameObject.AddComponent<BuildingHudButton>();
            SetField(view, "button", button);
            SetField(view, "accent", accent);
            SetField(view, "nameLabel", nameLabel);
            SetField(view, "badgeLabel", badgeLabel);
            SetField(view, "badgeBackground", badge);
            background.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Overlay content: a fixed-size panel; the UI system centers it.</summary>
        private static RectTransform CreateBuildingPanelPrefab()
        {
            var panel = CreatePanel("BuildingPanel", null, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, PanelHeight));
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 24, 24);
            layout.spacing = 10f;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            var title = WithHeight(CreateText("Title", panel, 44, TextAnchor.MiddleLeft, Color.white), 54f);
            var rate = WithHeight(CreateText("Rate", panel, 32, TextAnchor.MiddleLeft, new Color(0.8f, 0.85f, 0.9f)), 40f);
            var fill = CreateProgressBar(panel, new Color(0.9f, 0.75f, 0.3f));
            var storage = WithHeight(CreateText("Storage", panel, 36, TextAnchor.MiddleLeft, Color.white), 46f);

            var buttonRow = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            buttonRow.transform.SetParent(panel, false);
            buttonRow.GetComponent<LayoutElement>().preferredHeight = 96f;
            var rowLayout = buttonRow.GetComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 24f;
            rowLayout.childControlHeight = rowLayout.childControlWidth = true;

            var collect = CreateButton("CollectButton", (RectTransform)buttonRow.transform, "Collect", new Color(0.3f, 0.65f, 0.35f), out _);
            var upgrade = CreateButton("UpgradeButton", (RectTransform)buttonRow.transform, "Upgrade", new Color(0.3f, 0.5f, 0.8f), out var upgradeLabel);

            var close = CreateButton("CloseButton", panel, "X", new Color(1f, 1f, 1f, 0.12f), out _);
            close.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var closeRect = (RectTransform)close.transform;
            closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-20f, -20f);
            closeRect.sizeDelta = new Vector2(70f, 70f);

            var view = panel.gameObject.AddComponent<BuildingPanelView>();
            SetField(view, "title", title);
            SetField(view, "rate", rate);
            SetField(view, "storage", storage);
            SetField(view, "progressFill", fill);
            SetField(view, "collectButton", collect);
            SetField(view, "upgradeButton", upgrade);
            SetField(view, "upgradeLabel", upgradeLabel);
            SetField(view, "closeButton", close);
            return panel;
        }

        private static RectTransform CreateUpgradeConfirmPrefab()
        {
            var panel = CreatePanel("UpgradeConfirm", null, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 380f));
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 40, 40);
            layout.spacing = 30f;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            var message = WithHeight(CreateText("Message", panel, 44, TextAnchor.MiddleCenter, Color.white), 170f);

            var buttonRow = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            buttonRow.transform.SetParent(panel, false);
            buttonRow.GetComponent<LayoutElement>().preferredHeight = 100f;
            var rowLayout = buttonRow.GetComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 24f;
            rowLayout.childControlHeight = rowLayout.childControlWidth = true;

            var confirm = CreateButton("ConfirmButton", (RectTransform)buttonRow.transform, "Upgrade", new Color(0.3f, 0.65f, 0.35f), out _);
            var cancel = CreateButton("CancelButton", (RectTransform)buttonRow.transform, "Cancel", new Color(0.55f, 0.3f, 0.3f), out _);

            var view = panel.gameObject.AddComponent<UpgradeConfirmView>();
            SetField(view, "message", message);
            SetField(view, "confirmButton", confirm);
            SetField(view, "cancelButton", cancel);
            return panel;
        }

        private static RectTransform CreateStatisticsPrefab()
        {
            var root = CreateRoot("Statistics");
            var background = root.gameObject.AddComponent<Image>();
            background.color = new Color(0.07f, 0.09f, 0.13f, 1f);

            var title = CreateText("Title", root, 64, TextAnchor.MiddleCenter, Color.white);
            title.text = "Production statistics";
            Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(900f, 100f));

            var total = CreateText("Total", root, 48, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f));
            Anchor(total.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -320f), new Vector2(900f, 80f));

            var container = new GameObject("Lines", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            container.SetParent(root, false);
            Anchor(container, new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(900f, 600f));
            container.pivot = new Vector2(0.5f, 1f);
            var layout = container.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 24f;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            var template = WithHeight(CreateText("LineTemplate", container, 38, TextAnchor.MiddleLeft, Color.white), 60f);
            template.gameObject.SetActive(false);

            var close = CreateButton("CloseButton", root, "Close", new Color(0.3f, 0.5f, 0.8f), out _);
            Anchor((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(560f, 120f));

            var view = root.gameObject.AddComponent<StatisticsView>();
            SetField(view, "total", total);
            SetField(view, "lineTemplate", template);
            SetField(view, "lineContainer", container);
            SetField(view, "closeButton", close);
            return root;
        }

        /// <summary>Floating content: nothing in it takes input, so it never blocks the camera.</summary>
        private static RectTransform CreateBuildingStatusPrefab()
        {
            var root = new GameObject("BuildingStatus", typeof(RectTransform)).GetComponent<RectTransform>();
            root.sizeDelta = new Vector2(150f, 24f);

            var bar = CreateImage("ProgressBar", root, new Color(0f, 0f, 0f, 0.6f));
            bar.raycastTarget = false;
            Stretch(bar.rectTransform);
            var fill = CreateImage("Fill", bar.rectTransform, Color.white);
            fill.raycastTarget = false;
            Stretch(fill.rectTransform);
            fill.rectTransform.offsetMin = new Vector2(4f, 4f);
            fill.rectTransform.offsetMax = new Vector2(-4f, -4f);
            fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;

            var bubble = CreateImage("FullBubble", root, new Color(1f, 0.85f, 0.3f));
            bubble.raycastTarget = false;
            bubble.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            bubble.type = Image.Type.Sliced;
            bubble.rectTransform.sizeDelta = new Vector2(64f, 64f);
            var mark = CreateText("Mark", bubble.rectTransform, 48, TextAnchor.MiddleCenter, new Color(0.25f, 0.15f, 0.05f));
            mark.text = "!";
            Stretch(mark.rectTransform);

            var view = root.gameObject.AddComponent<BuildingStatusView>();
            SetField(view, "progressBar", bar.gameObject);
            SetField(view, "progressFill", fill);
            SetField(view, "fullBubble", bubble.gameObject);
            return root;
        }

        private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static Image CreateProgressBar(RectTransform parent, Color color)
        {
            var background = CreateImage("ProgressBar", parent, new Color(0f, 0f, 0f, 0.4f));
            background.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;

            var fill = CreateImage("Fill", background.rectTransform, color);
            Stretch(fill.rectTransform);
            fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            return fill;
        }

        private static Button CreateButton(string name, RectTransform parent, string text, Color color, out Text label)
        {
            var image = CreateImage(name, parent, color);
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            button.colors = colors;

            label = CreateText("Label", image.rectTransform, 40, TextAnchor.MiddleCenter, Color.white);
            label.text = text;
            Stretch(label.rectTransform);
            return button;
        }

        private static RectTransform CreatePanel(string name, RectTransform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var image = CreateImage(name, parent, new Color(0.08f, 0.1f, 0.14f, 0.85f));
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image CreateImage(string name, RectTransform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(string name, RectTransform parent, int fontSize, TextAnchor alignment, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        private static Text WithHeight(Text text, float height)
        {
            text.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
