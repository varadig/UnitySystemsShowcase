using Showcase.CameraControl;
using Showcase.Demo;
using Showcase.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Showcase.Editor
{
    /// <summary>
    /// Builds the demo scene and its config assets from code, so the committed scene is
    /// reproducible and reviewable. Run from the menu or in batch mode:
    /// <c>Unity -batchmode -quit -projectPath . -executeMethod Showcase.Editor.DemoSceneBuilder.Build</c>
    /// </summary>
    public static class DemoSceneBuilder
    {
        private const string ConfigFolder = "Assets/Showcase/Config";
        private const string ScenePath = "Assets/Showcase/Scenes/Demo.unity";

        private static Font _font;

        [MenuItem("Tools/Showcase/Rebuild Demo Scene")]
        public static void Build()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // NewScene unloads unreferenced assets, so create the scene before touching the configs.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var buildingConfig = LoadOrCreate<ProductionBuildingConfig>($"{ConfigFolder}/BakeryConfig.asset");
            var cameraConfig = LoadOrCreate<CameraRigConfig>($"{ConfigFolder}/CameraRigConfig.asset");

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(PanZoomCamera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 2.75f, -10f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.2f, 0.26f);
            var panZoom = cameraObject.GetComponent<PanZoomCamera>();
            SetField(panZoom, "config", cameraConfig);

            var board = new GameObject("Board", typeof(IsometricBoard)).GetComponent<IsometricBoard>();

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvas = CreateCanvas();
            var walletView = CreateWalletView(canvas);
            var panelView = CreateBuildingPanel(canvas);
            CreateHint(canvas);

            var bootstrap = new GameObject("DemoBootstrap", typeof(DemoBootstrap)).GetComponent<DemoBootstrap>();
            SetField(bootstrap, "buildingConfig", buildingConfig);
            SetField(bootstrap, "board", board);
            SetField(bootstrap, "panZoomCamera", panZoom);
            SetField(bootstrap, "buildingPanel", panelView);
            SetField(bootstrap, "walletView", walletView);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"Demo scene written to {ScenePath}");
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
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

        private static WalletView CreateWalletView(RectTransform canvas)
        {
            var panel = CreatePanel("WalletView", canvas, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(420f, 100f));
            var label = CreateText("Coins", panel, 52, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f));
            Stretch(label.rectTransform);

            var view = panel.gameObject.AddComponent<WalletView>();
            SetField(view, "coinsLabel", label);
            return view;
        }

        private static BuildingPanelView CreateBuildingPanel(RectTransform canvas)
        {
            var panel = CreatePanel("BuildingPanel", canvas, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(900f, 470f));
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 30, 30);
            layout.spacing = 16f;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            var title = WithHeight(CreateText("Title", panel, 48, TextAnchor.MiddleLeft, Color.white), 60f);
            var rate = WithHeight(CreateText("Rate", panel, 34, TextAnchor.MiddleLeft, new Color(0.8f, 0.85f, 0.9f)), 44f);
            var fill = CreateProgressBar(panel);
            var storage = WithHeight(CreateText("Storage", panel, 38, TextAnchor.MiddleLeft, Color.white), 50f);

            var buttonRow = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            buttonRow.transform.SetParent(panel, false);
            buttonRow.GetComponent<LayoutElement>().preferredHeight = 110f;
            var rowLayout = buttonRow.GetComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 24f;
            rowLayout.childControlHeight = rowLayout.childControlWidth = true;

            var collect = CreateButton("CollectButton", (RectTransform)buttonRow.transform, "Collect", new Color(0.3f, 0.65f, 0.35f), out _);
            var upgrade = CreateButton("UpgradeButton", (RectTransform)buttonRow.transform, "Upgrade", new Color(0.3f, 0.5f, 0.8f), out var upgradeLabel);

            var view = panel.gameObject.AddComponent<BuildingPanelView>();
            SetField(view, "title", title);
            SetField(view, "rate", rate);
            SetField(view, "storage", storage);
            SetField(view, "progressFill", fill);
            SetField(view, "collectButton", collect);
            SetField(view, "upgradeButton", upgrade);
            SetField(view, "upgradeLabel", upgradeLabel);
            return view;
        }

        private static Image CreateProgressBar(RectTransform parent)
        {
            var background = CreateImage("ProgressBar", parent, new Color(0f, 0f, 0f, 0.4f));
            background.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

            var fill = CreateImage("Fill", background.rectTransform, new Color(0.95f, 0.7f, 0.35f));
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

        private static void CreateHint(RectTransform canvas)
        {
            var hint = CreateText("Hint", canvas, 30, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.6f));
            hint.text = "Drag to pan  ·  Wheel / pinch to zoom  ·  ` or F1: debug menu";
            hint.raycastTarget = false;
            var rect = hint.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -150f);
            rect.sizeDelta = new Vector2(1000f, 50f);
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
