using System;
using UnityEngine;
using UnityEngine.UI;

namespace Showcase.Binding.UGUI
{
    /// <summary>
    /// Typed one-way bindings from observables to uGUI components. Every method returns an
    /// <see cref="IDisposable"/> so views can drop it into a <see cref="DisposeBag"/>.
    /// </summary>
    public static class UGuiBindings
    {
        public static IDisposable BindText(this Text label, IReadOnlyObservable<string> source) =>
            source.Subscribe(value => label.text = value);

        public static IDisposable BindText<T>(this Text label, IReadOnlyObservable<T> source, Func<T, string> format) =>
            source.Subscribe(value => label.text = format(value));

        public static IDisposable BindFill(this Image image, IReadOnlyObservable<float> normalized) =>
            normalized.Subscribe(value => image.fillAmount = Mathf.Clamp01(value));

        public static IDisposable BindColor(this Graphic graphic, IReadOnlyObservable<Color> source) =>
            source.Subscribe(value => graphic.color = value);

        public static IDisposable BindActive(this GameObject gameObject, IReadOnlyObservable<bool> source) =>
            source.Subscribe(gameObject.SetActive);

        public static IDisposable BindInteractable(this Selectable selectable, IReadOnlyObservable<bool> source) =>
            source.Subscribe(value => selectable.interactable = value);

        /// <summary>Binds both the click handler and the interactable state of a button.</summary>
        public static IDisposable BindCommand(this Button button, Command command)
        {
            var bag = new DisposeBag();
            bag.Add(button.BindInteractable(command.CanExecute));

            void OnClick() => command.TryExecute();
            button.onClick.AddListener(OnClick);
            bag.Add(new Subscription(() => button.onClick.RemoveListener(OnClick)));
            return bag;
        }
    }
}
