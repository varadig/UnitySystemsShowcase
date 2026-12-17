using System.Collections.Generic;
using NUnit.Framework;
using Showcase.Binding;
using Showcase.Binding.UGUI;
using Showcase.UI;
using UnityEngine;

namespace Showcase.Tests
{
    public class UiCatalogTests
    {
        private sealed class FirstViewModel { }

        private sealed class SecondViewModel { }

        private sealed class FirstView : BindableView<FirstViewModel>
        {
            protected override void OnBind(FirstViewModel viewModel, DisposeBag bindings) { }
        }

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
                Object.DestroyImmediate(created);
            _created.Clear();
        }

        private GameObject Prefab(bool withView)
        {
            var go = new GameObject("Prefab");
            if (withView)
                go.AddComponent<FirstView>();
            _created.Add(go);
            return go;
        }

        private UiCatalog Catalog(params (System.Type, GameObject, UiElementKind)[] items)
        {
            var catalog = UiCatalog.CreateRuntime(items);
            _created.Add(catalog);
            return catalog;
        }

        [Test]
        public void ValidCatalog_HasNoErrors_AndFindsEntriesByViewModelType()
        {
            var prefab = Prefab(withView: true);
            var catalog = Catalog((typeof(FirstViewModel), prefab, UiElementKind.Overlay));

            Assert.That(catalog.Validate(), Is.Empty);
            Assert.That(catalog.Find(typeof(FirstViewModel)).prefab, Is.SameAs(prefab));
            Assert.That(catalog.Find(typeof(FirstViewModel)).kind, Is.EqualTo(UiElementKind.Overlay));
        }

        [Test]
        public void Find_ThrowsForAnUnmappedViewModel()
        {
            var catalog = Catalog();

            Assert.Throws<KeyNotFoundException>(() => catalog.Find(typeof(SecondViewModel)));
        }

        [Test]
        public void MissingPrefab_IsAnError()
        {
            var catalog = Catalog((typeof(FirstViewModel), null, UiElementKind.Screen));

            Assert.That(catalog.Validate(), Has.Some.Contain("prefab is missing"));
        }

        [Test]
        public void DuplicateViewModel_IsAnError()
        {
            var prefab = Prefab(withView: true);
            var catalog = Catalog(
                (typeof(FirstViewModel), prefab, UiElementKind.Screen),
                (typeof(FirstViewModel), prefab, UiElementKind.Overlay));

            Assert.That(catalog.Validate(), Has.Some.Contain("already mapped"));
        }

        [Test]
        public void PrefabWithoutMatchingView_IsAnError()
        {
            var noView = Catalog((typeof(FirstViewModel), Prefab(withView: false), UiElementKind.Overlay));
            var wrongView = Catalog((typeof(SecondViewModel), Prefab(withView: true), UiElementKind.Overlay));

            Assert.That(noView.Validate(), Has.Some.Contain("BindableView<FirstViewModel>"));
            Assert.That(wrongView.Validate(), Has.Some.Contain("BindableView<SecondViewModel>"));
        }

        [Test]
        public void UnresolvableViewModelType_IsAnError()
        {
            var errors = UiCatalogValidator.Validate(new[]
            {
                new UiCatalog.Entry { viewModelType = "Nope.Missing, Nowhere", prefab = Prefab(withView: true) }
            });

            Assert.That(errors, Has.Some.Contain("cannot be resolved"));
        }
    }
}
