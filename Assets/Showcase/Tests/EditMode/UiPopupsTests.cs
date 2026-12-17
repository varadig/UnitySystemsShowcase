using NUnit.Framework;
using Showcase.Demo;
using UnityEngine;

namespace Showcase.Tests
{
    public class UiPopupsTests
    {
        private sealed class FakePopup : IPopup
        {
            public bool Visible;
            public void Show() => Visible = true;
            public void Hide() => Visible = false;
        }

        [Test]
        public void Toggle_OpensOneAtATime_AndClosesOnSecondToggle()
        {
            var popups = new UiPopups();
            var a = new FakePopup();
            var b = new FakePopup();

            popups.Toggle(a);
            popups.Toggle(b);
            Assert.That(a.Visible, Is.False);
            Assert.That(b.Visible, Is.True);

            popups.Toggle(b);
            Assert.That(b.Visible, Is.False);
            Assert.That(popups.Current, Is.Null);
        }

        private sealed class FakeEntry : BuildingDirectory.IEntry
        {
            private readonly Rect _area;
            public FakeEntry(Rect area) => _area = area;
            public bool Contains(Vector2 worldPoint) => _area.Contains(worldPoint);
            public IPopup Popup => null;
        }

        [Test]
        public void BuildingDirectory_HitTestsAndForgetsRemovedEntries()
        {
            var directory = new BuildingDirectory();
            var entry = new FakeEntry(new Rect(0f, 0f, 1f, 1f));
            var handle = directory.Add(entry);

            Assert.That(directory.HitTest(new Vector2(0.5f, 0.5f)), Is.SameAs(entry));
            Assert.That(directory.HitTest(new Vector2(5f, 5f)), Is.Null);

            handle.Dispose();
            Assert.That(directory.HitTest(new Vector2(0.5f, 0.5f)), Is.Null);
        }
    }
}
