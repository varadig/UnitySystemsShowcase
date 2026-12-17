using Showcase.CameraControl;
using Showcase.Production;
using UnityEngine;

namespace Showcase.Demo
{
    /// <summary>
    /// Composition root for the demo scene: creates the models, the view-model, binds the views
    /// and drives the simulation clock. In a larger game this would be a DI installer.
    /// </summary>
    public sealed class DemoBootstrap : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private ProductionBuildingConfig buildingConfig;
        [SerializeField, Min(0)] private int startingCoins = 10;

        [Header("Scene")]
        [SerializeField] private IsometricBoard board;
        [SerializeField] private PanZoomCamera panZoomCamera;
        [SerializeField] private Vector2Int buildingTile = new Vector2Int(5, 5);

        [Header("UI")]
        [SerializeField] private BuildingPanelView buildingPanel;
        [SerializeField] private WalletView walletView;

        private Wallet _wallet;
        private ProductionBuilding _building;
        private ProductionBuildingViewModel _buildingViewModel;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private System.IDisposable _cheats;
#endif

        private void Start() => Initialize();

        /// <summary>Public so editor tooling can bring the scene to life without entering Play mode.</summary>
        public void Initialize()
        {
            if (_building != null)
                return;

            foreach (var error in buildingConfig.Validate())
                Debug.LogError($"[{buildingConfig.name}] {error}", buildingConfig);

            board.Build();
            board.PlaceMarker(buildingConfig.DisplayName, buildingTile.x, buildingTile.y, buildingConfig.Tint);
            panZoomCamera.SetWorldBounds(board.WorldBounds);

            _wallet = new Wallet(startingCoins);
            _building = new ProductionBuilding(buildingConfig, _wallet);
            _buildingViewModel = new ProductionBuildingViewModel(_building);

            walletView.Bind(_wallet.Coins);
            buildingPanel.Bind(_buildingViewModel);

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            _cheats = DemoCheats.Register(_wallet, _building);
#endif
        }

        private void Update() => _building?.Tick(Time.deltaTime);

        private void OnDestroy()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            _cheats?.Dispose();
#endif
            buildingPanel.Unbind();
            walletView.Unbind();
            _buildingViewModel?.Dispose();
        }
    }
}
