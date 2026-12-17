using System.Collections.Generic;
using Showcase.CameraControl;
using Showcase.UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// Scene scope: registers the scene's MonoBehaviours so they can be injected, scene-wide UI
    /// services, and the entry points that build the board, one child scope per building, and route taps. Destroyed with the scene,
    /// which disposes everything it (and its children) created.
    /// </summary>
    public sealed class DemoSceneScope : LifetimeScope
    {
        [SerializeField] private IsometricBoard board;
        [SerializeField] private PanZoomCamera panZoomCamera;
        [SerializeField] private UiRoot uiRoot;
        [SerializeField] private UiCatalog uiCatalog;
        [SerializeField] private List<BuildingSlot> buildings = new List<BuildingSlot>();

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance<IReadOnlyList<BuildingSlot>>(buildings);

            builder.RegisterComponent(board);
            builder.RegisterComponent(panZoomCamera);

            // Singleton inside a child scope means one per scene, shared with every building scope.
            new UiInstaller(uiCatalog, uiRoot).Install(builder);
            builder.Register<BuildingDirectory>(Lifetime.Singleton);

            builder.RegisterEntryPoint<DemoSceneStartup>();
            builder.RegisterEntryPoint<BoardTapRouter>();
        }
    }
}
