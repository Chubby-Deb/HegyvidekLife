using HL.Contracts;

namespace HL.Core
{
    /// <summary>
    /// Household money in forints (spec 5.5): spending, earning, purchases, 80 % refunds, daily income. Publishes
    /// <see cref="MoneyChanged"/> on every change.
    /// </summary>
    public sealed class Economy : IEconomy
    {
        private readonly IEventHub hub;
        private int money;

        /// <summary>Creates the purse with <see cref="GameConstants.StartMoney"/>.</summary>
        public Economy(IEventHub hub)
        {
            this.hub = hub;
            money = GameConstants.StartMoney;
        }

        /// <inheritdoc/>
        public int Money { get { return money; } }

        /// <inheritdoc/>
        public bool CanAfford(int amount) { return amount <= 0 || amount <= money; }

        /// <inheritdoc/>
        public bool TrySpend(int amount, string reason)
        {
            if (amount < 0) { HLLog.Warn("Economy.TrySpend: negative amount " + amount + " (" + reason + ") refused"); return false; }
            if (amount == 0) return true;
            if (amount > money) return false;
            money -= amount;
            Publish(-amount, reason);
            return true;
        }

        /// <inheritdoc/>
        public void Earn(int amount, string reason)
        {
            if (amount < 0) { HLLog.Warn("Economy.Earn: negative amount " + amount + " (" + reason + ") ignored"); return; }
            if (amount == 0) return;
            long next = (long)money + amount;
            if (next > int.MaxValue) next = int.MaxValue;
            int delta = (int)(next - money);
            money = (int)next;
            Publish(delta, reason);
        }

        /// <summary>Buys something for its price ("Bought &lt;name&gt;"); false and no change when not affordable.</summary>
        public bool TryPurchase(int price, string itemName)
        {
            return TrySpend(price, "Bought " + (itemName ?? "item"));
        }

        /// <summary>Refunds <see cref="GameConstants.SellRefund"/> of a price ("Sold &lt;name&gt;") and returns the amount paid back.</summary>
        public int Refund(int price, string itemName)
        {
            int amount = RefundFor(price);
            Earn(amount, "Sold " + (itemName ?? "item"));
            return amount;
        }

        /// <summary>
        /// <see cref="GameConstants.SellRefund"/> (80 %) of a price, rounded half away from zero to whole forints. Decimal
        /// maths avoids float error (e.g. 1 250 → 1 000, 3 → 2).
        /// </summary>
        public static int RefundFor(int price)
        {
            if (price <= 0) return 0;
            decimal share = (decimal)GameConstants.SellRefund; // float → decimal keeps 7 significant digits: exactly 0.8
            return (int)System.Math.Round(price * share, System.MidpointRounding.AwayFromZero);
        }

        /// <summary>Sets the amount without an event (new game, load).</summary>
        internal void ResetTo(int amount)
        {
            money = amount < 0 ? 0 : amount;
        }

        /// <summary>Publishes the current amount once (after a reset or a load) so displays refresh.</summary>
        internal void Announce()
        {
            Publish(0, "Balance");
        }

        private void Publish(int delta, string reason)
        {
            if (hub != null) hub.Publish(new MoneyChanged(money, delta, reason ?? ""));
        }
    }
}
