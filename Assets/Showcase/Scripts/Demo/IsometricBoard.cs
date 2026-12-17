using UnityEngine;

namespace Showcase.Demo
{
    /// <summary>
    /// Generates a diamond-tile isometric board at runtime so the demo needs no art assets.
    /// </summary>
    public sealed class IsometricBoard : MonoBehaviour
    {
        [SerializeField, Min(1)] private int columns = 12;
        [SerializeField, Min(1)] private int rows = 12;
        [SerializeField] private Vector2 tileSize = new Vector2(1f, 0.5f);
        [SerializeField] private Color lightTile = new Color(0.55f, 0.75f, 0.45f);
        [SerializeField] private Color darkTile = new Color(0.48f, 0.68f, 0.40f);

        private Sprite _diamond;

        public Rect WorldBounds { get; private set; }
        public Sprite DiamondSprite => _diamond;
        public Vector2 TileSize => tileSize;

        /// <summary>Tiles further back get a lower sorting order; buildings use this to layer correctly.</summary>
        public static int DepthOrder(int column, int row) => -(column + row);

        public Vector3 TileToWorld(int column, int row) =>
            transform.position + new Vector3((column - row) * tileSize.x * 0.5f, (column + row) * tileSize.y * 0.5f, 0f);

        public void Build()
        {
            _diamond = CreateDiamondSprite(64, 32);

            for (var row = 0; row < rows; row++)
            for (var column = 0; column < columns; column++)
            {
                var color = (row + column) % 2 == 0 ? lightTile : darkTile;
                CreateTile($"Tile {column},{row}", TileToWorld(column, row), color, DepthOrder(column, row));
            }

            var left = TileToWorld(0, rows - 1).x - tileSize.x * 0.5f;
            var right = TileToWorld(columns - 1, 0).x + tileSize.x * 0.5f;
            var bottom = TileToWorld(0, 0).y - tileSize.y * 0.5f;
            var top = TileToWorld(columns - 1, rows - 1).y + tileSize.y * 0.5f;
            WorldBounds = Rect.MinMaxRect(left, bottom, right, top);
        }

        private SpriteRenderer CreateTile(string tileName, Vector3 position, Color color, int sortingOrder)
        {
            var tile = new GameObject(tileName, typeof(SpriteRenderer));
            tile.transform.SetParent(transform, false);
            tile.transform.position = position;

            var spriteRenderer = tile.GetComponent<SpriteRenderer>();
            spriteRenderer.sprite = _diamond;
            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = sortingOrder;
            return spriteRenderer;
        }

        private Sprite CreateDiamondSprite(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "IsoDiamond",
            };

            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var dx = Mathf.Abs(x + 0.5f - width * 0.5f) / (width * 0.5f);
                var dy = Mathf.Abs(y + 0.5f - height * 0.5f) / (height * 0.5f);
                var inside = dx + dy <= 0.96f;
                pixels[y * width + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), width / tileSize.x);
        }
    }
}
