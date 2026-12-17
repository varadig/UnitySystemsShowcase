using System.Collections.Generic;
using NUnit.Framework;
using Showcase.Binding;

namespace Showcase.Tests
{
    public class SignalTests
    {
        [Test]
        public void Fire_ReachesSubscribers_AndDoesNotReplayToLateOnes()
        {
            var signal = new Signal<int>();
            var early = new List<int>();
            var late = new List<int>();

            signal.Subscribe(early.Add);
            signal.Fire(1);
            signal.Subscribe(late.Add);
            signal.Fire(2);

            Assert.That(early, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(late, Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void Select_MapsAndStopsAfterDispose()
        {
            var signal = new Signal<int>();
            var mapped = signal.Select(units => $"+{units}");
            var received = new List<string>();
            mapped.Subscribe(received.Add);

            signal.Fire(3);
            mapped.Dispose();
            signal.Fire(4);

            Assert.That(received, Is.EqualTo(new[] { "+3" }));
            Assert.That(signal.SubscriberCount, Is.Zero);
        }
    }
}
