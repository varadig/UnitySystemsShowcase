using System;

namespace Showcase.Binding
{
    /// <summary>
    /// A bindable action plus an observable "can execute" flag, so a button's interactable
    /// state and its click handler come from the same source of truth.
    /// </summary>
    public sealed class Command
    {
        private static readonly IReadOnlyObservable<bool> AlwaysEnabled = new Observable<bool>(true);

        private readonly Action _execute;

        public Command(Action execute, IReadOnlyObservable<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            CanExecute = canExecute ?? AlwaysEnabled;
        }

        public IReadOnlyObservable<bool> CanExecute { get; }

        /// <returns>True if the command ran.</returns>
        public bool TryExecute()
        {
            if (!CanExecute.Value)
                return false;

            _execute();
            return true;
        }
    }
}
