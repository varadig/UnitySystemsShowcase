using System.Collections.Generic;
using Showcase.CameraControl;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// Scene scope: registers the scene's MonoBehaviours so they can be injected, and the entry
    /// point that builds the board and one child scope per building. Destroyed with the scene,
    /// which disposes everything it (and its children) created.
    /// </summary>
    public sealed class DemoSceneScope : LifetimeScope
    {
        [SerializeField] private IsometricBoard board;
        [SerializeField] private PanZoomCamera panZoomCamera;
        [SerializeField] private WalletView walletView;
        [SerializeField] private List<BuildingSlot> buildings = new List<BuildingSlot>();

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance<IReadOnlyList<BuildingSlot>>(buildings);

            builder.RegisterComponent(board);
            builder.RegisterComponent(panZoomCamera);
            builder.RegisterComponent(walletView);

            builder.RegisterEntryPoint<DemoSceneStartup>();
        }
    }
}
