using Showcase.CameraControl;
using Showcase.UI;

namespace Showcase.Demo
{
    /// <summary>
    /// Pointer input for the camera and board taps. Reports no pointer while a modal overlay is
    /// open, so the world behind its backdrop stays still.
    /// </summary>
    public sealed class UiGatedInput : IPointerInput
    {
        private readonly IPointerInput _inner;
        private readonly IUiService _ui;

        public UiGatedInput(IPointerInput inner, IUiService ui)
        {
            _inner = inner;
            _ui = ui;
        }

        public PointerFrame Read()
        {
            var frame = _inner.Read();
            return _ui.BlocksWorldInput ? PointerFrame.Released(frame.Primary) : frame;
        }
    }
}
