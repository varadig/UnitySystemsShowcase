using UnityEngine;

namespace Showcase.UI
{
    /// <summary>
    /// Creates a view from a prefab. The UI assembly stays container-agnostic; the composition
    /// layer supplies an implementation that also injects the new view's dependencies.
    /// </summary>
    public interface IUiViewFactory
    {
        GameObject Create(GameObject prefab, Transform parent);
    }

    public sealed class DefaultUiViewFactory : IUiViewFactory
    {
        public GameObject Create(GameObject prefab, Transform parent) => Object.Instantiate(prefab, parent, false);
    }
}
