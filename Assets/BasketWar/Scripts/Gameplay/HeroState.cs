using System;
using BasketWar.Core;

namespace BasketWar.Gameplay
{
    public sealed class HeroState
    {
        public HeroState(TeamId team, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }

            Team = team;
            SlotIndex = slotIndex;
            MaxHealth = MatchRules.StartingHeroHealth;
            CurrentHealth = MaxHealth;
            Mode = HeroMode.Basketball;
        }

        public TeamId Team { get; }

        public int SlotIndex { get; }

        public int CurrentHealth { get; private set; }

        public int MaxHealth { get; private set; }

        public int Cash { get; private set; }

        public HeroMode Mode { get; private set; }

        public bool IsKnockedOut
        {
            get { return CurrentHealth <= 0; }
        }

        public bool SetMode(HeroMode mode)
        {
            if (IsKnockedOut)
            {
                return false;
            }

            Mode = mode;
            return true;
        }

        public int ApplyDamage(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            int previous = CurrentHealth;
            CurrentHealth = Math.Max(0, CurrentHealth - amount);
            return previous - CurrentHealth;
        }

        public int Heal(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (IsKnockedOut)
            {
                return 0;
            }

            int previous = CurrentHealth;
            CurrentHealth = Math.Min(MaxHealth, CurrentHealth + amount);
            return CurrentHealth - previous;
        }

        public int UpgradeMaxHealth(int amount, bool healByIncrease = true)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (IsKnockedOut)
            {
                return 0;
            }

            int previousMaximum = MaxHealth;
            MaxHealth = Math.Min(MatchRules.MaximumHeroHealth, MaxHealth + amount);
            int appliedIncrease = MaxHealth - previousMaximum;

            if (healByIncrease)
            {
                CurrentHealth = Math.Min(MaxHealth, CurrentHealth + appliedIncrease);
            }

            return appliedIncrease;
        }

        public int AddCash(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            int previous = Cash;
            Cash = Math.Min(MatchRules.MaximumCash, Cash + amount);
            return Cash - previous;
        }

        public bool TrySpendCash(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (IsKnockedOut || Cash < amount)
            {
                return false;
            }

            Cash -= amount;
            return true;
        }
    }
}
