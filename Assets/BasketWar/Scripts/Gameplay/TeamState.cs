using System;
using System.Collections.Generic;
using BasketWar.Core;

namespace BasketWar.Gameplay
{
    public sealed class TeamState
    {
        private readonly List<HeroState> _heroes;

        public TeamState(TeamId team, int heroSlotCount)
        {
            if (heroSlotCount < 1 || heroSlotCount > 2)
            {
                throw new ArgumentOutOfRangeException(nameof(heroSlotCount));
            }

            Team = team;
            _heroes = new List<HeroState>(heroSlotCount);
            for (int index = 0; index < heroSlotCount; index++)
            {
                _heroes.Add(new HeroState(team, index));
            }
        }

        public TeamId Team { get; }

        public IReadOnlyList<HeroState> Heroes
        {
            get { return _heroes; }
        }

        public int Score { get; private set; }

        public int ActiveFighterCount { get; private set; }

        public int ShooterRecruitCount { get; private set; }

        public int ActiveHeroCount
        {
            get
            {
                int count = 0;
                for (int index = 0; index < _heroes.Count; index++)
                {
                    if (!_heroes[index].IsKnockedOut)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int AggregateRemainingHealth
        {
            get
            {
                int total = 0;
                for (int index = 0; index < _heroes.Count; index++)
                {
                    total += _heroes[index].CurrentHealth;
                }

                return total;
            }
        }

        public int RequiredDefenderCount
        {
            get { return MatchRules.GetRequiredDefenderCount(ActiveHeroCount, ShooterRecruitCount); }
        }

        public bool AllHeroesKnockedOut
        {
            get { return ActiveHeroCount == 0; }
        }

        public HeroState GetHero(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _heroes.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }

            return _heroes[slotIndex];
        }

        public void AddScore(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            Score += amount;
        }

        public bool CanAddFighters(int amount)
        {
            return amount > 0 && ActiveFighterCount + amount <= MatchRules.MaximumFightersPerTeam;
        }

        public bool TryAddFighters(int amount)
        {
            if (!CanAddFighters(amount))
            {
                return false;
            }

            ActiveFighterCount += amount;
            return true;
        }

        public void RemoveFighters(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            ActiveFighterCount = Math.Max(0, ActiveFighterCount - amount);
        }

        public bool TryRecruitShooter()
        {
            if (ShooterRecruitCount >= MatchRules.MaximumShooterRecruitsPerTeam)
            {
                return false;
            }

            ShooterRecruitCount++;
            return true;
        }

        public bool TryRemoveShooterRecruit()
        {
            if (ShooterRecruitCount == 0)
            {
                return false;
            }

            ShooterRecruitCount--;
            return true;
        }
    }
}
