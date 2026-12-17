namespace Showcase.Demo
{
    public interface IPopup
    {
        void Show();
        void Hide();
    }

    /// <summary>
    /// Keeps at most one popup open so the board stays visible. Scene-wide: registered once in the
    /// scene scope and shared by every building scope.
    /// </summary>
    public sealed class UiPopups
    {
        public IPopup Current { get; private set; }

        public void Toggle(IPopup popup)
        {
            if (Current == popup)
            {
                Close();
                return;
            }

            Current?.Hide();
            Current = popup;
            popup.Show();
        }

        public void Close()
        {
            Current?.Hide();
            Current = null;
        }
    }
}
