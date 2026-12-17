using System.Collections.Generic;
using NUnit.Framework;
using Showcase.Binding;

namespace Showcase.Tests
{
    public class ObservableTests
    {
        [Test]
        public void Subscribe_InvokesImmediatelyWithCurrentValue()
        {
            var observable = new Observable<int>(7);
            var received = new List<int>();

            observable.Subscribe(received.Add);

            Assert.That(received, Is.EqualTo(new[] { 7 }));
        }

        [Test]
        public void Subscribe_WithoutImmediateInvoke_OnlyReceivesChanges()
        {
            var observable = new Observable<int>(7);
            var received = new List<int>();

            observable.Subscribe(received.Add, invokeImmediately: false);
            observable.Value = 8;

            Assert.That(received, Is.EqualTo(new[] { 8 }));
        }

        [Test]
        public void SettingEqualValue_DoesNotNotify()
        {
            var observable = new Observable<string>("a");
            var calls = 0;
            observable.Subscribe(_ => calls++, invokeImmediately: false);

            observable.Value = "a";

            Assert.That(calls, Is.Zero);
        }

        [Test]
        public void DisposingSubscription_StopsNotifications()
        {
            var observable = new Observable<int>();
            var calls = 0;
            var subscription = observable.Subscribe(_ => calls++, invokeImmediately: false);

            subscription.Dispose();
            observable.Value = 1;

            Assert.That(calls, Is.Zero);
            Assert.That(observable.SubscriberCount, Is.Zero);
        }

        [Test]
        public void SubscriberCanUnsubscribeDuringNotification()
        {
            var observable = new Observable<int>();
            var secondCalls = 0;
            System.IDisposable first = null;
            first = observable.Subscribe(_ => first.Dispose(), invokeImmediately: false);
            observable.Subscribe(_ => secondCalls++, invokeImmediately: false);

            Assert.DoesNotThrow(() => observable.Value = 1);
            Assert.That(secondCalls, Is.EqualTo(1));
            Assert.That(observable.SubscriberCount, Is.EqualTo(1));
        }

        [Test]
        public void Select_TracksSourceAndStopsAfterDispose()
        {
            var source = new Observable<int>(2);
            var doubled = source.Select(x => x * 2);

            source.Value = 5;
            Assert.That(doubled.Value, Is.EqualTo(10));

            doubled.Dispose();
            source.Value = 6;
            Assert.That(doubled.Value, Is.EqualTo(10));
            Assert.That(source.SubscriberCount, Is.Zero);
        }

        [Test]
        public void CombineWith_RecomputesWhenEitherSourceChanges()
        {
            var coins = new Observable<int>(10);
            var cost = new Observable<int>(20);
            var canAfford = coins.CombineWith(cost, (c, p) => c >= p);

            Assert.That(canAfford.Value, Is.False);
            coins.Value = 25;
            Assert.That(canAfford.Value, Is.True);
            cost.Value = 30;
            Assert.That(canAfford.Value, Is.False);
        }

        [Test]
        public void DisposeBag_DisposesEverything()
        {
            var observable = new Observable<int>();
            var bag = new DisposeBag();
            observable.Subscribe(_ => { }).AddTo(bag);
            observable.Subscribe(_ => { }).AddTo(bag);

            bag.Dispose();

            Assert.That(observable.SubscriberCount, Is.Zero);
            Assert.That(bag.Count, Is.Zero);
        }

        [Test]
        public void Command_RespectsCanExecute()
        {
            var enabled = new Observable<bool>(false);
            var runs = 0;
            var command = new Command(() => runs++, enabled);

            Assert.That(command.TryExecute(), Is.False);
            enabled.Value = true;
            Assert.That(command.TryExecute(), Is.True);
            Assert.That(runs, Is.EqualTo(1));
        }
    }
}
