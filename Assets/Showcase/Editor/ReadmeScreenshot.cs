using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Showcase.DebugTools;
using Showcase.Demo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace Showcase.Editor
{
    /// <summary>
    /// Enters Play mode on the demo scene, drives a known state through the debug commands and
    /// renders docs/screenshot.png (board), docs/screenshot-panel.png (building overlay) and
    /// docs/screenshot-modal.png (upgrade confirmation).
    /// Works from the menu and in batch mode (exits the editor when done).
    /// </summary>
    [InitializeOnLoad]
    public static class ReadmeScreenshot
    {
        private const string PendingKey = "Showcase.ReadmeScreenshot.Pending";

        private static readonly Queue<(double delay, Action action)> Steps = new Queue<(double, Action)>();
        private static double _nextStepAt;

        static ReadmeScreenshot()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Tools/Showcase/Capture README Screenshots")]
        public static void Capture()
        {
            // Entering Play mode reloads the domain, so the request has to survive in SessionState.
            SessionState.SetBool(PendingKey, true);
            EditorSceneManager.OpenScene("Assets/Showcase/Scenes/Main.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PendingKey, false))
                return;

            SessionState.EraseBool(PendingKey);

            // Delays are real time: batch mode runs frames very fast, and fades/animations need time to show.
            Steps.Clear();
            Steps.Enqueue((0.5, () => Run("Economy/Add 100 coins", "Bakery/Finish current cycle", "Bakery/Finish current cycle",
                "Mill/Upgrade for free", "Mill/Fill storage")));
            Steps.Enqueue((1.2, () => Run("Bakery/Finish current cycle")));
            Steps.Enqueue((0.35, () => Render("docs/screenshot.png")));
            Steps.Enqueue((0.1, () => Bakery().Tap()));
            Steps.Enqueue((0.6, () => Render("docs/screenshot-panel.png")));
            Steps.Enqueue((0.1, () => Click("UpgradeButton")));
            Steps.Enqueue((0.6, () => Render("docs/screenshot-modal.png")));
            Steps.Enqueue((0.0, Finish));

            _nextStepAt = EditorApplication.timeSinceStartup + Steps.Peek().delay;
            EditorApplication.update += RunSteps;
        }

        private static void RunSteps()
        {
            if (EditorApplication.timeSinceStartup < _nextStepAt || Steps.Count == 0)
                return;

            Steps.Dequeue().action();
            if (Steps.Count > 0)
                _nextStepAt = EditorApplication.timeSinceStartup + Steps.Peek().delay;
        }

        private static void Finish()
        {
            EditorApplication.update -= RunSteps;
            EditorApplication.ExitPlaymode();
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        private static T Scene<T>() => LifetimeScope.Find<DemoSceneScope>().Container.Resolve<T>();

        private static void Run(params string[] commands)
        {
            var registry = Scene<DebugCommandRegistry>();
            foreach (var command in commands)
                registry.TryExecute(command);
        }

        private static BuildingVisualView Bakery() =>
            Object.FindObjectsByType<BuildingVisualView>(FindObjectsSortMode.None).Single(v => v.name == "Bakery Building");

        private static void Click(string buttonName) =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == buttonName).onClick.Invoke();

        private static void Render(string outputPath)
        {
            var camera = Camera.main;
            var canvas = Object.FindAnyObjectByType<Canvas>();
            var originalMode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;

            const int width = 1080, height = 1920;
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            canvas.renderMode = originalMode;

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            File.WriteAllBytes(outputPath, image.EncodeToPNG());
            Debug.Log($"Screenshot written to {Path.GetFullPath(outputPath)}");
        }
    }
}
