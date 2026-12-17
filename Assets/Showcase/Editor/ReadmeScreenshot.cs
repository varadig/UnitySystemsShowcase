using System.IO;
using Showcase.DebugTools;
using Showcase.Demo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Showcase.Editor
{
    /// <summary>
    /// Renders the demo scene to docs/screenshot.png without entering Play mode, so the README
    /// image can be regenerated in CI or batch mode. The scene is not saved afterwards.
    /// </summary>
    public static class ReadmeScreenshot
    {
        private const string OutputPath = "docs/screenshot.png";

        [MenuItem("Tools/Showcase/Capture README Screenshot")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Showcase/Scenes/Demo.unity");

            var bootstrap = Object.FindAnyObjectByType<DemoBootstrap>();
            bootstrap.Initialize();
            DebugMenu.Commands.TryExecute("Economy/Add 100 coins");
            DebugMenu.Commands.TryExecute("Production/Finish current cycle");
            DebugMenu.Commands.TryExecute("Production/Finish current cycle");

            var camera = Camera.main;
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;

            const int width = 1080, height = 1920;
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            camera.orthographicSize = 4.5f;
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
