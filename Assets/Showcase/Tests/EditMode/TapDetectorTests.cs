using NUnit.Framework;
using Showcase.CameraControl;
using UnityEngine;

namespace Showcase.Tests
{
    public class TapDetectorTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void QuickPressAndRelease_IsATapAtThePressPosition()
        {
            var detector = new TapDetector(maxMovePixels: 10f);
            Assert.That(detector.Tick(new PointerFrame(1, new Vector2(100f, 200f)), Dt, out _), Is.False);
            Assert.That(detector.Tick(new PointerFrame(1, new Vector2(103f, 200f)), Dt, out _), Is.False);

            Assert.That(detector.Tick(PointerFrame.Released(), Dt, out var position), Is.True);
            Assert.That(position, Is.EqualTo(new Vector2(100f, 200f)));
        }

        [Test]
        public void Drag_IsNotATap()
        {
            var detector = new TapDetector(maxMovePixels: 10f);
            detector.Tick(new PointerFrame(1, new Vector2(100f, 200f)), Dt, out _);
            detector.Tick(new PointerFrame(1, new Vector2(150f, 200f)), Dt, out _);

            Assert.That(detector.Tick(PointerFrame.Released(), Dt, out _), Is.False);
        }

        [Test]
        public void LongPress_PinchAndPressOverUI_AreNotTaps()
        {
            var longPress = new TapDetector(10f, maxDurationSeconds: 0.1f);
            for (var i = 0; i < 20; i++)
                longPress.Tick(new PointerFrame(1, Vector2.zero), Dt, out _);
            Assert.That(longPress.Tick(PointerFrame.Released(), Dt, out _), Is.False);

            var pinch = new TapDetector(10f);
            pinch.Tick(new PointerFrame(1, Vector2.zero), Dt, out _);
            pinch.Tick(new PointerFrame(2, Vector2.zero, Vector2.one), Dt, out _);
            pinch.Tick(new PointerFrame(1, Vector2.zero), Dt, out _);
            Assert.That(pinch.Tick(PointerFrame.Released(), Dt, out _), Is.False);

            var overUI = new TapDetector(10f);
            overUI.Tick(new PointerFrame(1, Vector2.zero, overUI: true), Dt, out _);
            Assert.That(overUI.Tick(PointerFrame.Released(), Dt, out _), Is.False);
        }
    }
}
