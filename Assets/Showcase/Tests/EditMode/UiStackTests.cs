using System;
using NUnit.Framework;
using Showcase.UI;

namespace Showcase.Tests
{
    public class UiStackTests
    {
        private sealed class Item
        {
            public readonly string Name;
            public Item(string name) => Name = name;
        }

        private static readonly Item A = new Item("a");
        private static readonly Item B = new Item("b");
        private static readonly Item C = new Item("c");

        [Test]
        public void PushAndPop_FollowStackOrder()
        {
            var stack = new UiStack<Item>(protectRoot: false);
            stack.Push(A);
            stack.Push(B);

            Assert.That(stack.Top, Is.SameAs(B));
            Assert.That(stack.Pop(), Is.SameAs(B));
            Assert.That(stack.Pop(), Is.SameAs(A));
            Assert.That(stack.Pop(), Is.Null);
        }

        [Test]
        public void ProtectedRoot_CannotBePopped()
        {
            var stack = new UiStack<Item>(protectRoot: true);
            stack.Push(A);
            stack.Push(B);

            Assert.That(stack.Pop(), Is.SameAs(B));
            Assert.That(stack.Pop(), Is.Null);
            Assert.That(stack.Root, Is.SameAs(A));
            Assert.That(stack.Count, Is.EqualTo(1));
        }

        [Test]
        public void PopToRoot_KeepsOnlyTheRoot_AndReturnsRemovedTopFirst()
        {
            var stack = new UiStack<Item>(protectRoot: true);
            stack.Push(A);
            stack.Push(B);
            stack.Push(C);

            var removed = stack.PopToRoot();

            Assert.That(removed, Is.EqualTo(new[] { C, B }));
            Assert.That(stack, Is.EqualTo(new[] { A }));
        }

        [Test]
        public void PopToRoot_WithoutRoot_ClosesEverything()
        {
            var stack = new UiStack<Item>(protectRoot: false);
            stack.Push(A);
            stack.Push(B);

            Assert.That(stack.PopToRoot(), Has.Count.EqualTo(2));
            Assert.That(stack.Count, Is.Zero);
        }

        [Test]
        public void Replace_SwapsTheTop()
        {
            var stack = new UiStack<Item>(protectRoot: true);
            stack.Push(A);
            stack.Push(B);

            Assert.That(stack.Replace(C), Is.SameAs(B));
            Assert.That(stack, Is.EqualTo(new[] { A, C }));
        }

        [Test]
        public void Replace_RefusesToReplaceTheRoot()
        {
            var stack = new UiStack<Item>(protectRoot: true);
            stack.Push(A);

            Assert.Throws<InvalidOperationException>(() => stack.Replace(B));
            Assert.That(stack.Root, Is.SameAs(A));
        }

        [Test]
        public void PushingAnExistingItem_BringsItToTheTop()
        {
            var stack = new UiStack<Item>(protectRoot: false);
            stack.Push(A);
            stack.Push(B);

            Assert.That(stack.Push(A), Is.False);
            Assert.That(stack, Is.EqualTo(new[] { B, A }));
        }

        [Test]
        public void PushingTheRootAgain_LeavesItAtTheBottom()
        {
            var stack = new UiStack<Item>(protectRoot: true);
            stack.Push(A);
            stack.Push(B);

            stack.Push(A);

            Assert.That(stack, Is.EqualTo(new[] { A, B }));
        }

        [Test]
        public void Remove_TakesAnItemFromTheMiddle_ButNeverTheRoot()
        {
            var stack = new UiStack<Item>(protectRoot: true);
            stack.Push(A);
            stack.Push(B);
            stack.Push(C);

            Assert.That(stack.Remove(B), Is.True);
            Assert.That(stack.Remove(A), Is.False);
            Assert.That(stack, Is.EqualTo(new[] { A, C }));
        }
    }
}
