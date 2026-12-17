using System.IO;
using Showcase.DebugTools;
using Showcase.Demo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Showcase.Editor
{
    /// <summary>
    /// Enters Play mode on the demo scene, lets the scopes start, then renders docs/screenshot.png.
    /// Works from the menu and in batch mode (exits the editor when done).
    /// </summary>
    [InitializeOnLoad]
    public static class ReadmeScreenshot
    {
        private const string OutputPath = "docs/screenshot.png";
        private const string PendingKey = "Showcase.ReadmeScreenshot.Pending";
        // Real time, not frames: batch mode runs frames very fast and UI colour fades would be caught mid-way.
        private const double WarmupSeconds = 1.5;

        private static double _captureAt;
        private static bool _prepared;

        static ReadmeScreenshot()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Tools/Showcase/Capture README Screenshot")]
        public static void Capture()
        {
            // Entering Play mode reloads the domain, so the request has to survive in SessionState.
            SessionState.SetBool(PendingKey, true);
            EditorSceneManager.OpenScene("Assets/Showcase/Scenes/Demo.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PendingKey, false))
                return;

            SessionState.EraseBool(PendingKey);
            _prepared = false;
            _captureAt = EditorApplication.timeSinceStartup + WarmupSeconds;
            EditorApplication.update += WaitThenCapture;
        }

        private static void WaitThenCapture()
        {
            if (EditorApplication.timeSinceStartup < _captureAt)
                return;

            // Two phases: let the scopes start, then drive the game state and let the UI settle.
            if (!_prepared)
            {
                PrepareState();
                _prepared = true;
                _captureAt = EditorApplication.timeSinceStartup + WarmupSeconds;
                return;
            }

            EditorApplication.update -= WaitThenCapture;
            Render();
            EditorApplication.ExitPlaymode();
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        private static void PrepareState()
        {
            var resolver = LifetimeScope.Find<DemoSceneScope>().Container;
            var commands = resolver.Resolve<DebugCommandRegistry>();
            commands.TryExecute("Economy/Add 100 coins");
            commands.TryExecute("Bakery/Finish current cycle");
            commands.TryExecute("Bakery/Finish current cycle");
            commands.TryExecute("Mill/Upgrade for free");
            commands.TryExecute("Mill/Finish current cycle");
        }

        private static void Render()
        {

            var camera = Camera.main;
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;

            const int width = 1080, height = 1920;
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            camera.orthographicSize = 4.5f;
            camera.transform.position = new Vector3(1.25f, 0.9f, camera.transform.position.z);
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            File.WriteAllBytes(OutputPath, image.EncodeToPNG());
            Debug.Log($"Screenshot written to {Path.GetFullPath(OutputPath)}");
        }
    }
}
