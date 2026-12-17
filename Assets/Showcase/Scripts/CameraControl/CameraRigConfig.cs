using UnityEngine;

namespace Showcase.CameraControl
{
    /// <summary>Designer-tunable camera feel. Shared by every scene that uses a <see cref="PanZoomCamera"/>.</summary>
    [CreateAssetMenu(menuName = "Showcase/Camera Rig Config", fileName = "CameraRigConfig")]
    public sealed class CameraRigConfig : ScriptableObject
    {
        [SerializeField] private PanZoomSettings settings = PanZoomSettings.Default;

        public PanZoomSettings Settings => settings;

        private void OnValidate()
        {
            if (settings.maxOrthoSize < settings.minOrthoSize)
                settings.maxOrthoSize = settings.minOrthoSize;
        }
    }
}
