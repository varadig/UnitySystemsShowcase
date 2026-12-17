using System.Collections.Generic;
using NUnit.Framework;
using Showcase.UI;

namespace Showcase.Tests
{
    public class UiVisibilityPolicyTests
    {
        private static readonly ScreenOptions Plain = new ScreenOptions();
        private static readonly ScreenOptions Partial = new ScreenOptions { keepPreviousVisible = true };

        private static UiVisibility Compute(ScreenOptions[] screens, OverlayOptions[] overlays, int floating = 1) =>
            UiVisibilityPolicy.Compute(screens, overlays, floating);

        [Test]
        public void RootScreenAlone_IsVisibleAndInteractive()
        {
            var visibility = Compute(new[] { Plain }, new OverlayOptions[0]);

            Assert.That(visibility.Screens[0].Visible && visibility.Screens[0].Interactive);
            Assert.That(visibility.Floating[0].Visible && visibility.Floating[0].Interactive);
            Assert.That(visibility.BlocksWorldInput, Is.False);
        }

        [Test]
        public void OnlyTheTopScreenIsVisible_UnlessItKeepsThePreviousOne()
        {
            var covered = Compute(new[] { Plain, Plain }, new OverlayOptions[0]);
            Assert.That(covered.Screens[0].Visible, Is.False);
            Assert.That(covered.Screens[1].Visible, Is.True);

            var partial = Compute(new[] { Plain, Partial }, new OverlayOptions[0]);
            Assert.That(partial.Screens[0].Visible, Is.True);
        }

        [Test]
        public void KeepPreviousVisible_OnlyReachesAsFarAsTheChainGoes()
        {
            var visibility = Compute(new[] { Plain, Plain, Partial }, new OverlayOptions[0]);

            Assert.That(visibility.Screens[2].Visible, Is.True);
            Assert.That(visibility.Screens[1].Visible, Is.True);
            Assert.That(visibility.Screens[0].Visible, Is.False);
        }

        [Test]
        public void NonModalOverlay_LeavesEverythingInteractive()
        {
            var visibility = Compute(new[] { Plain }, new[] { new OverlayOptions() });

            Assert.That(visibility.Screens[0].Interactive, Is.True);
            Assert.That(visibility.Floating[0].Interactive, Is.True);
            Assert.That(visibility.Overlays[0].Interactive, Is.True);
            Assert.That(visibility.Backdrops[0], Is.False);
            Assert.That(visibility.BlocksWorldInput, Is.False);
        }

        [Test]
        public void ModalOverlay_ShowsBackdropAndBlocksEverythingBehindIt()
        {
            var visibility = Compute(new[] { Plain }, new[] { new OverlayOptions { modal = true } });

            Assert.That(visibility.Backdrops[0], Is.True);
            Assert.That(visibility.Screens[0].Visible, Is.True);
            Assert.That(visibility.Screens[0].Interactive, Is.False);
            Assert.That(visibility.Floating[0].Interactive, Is.False);
            Assert.That(visibility.Overlays[0].Interactive, Is.True);
            Assert.That(visibility.BlocksWorldInput, Is.True);
        }

        [Test]
        public void HideOtherUi_HidesFloatingAndScreens_AndRestoresThemWhenPopped()
        {
            var screens = new[] { Plain };
            var withOverlay = Compute(screens, new[] { new OverlayOptions { hideOtherUi = true } });
            Assert.That(withOverlay.Screens[0].Visible, Is.False);
            Assert.That(withOverlay.Floating[0].Visible, Is.False);

            var popped = Compute(screens, new OverlayOptions[0]);
            Assert.That(popped.Screens[0].Visible, Is.True);
            Assert.That(popped.Floating[0].Visible, Is.True);
        }

        [Test]
        public void NestedOverlays_ModalInTheMiddleBlocksOnlyWhatIsBelow()
        {
            var overlays = new List<OverlayOptions>
            {
                new OverlayOptions(),
                new OverlayOptions { modal = true },
                new OverlayOptions()
            };

            var visibility = Compute(new[] { Plain }, overlays.ToArray());

            Assert.That(visibility.Overlays[0].Visible, Is.True);
            Assert.That(visibility.Overlays[0].Interactive, Is.False);
            Assert.That(visibility.Overlays[1].Interactive, Is.True);
            Assert.That(visibility.Overlays[2].Interactive, Is.True);
        }

        [Test]
        public void HideOtherUi_KeepsLowerOverlaysVisible()
        {
            var visibility = Compute(new[] { Plain },
                new[] { new OverlayOptions(), new OverlayOptions { modal = true, hideOtherUi = true } });

            Assert.That(visibility.Overlays[0].Visible, Is.True);
            Assert.That(visibility.Overlays[0].Interactive, Is.False);
        }
    }

    public class UiClosePolicyTests
    {
        [Test]
        public void NonModal_ClosesOnOutsideClickOnlyWhenEnabled()
        {
            Assert.That(UiClosePolicy.ShouldClose(new OverlayOptions { closeOnOutsideClick = true }, ClickArea.Outside), Is.True);
            Assert.That(UiClosePolicy.ShouldClose(new OverlayOptions(), ClickArea.Outside), Is.False);
        }

        [Test]
        public void Modal_ClosesOnBackdropByDefault_ButNotWhenDisabled()
        {
            Assert.That(UiClosePolicy.ShouldClose(new OverlayOptions { modal = true }, ClickArea.Outside), Is.True);
            Assert.That(UiClosePolicy.ShouldClose(new OverlayOptions { modal = true, closeOnBackdropClick = false }, ClickArea.Outside), Is.False);
        }

        [Test]
        public void ContentClick_ClosesOnlyWhenEnabled()
        {
            Assert.That(UiClosePolicy.ShouldClose(new OverlayOptions { closeOnContentClick = true }, ClickArea.Content), Is.True);
            Assert.That(UiClosePolicy.ShouldClose(new OverlayOptions { closeOnOutsideClick = true }, ClickArea.Content), Is.False);
        }

        [Test]
        public void OnlyTheTopOverlayReacts_SoOneClickClosesAtMostOne()
        {
            var both = new[]
            {
                new OverlayOptions { closeOnOutsideClick = true },
                new OverlayOptions { closeOnOutsideClick = true }
            };
            Assert.That(UiClosePolicy.OverlayToClose(both, ClickArea.Outside), Is.EqualTo(1));

            var topIgnores = new[] { new OverlayOptions { closeOnOutsideClick = true }, new OverlayOptions() };
            Assert.That(UiClosePolicy.OverlayToClose(topIgnores, ClickArea.Outside), Is.EqualTo(-1));
        }

        [Test]
        public void NoOverlays_NothingToClose()
        {
            Assert.That(UiClosePolicy.OverlayToClose(new OverlayOptions[0], ClickArea.Outside), Is.EqualTo(-1));
        }
    }
}
