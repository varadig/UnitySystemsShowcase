using NUnit.Framework;
using Showcase.CameraControl;
using UnityEngine;

namespace Showcase.Tests
{
    public class CameraMathTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void ClampToBounds_KeepsViewInside()
        {
            var bounds = new Rect(-10f, -10f, 20f, 20f);
            var clamped = CameraMath.ClampToBounds(new Vector2(100f, -100f), new Vector2(2f, 1f), bounds);

            Assert.That(clamped.x, Is.EqualTo(8f).Within(Tolerance));
            Assert.That(clamped.y, Is.EqualTo(-9f).Within(Tolerance));
        }

        [Test]
        public void ClampToBounds_CentresWhenViewIsLargerThanBounds()
        {
            var bounds = new Rect(0f, 0f, 4f, 40f);
            var clamped = CameraMath.ClampToBounds(new Vector2(30f, 5f), new Vector2(5f, 5f), bounds);

            Assert.That(clamped.x, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(clamped.y, Is.EqualTo(5f).Within(Tolerance));
        }

        [Test]
        public void ZoomAroundPoint_KeepsFocusUnderSameScreenPoint()
        {
            var screen = new Vector2(1000f, 500f);
            var cursor = new Vector2(800f, 100f);
            var camera = new Vector2(3f, 4f);
            const float oldSize = 5f, newSize = 2.5f;

            var focus = CameraMath.ScreenToWorld(cursor, camera, oldSize, screen);
            var newCamera = CameraMath.ZoomAroundPoint(camera, focus, oldSize, newSize);
            var focusAfter = CameraMath.ScreenToWorld(cursor, newCamera, newSize, screen);

            Assert.That(Vector2.Distance(focus, focusAfter), Is.LessThan(Tolerance));
        }

        [Test]
        public void DecayVelocity_IsFrameRateIndependent()
        {
            var v = new Vector2(10f, 0f);
            var oneStep = CameraMath.DecayVelocity(v, 4f, 0.1f, 0f);

            var tenSteps = v;
            for (var i = 0; i < 10; i++)
                tenSteps = CameraMath.DecayVelocity(tenSteps, 4f, 0.01f, 0f);

            Assert.That(tenSteps.x, Is.EqualTo(oneStep.x).Within(Tolerance));
        }

        [Test]
        public void DecayVelocity_SnapsToZeroBelowStopSpeed()
        {
            Assert.That(CameraMath.DecayVelocity(new Vector2(0.01f, 0f), 1f, 0.016f, 0.05f), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void PinchZoom_SpreadingFingersZoomsIn()
        {
            Assert.That(CameraMath.PinchZoom(6f, 100f, 200f), Is.EqualTo(3f).Within(Tolerance));
            Assert.That(CameraMath.PinchZoom(6f, 0f, 200f), Is.EqualTo(6f), "degenerate start distance must not divide by zero");
        }

        [Test]
        public void MaxOrthoSizeForBounds_UsesTighterAxis()
        {
            var bounds = new Rect(0f, 0f, 16f, 20f);
            Assert.That(CameraMath.MaxOrthoSizeForBounds(bounds, 2f), Is.EqualTo(4f).Within(Tolerance));
            Assert.That(CameraMath.MaxOrthoSizeForBounds(bounds, 0.5f), Is.EqualTo(10f).Within(Tolerance));
        }
    }
}
