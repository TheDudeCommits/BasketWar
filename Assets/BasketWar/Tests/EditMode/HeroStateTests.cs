using BasketWar.Core;
using BasketWar.Gameplay;
using NUnit.Framework;

namespace BasketWar.Tests.EditMode
{
    public sealed class HeroStateTests
    {
        [Test]
        public void HeroStartsWithApprovedHealthAndBasketballMode()
        {
            HeroState hero = new HeroState(TeamId.Red, 0);

            Assert.That(hero.CurrentHealth, Is.EqualTo(100));
            Assert.That(hero.MaxHealth, Is.EqualTo(100));
            Assert.That(hero.Mode, Is.EqualTo(HeroMode.Basketball));
            Assert.That(hero.IsKnockedOut, Is.False);
        }

        [Test]
        public void HealthDevelopmentHealsAndStopsAtOneHundredSixty()
        {
            HeroState hero = new HeroState(TeamId.Red, 0);
            hero.ApplyDamage(40);

            Assert.That(hero.UpgradeMaxHealth(25), Is.EqualTo(25));
            Assert.That(hero.MaxHealth, Is.EqualTo(125));
            Assert.That(hero.CurrentHealth, Is.EqualTo(85));
            Assert.That(hero.UpgradeMaxHealth(100), Is.EqualTo(35));
            Assert.That(hero.MaxHealth, Is.EqualTo(160));
            Assert.That(hero.CurrentHealth, Is.EqualTo(120));
        }

        [Test]
        public void KnockedOutHeroCannotSpendOrSwitchMode()
        {
            HeroState hero = new HeroState(TeamId.Blue, 0);
            hero.AddCash(10);
            hero.ApplyDamage(100);

            Assert.That(hero.IsKnockedOut, Is.True);
            Assert.That(hero.TrySpendCash(1), Is.False);
            Assert.That(hero.SetMode(HeroMode.Fighting), Is.False);
        }
    }
}
