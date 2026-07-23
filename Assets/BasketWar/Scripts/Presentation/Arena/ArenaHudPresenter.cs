using System;
using BasketWar.Core;
using BasketWar.Gameplay;
using BasketWar.Runtime.AI;
using BasketWar.Runtime.Basketball;
using BasketWar.Runtime.Cards;
using BasketWar.Runtime.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BasketWar.Presentation.Arena
{
    /// <summary>
    /// Event bridge between authoritative match/runtime components and the code-generated HUD.
    /// It never mutates domain state except by forwarding explicit local card-play intent.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaHudPresenter : MonoBehaviour
    {
        private ArenaMatchCompositionRoot _composition;
        private ArenaHudView _view;
        private bool _subscribed;
        private float _nextSnapshotAt;
        private bool _lastResultVisible;

        public void Initialize(ArenaMatchCompositionRoot composition, CardArtLibrary artLibrary)
        {
            if (ReferenceEquals(_composition, composition) && _view != null)
            {
                _view.SetArtLibrary(artLibrary);
                RefreshSnapshot();
                return;
            }

            Unsubscribe();
            _composition = composition;
            EnsureView();
            _view.SetArtLibrary(artLibrary);
            Subscribe();
            RefreshSnapshot();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (_composition == null || _view == null || Time.unscaledTime < _nextSnapshotAt)
            {
                return;
            }

            _nextSnapshotAt = Time.unscaledTime + 0.1f;
            RefreshSnapshot();
        }

        private void EnsureView()
        {
            if (_view != null)
            {
                return;
            }

            GameObject viewObject = new GameObject("[Arena HUD]");
            viewObject.transform.SetParent(transform, false);
            _view = viewObject.AddComponent<ArenaHudView>();
        }

        private void Subscribe()
        {
            if (_subscribed || _composition == null || _view == null)
            {
                return;
            }

            _composition.FeedbackRaised += OnFeedbackRaised;
            _composition.BasketRegistered += OnBasketRegistered;
            _view.CardClicked += OnCardSlotPressed;

            if (_composition.LocalInput != null)
            {
                _composition.LocalInput.CardSlotPressed += OnCardSlotPressed;
                _composition.LocalInput.ActiveDeviceChanged += OnActiveDeviceChanged;
            }

            if (_composition.LocalShotMeter != null)
            {
                _composition.LocalShotMeter.ChargeStarted += OnChargeStarted;
                _composition.LocalShotMeter.ChargeRejected += OnChargeRejected;
                _composition.LocalShotMeter.MeterValueChanged += OnMeterValueChanged;
                _composition.LocalShotMeter.ShotReleased += OnShotReleased;
                _composition.LocalShotMeter.ChargeCancelled += OnChargeCancelled;
            }

            if (_composition.LocalShotController != null)
            {
                _composition.LocalShotController.ShotRejected += OnShotRejected;
                _composition.LocalShotController.ShotLaunched += OnShotLaunched;
                _composition.LocalShotController.ShotCompleted += OnShotCompleted;
            }

            if (_composition.LocalMode != null)
            {
                _composition.LocalMode.ModeChanged += OnModeChanged;
                _composition.LocalMode.ModeChangeRejected += OnModeChangeRejected;
            }

            if (_composition.LocalHealth != null)
            {
                _composition.LocalHealth.HealthChanged += OnHealthChanged;
                _composition.LocalHealth.Damaged += OnHeroDamaged;
                _composition.LocalHealth.Defeated += OnHeroDefeated;
                if (_composition.LocalHealth.Statuses != null)
                {
                    _composition.LocalHealth.Statuses.Changed += OnStatusChanged;
                }
            }

            if (_composition.LocalCardShop != null)
            {
                _composition.LocalCardShop.HandChanged += OnHandChanged;
                _composition.LocalCardShop.CardPlayed += OnCardPlayed;
                _composition.LocalCardShop.CardRejected += OnCardRejected;
            }

            if (_composition.RivalAI != null)
            {
                _composition.RivalAI.IntentChanged += OnRivalIntentChanged;
            }

            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed || _composition == null)
            {
                return;
            }

            _composition.FeedbackRaised -= OnFeedbackRaised;
            _composition.BasketRegistered -= OnBasketRegistered;
            if (_view != null)
            {
                _view.CardClicked -= OnCardSlotPressed;
            }

            if (_composition.LocalInput != null)
            {
                _composition.LocalInput.CardSlotPressed -= OnCardSlotPressed;
                _composition.LocalInput.ActiveDeviceChanged -= OnActiveDeviceChanged;
            }

            if (_composition.LocalShotMeter != null)
            {
                _composition.LocalShotMeter.ChargeStarted -= OnChargeStarted;
                _composition.LocalShotMeter.ChargeRejected -= OnChargeRejected;
                _composition.LocalShotMeter.MeterValueChanged -= OnMeterValueChanged;
                _composition.LocalShotMeter.ShotReleased -= OnShotReleased;
                _composition.LocalShotMeter.ChargeCancelled -= OnChargeCancelled;
            }

            if (_composition.LocalShotController != null)
            {
                _composition.LocalShotController.ShotRejected -= OnShotRejected;
                _composition.LocalShotController.ShotLaunched -= OnShotLaunched;
                _composition.LocalShotController.ShotCompleted -= OnShotCompleted;
            }

            if (_composition.LocalMode != null)
            {
                _composition.LocalMode.ModeChanged -= OnModeChanged;
                _composition.LocalMode.ModeChangeRejected -= OnModeChangeRejected;
            }

            if (_composition.LocalHealth != null)
            {
                _composition.LocalHealth.HealthChanged -= OnHealthChanged;
                _composition.LocalHealth.Damaged -= OnHeroDamaged;
                _composition.LocalHealth.Defeated -= OnHeroDefeated;
                if (_composition.LocalHealth.Statuses != null)
                {
                    _composition.LocalHealth.Statuses.Changed -= OnStatusChanged;
                }
            }

            if (_composition.LocalCardShop != null)
            {
                _composition.LocalCardShop.HandChanged -= OnHandChanged;
                _composition.LocalCardShop.CardPlayed -= OnCardPlayed;
                _composition.LocalCardShop.CardRejected -= OnCardRejected;
            }

            if (_composition.RivalAI != null)
            {
                _composition.RivalAI.IntentChanged -= OnRivalIntentChanged;
            }

            _subscribed = false;
        }

        private void RefreshSnapshot()
        {
            if (_composition == null || _view == null || _composition.Match == null)
            {
                return;
            }

            MatchState match = _composition.Match;
            _view.SetScore(
                match.RedTeam.Score,
                match.BlueTeam.Score,
                match.RedTeam.ActiveFighterCount,
                match.BlueTeam.ActiveFighterCount);
            _view.SetClock(Mathf.CeilToInt((float)match.RemainingTicks / MatchRules.TicksPerSecond));

            HeroHealthAdapter health = _composition.LocalHealth;
            CardShopCoordinator shop = _composition.LocalCardShop;
            HeroMode mode = _composition.LocalMode != null
                ? _composition.LocalMode.CurrentMode
                : HeroMode.Basketball;
            if (health != null)
            {
                int cash = shop != null && shop.Hero != null ? shop.Hero.Cash : health.State.Cash;
                _view.SetHero(health.CurrentHealth, health.MaxHealth, cash, mode);
                _view.SetStatus(GetStatusLabel(health));
            }

            RefreshHand();
            RefreshMatchResult(match);
        }

        private void RefreshHand()
        {
            CardShopCoordinator shop = _composition != null ? _composition.LocalCardShop : null;
            if (shop == null || !shop.IsInitialized)
            {
                return;
            }

            _view.SetHand(
                shop.Hand,
                shop.Catalog,
                shop.Hero.Cash,
                index =>
                {
                    if (index < 0 || index >= shop.Hand.Count)
                    {
                        return false;
                    }

                    return shop.Catalog.TryGet(
                               shop.Hand[index],
                               out RuntimeCardDefinition definition) &&
                           shop.Hero.Cash >= definition.Cost &&
                           shop.MatchPhase == MatchPhase.Playing;
                });
        }

        private void RefreshMatchResult(MatchState match)
        {
            bool visible = match.Phase == MatchPhase.Finished && match.Result != null;
            if (!visible)
            {
                if (_lastResultVisible)
                {
                    _view.ShowKnockout(false, null, null);
                }

                _lastResultVisible = false;
                return;
            }

            string title;
            string detail;
            if (!match.Result.HasWinner)
            {
                title = "DEADLOCK";
                detail = "THE LEAGUE RECORDS A DRAW";
            }
            else if (match.Result.Winner == TeamId.Red)
            {
                title = "VICTORY";
                detail = "RIVAL CAPTAIN DEFEATED  //  " + match.Result.Reason;
            }
            else
            {
                title = "KNOCKOUT";
                detail = "THE AZURE ARMY CLAIMS THE COURT  //  " + match.Result.Reason;
            }

            _view.ShowKnockout(true, title, detail.ToUpperInvariant());
            _lastResultVisible = true;
        }

        private void OnCardSlotPressed(int handIndex)
        {
            if (_composition == null)
            {
                return;
            }

            CardPlayResult result = _composition.TryPlayLocalCard(handIndex);
            if (!result.Succeeded)
            {
                _view.ShowFeedback(CardPresentationText.GetFailureMessage(result), false);
            }

            RefreshSnapshot();
        }

        private void OnCardPlayed(CardPlayResult result)
        {
            string name = CardPresentationText.GetDisplayName(result.ContentId).ToUpperInvariant();
            string tier = result.ResultingTier > 0 ? "  //  TIER " + result.ResultingTier : string.Empty;
            _view.ShowFeedback(name + tier, true);
            RefreshSnapshot();
        }

        private void OnCardRejected(CardPlayResult result)
        {
            _view.ShowFeedback(CardPresentationText.GetFailureMessage(result), false);
            RefreshSnapshot();
        }

        private void OnHandChanged(System.Collections.Generic.IReadOnlyList<string> hand)
        {
            RefreshHand();
        }

        private void OnChargeStarted()
        {
            _view.SetShotMeter(true, 0f, ShotTimingGrade.Early);
        }

        private void OnChargeRejected()
        {
            _view.ShowFeedback("BALL IS NOT READY", false, 1f);
        }

        private void OnMeterValueChanged(float value)
        {
            bool charging =
                _composition != null &&
                _composition.LocalShotMeter != null &&
                _composition.LocalShotMeter.IsCharging;
            ShotTimingGrade grade = ShotTimingRules.Classify(Mathf.Clamp01(value));
            _view.SetShotMeter(charging, value, grade);
        }

        private void OnShotReleased(ShotReleaseData release)
        {
            _view.SetShotMeter(false, release.MeterValue, release.TimingGrade);
            if (release.TimingGrade == ShotTimingGrade.Perfect)
            {
                _view.ShowFeedback("PERFECT RELEASE", true, 1.1f);
            }
        }

        private void OnChargeCancelled()
        {
            _view.SetShotMeter(false, 0f, ShotTimingGrade.Early);
        }

        private void OnShotRejected(ShotRejectionReason reason)
        {
            _view.ShowFeedback("SHOT BLOCKED  //  " + reason.ToString().ToUpperInvariant(), false);
        }

        private void OnShotLaunched(ShotLaunchData launch)
        {
            if (launch.Outcome.Blocked)
            {
                _view.ShowFeedback("REJECTED AT THE RIM", false);
            }
        }

        private void OnShotCompleted(ShotCompletionData completion)
        {
            if (completion.ResolvedOutcome.Blocked)
            {
                _view.ShowFeedback("BLOCKED", false);
            }
            else if (!completion.BasketConfirmed)
            {
                _view.ShowFeedback("OFF THE IRON", false, 1.1f);
            }
        }

        private void OnModeChanged(HeroMode mode)
        {
            RefreshSnapshot();
            _view.ShowFeedback(
                mode == HeroMode.Basketball ? "BASKETBALL MODE" : "FIGHTING MODE",
                true,
                0.9f);
        }

        private void OnModeChangeRejected(HeroMode mode)
        {
            _view.ShowFeedback("MODE SWITCH RECOVERING", false, 0.8f);
        }

        private void OnHealthChanged(HeroHealthAdapter hero)
        {
            RefreshSnapshot();
        }

        private void OnHeroDamaged(HeroHealthAdapter hero, int amount)
        {
            _view.ShowFeedback("-" + amount + " HP", false, 0.9f);
        }

        private void OnHeroDefeated(HeroHealthAdapter hero)
        {
            _view.ShowKnockout(true, "KNOCKOUT", "YOUR CAPTAIN HAS FALLEN");
        }

        private void OnStatusChanged()
        {
            if (_composition != null && _composition.LocalHealth != null)
            {
                _view.SetStatus(GetStatusLabel(_composition.LocalHealth));
            }
        }

        private void OnRivalIntentChanged(EnemyAIIntent intent)
        {
            _view.SetEnemyIntent(intent.ToString());
        }

        private void OnBasketRegistered(BasketScoreData score)
        {
            RefreshSnapshot();
        }

        private void OnFeedbackRaised(string message, bool positive)
        {
            _view.ShowFeedback(message, positive);
            RefreshSnapshot();
        }

        private void OnActiveDeviceChanged(InputDevice device)
        {
            _view.SetControlsForGamepad(device is Gamepad);
        }

        private static string GetStatusLabel(HeroHealthAdapter hero)
        {
            if (hero == null)
            {
                return "OFFLINE";
            }

            if (!hero.IsAlive)
            {
                return "KNOCKED OUT";
            }

            CombatStatusController statuses = hero.Statuses;
            if (statuses == null)
            {
                return "READY";
            }

            if (statuses.IsStunned)
            {
                return "STUNNED";
            }

            if (statuses.MoveSpeedMultiplier < 0.999f)
            {
                return "SLOWED";
            }

            if (statuses.MoveSpeedMultiplier > 1.001f ||
                statuses.AttackSpeedMultiplier > 1.001f)
            {
                return "HASTED";
            }

            if (statuses.IsControlImmune)
            {
                return "UNSTOPPABLE";
            }

            return "READY";
        }
    }
}
