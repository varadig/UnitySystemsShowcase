using Showcase.UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>Creates views through the container, so they keep their <c>[Inject]</c> members.</summary>
    public sealed class ContainerUiViewFactory : IUiViewFactory
    {
        private readonly IObjectResolver _resolver;

        public ContainerUiViewFactory(IObjectResolver resolver) => _resolver = resolver;

        public GameObject Create(GameObject prefab, Transform parent) => _resolver.Instantiate(prefab, parent);
    }
}
