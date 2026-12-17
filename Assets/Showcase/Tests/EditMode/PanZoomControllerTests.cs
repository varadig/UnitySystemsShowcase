using NUnit.Framework;
using Showcase.CameraControl;
using UnityEngine;

namespace Showcase.Tests
{
    public class PanZoomControllerTests
    {
        private static readonly Vector2 Screen = new Vector2(1000f, 1000f);
        private const float Dt = 1f / 60f;

        private static PanZoomController CreateController(float orthoSize = 5f)
        {
            var settings = PanZoomSettings.Default;
            settings.boundsPadding = 0f;
            settings.dragThresholdPixels = 10f;
            return new PanZoomController(settings, new Rect(-50f, -50f, 100f, 100f), Vector2.zero, orthoSize);
        }

        [Test]
        public void SmallMovement_BelowThreshold_DoesNotPan()
        {
            var controller = CreateController();
            controller.Tick(new PointerFrame(1, new Vector2(500f, 500f)), Screen, Dt);
            controller.Tick(new PointerFrame(1, new Vector2(505f, 500f)), Screen, Dt);

            Assert.That(controller.IsDragging, Is.False);
            Assert.That(controller.Position, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Drag_MovesCameraOppositeToFinger()
        {
            var controller = CreateController();
            controller.Tick(new PointerFrame(1, new Vector2(500f, 500f)), Screen, Dt);
            controller.Tick(new PointerFrame(1, new Vector2(600f, 500f)), Screen, Dt);

            // 100 px at ortho size 5 on a 1000 px tall screen = 1 world unit.
            Assert.That(controller.Position.x, Is.EqualTo(-1f).Within(1e-4f));
            Assert.That(controller.Position.y, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void Release_KeepsMovingWithInertia_ThenStops()
        {
            var controller = CreateController();
            controller.Tick(new PointerFrame(1, new Vector2(500f, 500f)), Screen, Dt);
            controller.Tick(new PointerFrame(1, new Vector2(600f, 500f)), Screen, Dt);
            var releasedAt = controller.Position;

            controller.Tick(PointerFrame.Released(), Screen, Dt);
            Assert.That(controller.Position.x, Is.LessThan(releasedAt.x));

            for (var i = 0; i < 600; i++)
                controller.Tick(PointerFrame.Released(), Screen, Dt);
            Assert.That(controller.Velocity, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void GestureStartingOverUI_IsIgnored()
        {
            var controller = CreateController();
            controller.Tick(new PointerFrame(1, new Vector2(500f, 500f), overUI: true), Screen, Dt);
            controller.Tick(new PointerFrame(1, new Vector2(800f, 500f), overUI: false), Screen, Dt);

            Assert.That(controller.Position, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Pinch_SpreadingFingersZoomsInWithinLimits()
        {
            var controller = CreateController(orthoSize: 6f);
            controller.Tick(new PointerFrame(2, new Vector2(450f, 500f), new Vector2(550f, 500f)), Screen, Dt);
            controller.Tick(new PointerFrame(2, new Vector2(400f, 500f), new Vector2(600f, 500f)), Screen, Dt);
            Assert.That(controller.OrthoSize, Is.EqualTo(3f).Within(1e-4f));

            controller.Tick(new PointerFrame(2, new Vector2(0f, 500f), new Vector2(1000f, 500f)), Screen, Dt);
            Assert.That(controller.OrthoSize, Is.EqualTo(PanZoomSettings.Default.minOrthoSize).Within(1e-4f));
        }

        [Test]
        public void WheelZoom_IsClampedToMaximum()
        {
            var controller = CreateController();
            for (var i = 0; i < 100; i++)
                controller.Tick(new PointerFrame(0, new Vector2(500f, 500f), scroll: -1f), Screen, Dt);

            Assert.That(controller.OrthoSize, Is.EqualTo(PanZoomSettings.Default.maxOrthoSize).Within(1e-4f));
        }

        [Test]
        public void Position_IsClampedToBounds()
        {
            var controller = CreateController();
            controller.Tick(new PointerFrame(1, new Vector2(0f, 500f)), Screen, Dt);
            for (var x = 100f; x <= 100000f; x += 100f)
                controller.Tick(new PointerFrame(1, new Vector2(x, 500f)), Screen, Dt);

            Assert.That(controller.Position.x, Is.EqualTo(-45f).Within(1e-3f));
        }
    }
}
