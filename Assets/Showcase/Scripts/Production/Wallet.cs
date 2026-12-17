using System;
using Showcase.Binding;

namespace Showcase.Production
{
    public sealed class Wallet
    {
        private readonly Observable<int> _coins;

        public Wallet(int startingCoins = 0) => _coins = new Observable<int>(Math.Max(0, startingCoins));

        public IReadOnlyObservable<int> Coins => _coins;

        public void Add(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Use TrySpend to remove coins.");
            _coins.Value += amount;
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));
            if (_coins.Value < amount)
                return false;

            _coins.Value -= amount;
            return true;
        }
    }
}
