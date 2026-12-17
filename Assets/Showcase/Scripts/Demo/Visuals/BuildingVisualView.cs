using Showcase.Binding;
using Showcase.Binding.UGUI;
using Showcase.Production;
using UnityEngine;
using VContainer;

namespace Showcase.Demo
{
    /// <summary>
    /// The building on the board. Bound to its own view-model like any other view: height grows
    /// with level, it bobs while working, bounces and shows floating text when a batch is done,
    /// shows a progress bar while producing and a "!" bubble when storage is full.
    /// </summary>
    public sealed class BuildingVisualView : BindableView<ProductionBuildingViewModel>, BuildingDirectory.IEntry
    {
        private const float SliceSpacing = 0.025f;
        private const float BaseHeight = 0.15f;
        private const float HeightPerLevel = 0.12f;
        private const float BounceDuration = 0.35f;
        private const float WorkBobSpeed = 7f;
        private const int FloatingTextOrder = 5000;

        private static Sprite _square;

        private Transform _body;
        private Transform _progressFill;
        private GameObject _progressBar;
        private GameObject _fullBubble;
        private Sprite _diamond;
        private Vector2 _tileSize;
        private int _baseOrder;
        private float _height;
        private float _bounceTimer;
        private float _bounceStrength;
        private bool _isFull;
        private Color _tint;
        private ProductionBuildingViewModel _ownedViewModel;
        private System.IDisposable _directoryEntry;

        public IPopup Popup { get; private set; }

        public static BuildingVisualView Create(IsometricBoard board, Vector2Int tile, string displayName)
        {
            var go = new GameObject($"{displayName} Building");
            go.transform.SetParent(board.transform, false);
            go.transform.position = board.TileToWorld(tile.x, tile.y);

            var view = go.AddComponent<BuildingVisualView>();
            view._diamond = board.DiamondSprite;
            view._tileSize = board.TileSize;
            // Above every tile (tiles use DepthOrder, which is <= 0), with room for layers, bar and
            // bubble between two depth steps so nearer buildings draw over farther ones.
            view._baseOrder = 2000 + IsometricBoard.DepthOrder(tile.x, tile.y) * 40;
            return view;
        }

        [Inject]
        public void Construct(ProductionBuildingViewModel viewModel, BuildingPanelView panel, BuildingDirectory directory)
        {
            Popup = panel;
            _directoryEntry = directory.Add(this);
            _ownedViewModel?.Dispose();
            _ownedViewModel = viewModel;
            Bind(viewModel);
        }

        public bool Contains(Vector2 worldPoint)
        {
            var local = worldPoint - (Vector2)transform.position;
            var halfWidth = _tileSize.x * 0.5f;
            var top = _tileSize.y * 0.5f + _height;
            return Mathf.Abs(local.x) <= halfWidth && local.y >= -_tileSize.y * 0.5f && local.y <= top;
        }

        protected override void OnBind(ProductionBuildingViewModel viewModel, DisposeBag bindings)
        {
            _tint = viewModel.Tint;
            BuildStatic();

            viewModel.LevelNumber.Subscribe(RebuildLayers).AddTo(bindings);
            viewModel.Progress.Subscribe(progress => _progressFill.localScale = new Vector3(Mathf.Clamp01(progress), 1f, 1f)).AddTo(bindings);
            viewModel.IsFull.Subscribe(full =>
            {
                _isFull = full;
                _fullBubble.SetActive(full);
                _progressBar.SetActive(!full);
            }).AddTo(bindings);

            viewModel.Produced.Subscribe(text =>
            {
                Bounce(0.18f);
                FloatingText.Spawn(TopPosition(), text, Color.white, FloatingTextOrder);
            }).AddTo(bindings);

            viewModel.Collected.Subscribe(text =>
            {
                Bounce(0.12f);
                FloatingText.Spawn(TopPosition(), text, new Color(1f, 0.85f, 0.3f), FloatingTextOrder);
            }).AddTo(bindings);

            viewModel.Upgraded.Subscribe(level =>
            {
                Bounce(0.35f);
                FloatingText.Spawn(TopPosition() + Vector3.up * 0.2f, $"Level {level}!", new Color(0.6f, 0.9f, 1f), FloatingTextOrder);
            }).AddTo(bindings);
        }

        private void Update()
        {
            if (_body == null)
                return;

            var scaleY = 1f;
            var scaleX = 1f;

            if (_bounceTimer > 0f)
            {
                _bounceTimer -= Time.deltaTime;
                var t = 1f - Mathf.Clamp01(_bounceTimer / BounceDuration);
                // Stretch up then settle: a damped sine reads as a squash-and-stretch bounce.
                var wave = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * _bounceStrength;
                scaleY += wave;
                scaleX -= wave * 0.5f;
            }
            else if (!_isFull)
            {
                scaleY += Mathf.Sin(Time.time * WorkBobSpeed) * 0.025f;
            }

            _body.localScale = new Vector3(scaleX, scaleY, 1f);

            if (_fullBubble.activeSelf)
                _fullBubble.transform.localPosition = BubbleOffset() + Vector3.up * (Mathf.Sin(Time.time * 4f) * 0.05f);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _directoryEntry?.Dispose();
            _ownedViewModel?.Dispose();
        }

        private void Bounce(float strength)
        {
            _bounceStrength = Mathf.Max(strength, _bounceTimer > 0f ? _bounceStrength : 0f);
            _bounceTimer = BounceDuration;
        }

        private void BuildStatic()
        {
            if (_body != null)
                return;

            var shadow = CreateSprite("Shadow", transform, _diamond, new Color(0f, 0f, 0f, 0.25f), _baseOrder);
            shadow.transform.localScale = new Vector3(1.05f, 1.05f, 1f);

            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);

            _progressBar = new GameObject("ProgressBar");
            _progressBar.transform.SetParent(transform, false);
            var background = CreateSprite("Background", _progressBar.transform, Square(), new Color(0f, 0f, 0f, 0.55f), _baseOrder + 30);
            background.transform.localScale = new Vector3(0.7f, 0.09f, 1f);
            background.transform.localPosition = new Vector3(-0.35f, 0f, 0f);
            var fill = CreateSprite("Fill", _progressBar.transform, Square(), _tint, _baseOrder + 31);
            _progressFill = new GameObject("FillPivot").transform;
            _progressFill.SetParent(_progressBar.transform, false);
            _progressFill.localPosition = new Vector3(-0.33f, 0f, 0f);
            fill.transform.SetParent(_progressFill, false);
            fill.transform.localScale = new Vector3(0.66f, 0.06f, 1f);

            _fullBubble = new GameObject("FullBubble");
            _fullBubble.transform.SetParent(transform, false);
            var bubble = CreateSprite("Bubble", _fullBubble.transform, _diamond, new Color(1f, 0.85f, 0.3f), _baseOrder + 30);
            bubble.transform.localScale = new Vector3(0.45f, 0.9f, 1f);
            WorldText.Create(_fullBubble.transform, "!", new Color(0.25f, 0.15f, 0.05f), 0.022f, _baseOrder + 31);
            _fullBubble.SetActive(false);
        }

        /// <summary>
        /// Stacks thin diamond slices into a solid-looking block: dark at the bottom, the building
        /// colour near the top, and a lighter roof. Taller per level.
        /// </summary>
        private void RebuildLayers(int level)
        {
            for (var i = _body.childCount - 1; i >= 0; i--)
                Destroy(_body.GetChild(i).gameObject);

            // Destroy is deferred to the end of the frame, so keep the height instead of reading childCount.
            _height = BaseHeight + HeightPerLevel * level;
            var slices = Mathf.CeilToInt(_height / SliceSpacing);
            for (var i = 0; i <= slices; i++)
            {
                var isRoof = i == slices;
                var shade = isRoof
                    ? Color.Lerp(_tint, Color.white, 0.35f)
                    : Color.Lerp(_tint * 0.45f, _tint * 0.85f, (float)i / slices);
                shade.a = 1f;
                var slice = CreateSprite(isRoof ? "Roof" : $"Slice {i}", _body, _diamond, shade, _baseOrder + 1 + i);
                slice.transform.localPosition = Vector3.up * Mathf.Min(i * SliceSpacing, _height);
                slice.transform.localScale = Vector3.one * 0.8f;
            }

            _progressBar.transform.localPosition = new Vector3(0f, _height + 0.3f, 0f);
            _fullBubble.transform.localPosition = BubbleOffset();
        }

        private Vector3 BubbleOffset() => new Vector3(0f, _height + 0.4f, 0f);

        private Vector3 TopPosition() => transform.position + new Vector3(0f, _height + 0.25f, 0f);

        private static SpriteRenderer CreateSprite(string name, Transform parent, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            var spriteRenderer = go.GetComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = order;
            return spriteRenderer;
        }

        /// <summary>1x1 world-unit white square with a left pivot, so scaling X fills from the left.</summary>
        private static Sprite Square()
        {
            if (_square != null)
                return _square;

            var texture = new Texture2D(4, 4) { name = "Square", filterMode = FilterMode.Point };
            var pixels = new Color32[16];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            _square = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0f, 0.5f), 4f);
            return _square;
        }
    }
}
