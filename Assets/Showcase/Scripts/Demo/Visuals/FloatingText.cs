using UnityEngine;

namespace Showcase.Demo
{
    /// <summary>World-space "+1 Bread" style text that rises, fades and destroys itself.</summary>
    public sealed class FloatingText : MonoBehaviour
    {
        private const float Duration = 1.2f;
        private const float Rise = 0.9f;

        private TextMesh _text;
        private Color _color;
        private Vector3 _start;
        private float _age;

        public static FloatingText Spawn(Vector3 position, string text, Color color, int sortingOrder)
        {
            var go = new GameObject($"FloatingText {text}");
            go.transform.position = position;
            var floating = go.AddComponent<FloatingText>();
            floating._text = WorldText.Create(go.transform, text, color, 0.018f, sortingOrder);
            floating._color = color;
            floating._start = position;
            return floating;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            var t = Mathf.Clamp01(_age / Duration);

            // Ease-out rise with a quick pop-in, then fade over the second half.
            transform.position = _start + Vector3.up * (Rise * (1f - (1f - t) * (1f - t)));
            transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(t * 6f));
            var color = _color;
            color.a = t < 0.5f ? 1f : 1f - (t - 0.5f) * 2f;
            _text.color = color;

            if (t >= 1f)
                Destroy(gameObject);
        }
    }

    public static class WorldText
    {
        private static Font _font;

        public static TextMesh Create(Transform parent, string text, Color color, float characterSize, int sortingOrder)
        {
            _font ??= Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var go = new GameObject("Text", typeof(MeshRenderer), typeof(TextMesh));
            go.transform.SetParent(parent, false);
            var mesh = go.GetComponent<TextMesh>();
            mesh.font = _font;
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = characterSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = FontStyle.Bold;
            mesh.color = color;

            var meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _font.material;
            meshRenderer.sortingOrder = sortingOrder;
            return mesh;
        }
    }
}
