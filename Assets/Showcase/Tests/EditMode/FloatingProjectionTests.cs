using NUnit.Framework;
using Showcase.UI;
using UnityEngine;

namespace Showcase.Tests
{
    public class FloatingProjectionTests
    {
        private static readonly Vector2 Screen = new Vector2(1080f, 1920f);

        [Test]
        public void OnScreenAnchor_IsPlacedWithTheScreenOffset()
        {
            var options = new FloatingOptions { screenOffset = new Vector2(0f, 50f) };

            var placement = FloatingProjection.Place(new Vector2(500f, 900f), true, Screen, options);

            Assert.That(placement.Visible, Is.True);
            Assert.That(placement.ScreenPosition, Is.EqualTo(new Vector2(500f, 950f)));
        }

        [Test]
        public void OffScreenAnchor_IsHiddenByDefault()
        {
            var placement = FloatingProjection.Place(new Vector2(-10f, 900f), true, Screen, new FloatingOptions());

            Assert.That(placement.Visible, Is.False);
        }

        [Test]
        public void OffScreenAnchor_ClampsToTheEdgeMargin()
        {
            var options = new FloatingOptions { offScreen = OffScreenMode.Clamp, edgeMargin = 40f };

            var placement = FloatingProjection.Place(new Vector2(-300f, 5000f), true, Screen, options);

            Assert.That(placement.Visible, Is.True);
            Assert.That(placement.ScreenPosition, Is.EqualTo(new Vector2(40f, 1880f)));
        }

        [Test]
        public void ScreenOffset_CanPushAnOnScreenAnchorOffScreen()
        {
            var options = new FloatingOptions { screenOffset = new Vector2(0f, 200f) };

            Assert.That(FloatingProjection.Place(new Vector2(500f, 1800f), true, Screen, options).Visible, Is.False);
        }

        [Test]
        public void AnchorBehindTheCamera_IsHiddenEvenWhenClamping()
        {
            var options = new FloatingOptions { offScreen = OffScreenMode.Clamp };

            Assert.That(FloatingProjection.Place(new Vector2(500f, 900f), false, Screen, options).Visible, Is.False);
        }

        [Test]
        public void ZoomScale_FollowsTheZoomWithinLimits()
        {
            var options = new FloatingOptions { scaleWithZoom = true, minScale = 0.5f, maxScale = 2f };

            Assert.That(FloatingProjection.ZoomScale(4f, 4f, options), Is.EqualTo(1f));
            Assert.That(FloatingProjection.ZoomScale(4f, 2f, options), Is.EqualTo(2f));
            Assert.That(FloatingProjection.ZoomScale(4f, 1f, options), Is.EqualTo(2f), "clamped to max");
            Assert.That(FloatingProjection.ZoomScale(4f, 12f, options), Is.EqualTo(0.5f), "clamped to min");
        }

        [Test]
        public void ZoomScale_IsOneWhenScalingIsOff()
        {
            Assert.That(FloatingProjection.ZoomScale(4f, 2f, new FloatingOptions()), Is.EqualTo(1f));
        }
    }
}
