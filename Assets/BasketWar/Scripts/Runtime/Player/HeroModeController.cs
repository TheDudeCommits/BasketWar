using System;
using BasketWar.Core;
using UnityEngine;

namespace BasketWar.Runtime.Player
{
    /// <summary>
    /// Owns the local hero's basketball/fighting presentation mode. An authoritative
    /// network adapter can call TrySetMode after validating the same intent.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeroModeController : MonoBehaviour
    {
        [SerializeField] private BasketWarInputReader inputReader;
        [SerializeField] private HeroMode initialMode = HeroMode.Basketball;
        [SerializeField, Min(0f)] private float antiCancelSeconds = 0.15f;

        private HeroMode _currentMode;
        private float _nextModeChangeTime;

        public event Action<HeroMode> ModeChanged;
        public event Action<HeroMode> ModeChangeRejected;

        public HeroMode CurrentMode
        {
            get { return _currentMode; }
        }

        public bool CanChangeMode
        {
            get { return Time.time >= _nextModeChangeTime; }
        }

        private void Awake()
        {
            _currentMode = initialMode;
        }

        private void OnEnable()
        {
            Subscribe(inputReader);
        }

        private void OnDisable()
        {
            Unsubscribe(inputReader);
        }

        public void Configure(BasketWarInputReader input)
        {
            if (ReferenceEquals(inputReader, input))
            {
                return;
            }

            if (isActiveAndEnabled)
            {
                Unsubscribe(inputReader);
            }

            inputReader = input;

            if (isActiveAndEnabled)
            {
                Subscribe(inputReader);
            }
        }

        public bool ToggleMode()
        {
            HeroMode requested = _currentMode == HeroMode.Basketball
                ? HeroMode.Fighting
                : HeroMode.Basketball;
            return TrySetMode(requested);
        }

        public bool TrySetMode(HeroMode mode, bool ignoreRecovery = false)
        {
            if (mode == _currentMode)
            {
                return true;
            }

            if (!ignoreRecovery && !CanChangeMode)
            {
                ModeChangeRejected?.Invoke(mode);
                return false;
            }

            _currentMode = mode;
            _nextModeChangeTime = Time.time + antiCancelSeconds;
            ModeChanged?.Invoke(_currentMode);
            return true;
        }

        public void ResetMode(HeroMode mode = HeroMode.Basketball)
        {
            _nextModeChangeTime = 0f;
            if (_currentMode == mode)
            {
                return;
            }

            _currentMode = mode;
            ModeChanged?.Invoke(_currentMode);
        }

        private void Subscribe(BasketWarInputReader input)
        {
            if (input != null)
            {
                input.ToggleModePressed += OnToggleModePressed;
            }
        }

        private void Unsubscribe(BasketWarInputReader input)
        {
            if (input != null)
            {
                input.ToggleModePressed -= OnToggleModePressed;
            }
        }

        private void OnToggleModePressed()
        {
            ToggleMode();
        }
    }
}
