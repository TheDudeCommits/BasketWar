using System;
using System.Collections.Generic;
using BasketWar.Core;
using BasketWar.Runtime.Cards;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BasketWar.Presentation.Arena
{
    /// <summary>
    /// Runtime-built arena HUD. Keeping construction in code lets generated Arena scenes stay
    /// disposable while the presentation remains resolution-independent and controller-ready.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaHudView : MonoBehaviour
    {
        private static readonly Color Ink = new Color(0.018f, 0.022f, 0.04f, 0.96f);
        private static readonly Color SoftInk = new Color(0.035f, 0.045f, 0.075f, 0.9f);
        private static readonly Color Bone = new Color(0.96f, 0.92f, 0.82f, 1f);
        private static readonly Color Gold = new Color(1f, 0.73f, 0.25f, 1f);
        private static readonly Color Red = new Color(0.96f, 0.18f, 0.2f, 1f);
        private static readonly Color Blue = new Color(0.08f, 0.66f, 1f, 1f);
        private static readonly Color Mint = new Color(0.24f, 1f, 0.63f, 1f);
        private static readonly Color Muted = new Color(0.48f, 0.52f, 0.63f, 1f);

        private readonly CardSlotView[] _cardSlots = new CardSlotView[4];

        private Font _font;
        private Canvas _canvas;
        private Text _redScore;
        private Text _blueScore;
        private Text _clock;
        private Text _redArmy;
        private Text _blueArmy;
        private Image _healthFill;
        private Text _healthText;
        private Text _cashText;
        private Text _modeText;
        private Image _modePill;
        private Text _statusText;
        private Text _enemyIntentText;
        private RectTransform _crosshair;
        private Image _crosshairRing;
        private Text _crosshairMode;
        private CanvasGroup _meterGroup;
        private RectTransform _meterNeedle;
        private Image _perfectBand;
        private Text _meterReadout;
        private Text _meterPrompt;
        private CanvasGroup _feedbackGroup;
        private Image _feedbackPanel;
        private Text _feedbackText;
        private float _feedbackHideAt;
        private CanvasGroup _knockoutGroup;
        private Text _knockoutTitle;
        private Text _knockoutDetail;
        private Text _controlsText;
        private CardArtLibrary _artLibrary;
        private bool _built;
        private bool _charging;
        private float _meterValue;

        public event Action<int> CardClicked;

        private void RaiseCardClicked(int slot)
        {
            CardClicked?.Invoke(slot);
        }

        public void SetArtLibrary(CardArtLibrary library)
        {
            _artLibrary = library;
        }

        private void Awake()
        {
            BuildIfNeeded();
        }

        private void Update()
        {
            Animate(Time.unscaledTime);
        }

        public void SetScore(int redScore, int blueScore, int redFighters, int blueFighters)
        {
            BuildIfNeeded();
            _redScore.text = redScore.ToString("00");
            _blueScore.text = blueScore.ToString("00");
            _redArmy.text = "ARMY  " + redFighters + "/24";
            _blueArmy.text = "ARMY  " + blueFighters + "/24";
        }

        public void SetClock(int remainingSeconds)
        {
            BuildIfNeeded();
            int safeSeconds = Mathf.Max(0, remainingSeconds);
            _clock.text = (safeSeconds / 60).ToString("00") + ":" + (safeSeconds % 60).ToString("00");
            _clock.color = safeSeconds <= 30 ? Red : Bone;
        }

        public void SetHero(int health, int maxHealth, int cash, HeroMode mode)
        {
            BuildIfNeeded();
            float ratio = maxHealth > 0 ? Mathf.Clamp01((float)health / maxHealth) : 0f;
            _healthFill.fillAmount = ratio;
            _healthFill.color = ratio <= 0.25f ? Red : ratio <= 0.55f ? Gold : Mint;
            _healthText.text = health + " / " + maxHealth + " HP";
            _cashText.text = "$ " + cash;
            bool basketball = mode == HeroMode.Basketball;
            _modeText.text = basketball ? "BASKETBALL" : "FIGHTING";
            _modePill.color = basketball
                ? new Color(0.93f, 0.47f, 0.1f, 0.94f)
                : new Color(0.68f, 0.16f, 0.75f, 0.94f);
            _crosshairRing.color = basketball ? Gold : new Color(0.9f, 0.26f, 1f, 1f);
            _crosshairMode.text = basketball ? "SHOT" : "STRIKE";
        }

        public void SetStatus(string status)
        {
            BuildIfNeeded();
            _statusText.text = string.IsNullOrWhiteSpace(status) ? "READY" : status;
            _statusText.color = status == "STUNNED" ? Red : Bone;
        }

        public void SetEnemyIntent(string intent)
        {
            BuildIfNeeded();
            _enemyIntentText.text = string.IsNullOrWhiteSpace(intent)
                ? "RIVAL  READING THE COURT"
                : "RIVAL  " + intent.ToUpperInvariant();
        }

        public void SetShotMeter(bool charging, float normalizedValue, ShotTimingGrade timing)
        {
            BuildIfNeeded();
            _charging = charging;
            _meterValue = Mathf.Clamp01(normalizedValue);
            _meterNeedle.anchorMin = new Vector2(_meterValue, 0f);
            _meterNeedle.anchorMax = new Vector2(_meterValue, 1f);
            _meterNeedle.anchoredPosition = Vector2.zero;
            _meterReadout.text = charging
                ? GetTimingLabel(timing)
                : "RELEASE WINDOW";
            _meterReadout.color = timing == ShotTimingGrade.Perfect ? Mint : Bone;
            _meterPrompt.text = charging ? "RELEASE" : "HOLD SHOOT";
            _meterGroup.alpha = charging ? 1f : 0.52f;
        }

        public void SetHand(
            IReadOnlyList<string> hand,
            RuntimeCardCatalog catalog,
            int currentCash,
            Func<int, bool> canPlay)
        {
            BuildIfNeeded();
            for (int index = 0; index < _cardSlots.Length; index++)
            {
                if (hand == null || index >= hand.Count || catalog == null)
                {
                    _cardSlots[index].SetEmpty(index);
                    continue;
                }

                string contentId = hand[index];
                catalog.TryGet(contentId, out RuntimeCardDefinition definition);
                Sprite artwork = null;
                _artLibrary?.TryGet(contentId, out artwork);
                bool affordable = definition != null && currentCash >= definition.Cost;
                bool playable = canPlay == null ? affordable : canPlay(index);
                _cardSlots[index].SetCard(index, definition, artwork, affordable, playable);
            }
        }

        public void ShowFeedback(string message, bool positive, float duration = 1.65f)
        {
            BuildIfNeeded();
            _feedbackText.text = message;
            _feedbackText.color = positive ? Bone : new Color(1f, 0.76f, 0.66f, 1f);
            _feedbackPanel.color = positive
                ? new Color(0.02f, 0.2f, 0.16f, 0.94f)
                : new Color(0.3f, 0.035f, 0.06f, 0.94f);
            _feedbackGroup.alpha = 1f;
            _feedbackGroup.transform.localScale = Vector3.one * 0.94f;
            _feedbackHideAt = Time.unscaledTime + Mathf.Max(0.25f, duration);
        }

        public void ShowKnockout(bool visible, string title, string detail)
        {
            BuildIfNeeded();
            _knockoutTitle.text = string.IsNullOrWhiteSpace(title) ? "KNOCKOUT" : title;
            _knockoutDetail.text = detail ?? string.Empty;
            _knockoutGroup.alpha = visible ? 1f : 0f;
            _knockoutGroup.blocksRaycasts = visible;
            _knockoutGroup.interactable = visible;
        }

        public void SetControlsForGamepad(bool gamepad)
        {
            BuildIfNeeded();
            _controlsText.text = gamepad
                ? "MOVE  LEFT STICK    AIM  RIGHT STICK    SHOOT / STRIKE  R2    MODE  TRIANGLE    CARDS  D-PAD    SKILL  R1"
                : "MOVE  WASD    AIM  MOUSE    SHOOT / STRIKE  SPACE / LMB    MODE  Q    CARDS  1—4    SKILL  E";
            for (int index = 0; index < _cardSlots.Length; index++)
            {
                _cardSlots[index].SetInputHint(gamepad ? GetDpadHint(index) : (index + 1).ToString());
            }
        }

        private void BuildIfNeeded()
        {
            if (_built)
            {
                return;
            }

            _built = true;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();

            GameObject canvasObject = new GameObject(
                "Arena HUD Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 80;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            BuildScoreboard(canvasObject.transform);
            BuildHeroPanel(canvasObject.transform);
            BuildCrosshair(canvasObject.transform);
            BuildShotMeter(canvasObject.transform);
            BuildCards(canvasObject.transform);
            BuildFeedback(canvasObject.transform);
            BuildKnockout(canvasObject.transform);
            BuildControls(canvasObject.transform);

            SetScore(0, 0, 0, 0);
            SetClock(600);
            SetHero(100, 100, 0, HeroMode.Basketball);
            SetStatus("READY");
            SetEnemyIntent(null);
            SetShotMeter(false, 0f, ShotTimingGrade.Early);
            SetControlsForGamepad(false);
            ShowKnockout(false, null, null);
        }

        private void BuildScoreboard(Transform parent)
        {
            RectTransform topBar = CreatePanel(
                parent,
                "Scoreboard Backplate",
                Ink,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(980f, 112f),
                new Vector2(0f, -64f));
            CreateAccent(topBar, Red, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 88f), new Vector2(5f, 0f));
            CreateAccent(topBar, Blue, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(8f, 88f), new Vector2(-5f, 0f));
            CreateText(topBar, "CRIMSON", 18, FontStyle.Bold, Red, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(160f, 36f), new Vector2(118f, 24f));
            _redScore = CreateText(topBar, "00", 58, FontStyle.Bold, Bone, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(150f, 70f), new Vector2(278f, -4f));
            _redArmy = CreateText(topBar, "ARMY  0/24", 14, FontStyle.Bold, Muted, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(180f, 28f), new Vector2(116f, -24f));

            RectTransform clockPlate = CreatePanel(
                topBar,
                "Clock Plate",
                new Color(0.09f, 0.07f, 0.08f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(230f, 82f),
                Vector2.zero);
            CreateText(clockPlate, "LEAGUE MATCH", 12, FontStyle.Bold, Gold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(200f, 24f), new Vector2(0f, -15f));
            _clock = CreateText(clockPlate, "10:00", 43, FontStyle.Bold, Bone, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(210f, 58f), new Vector2(0f, -9f));

            _blueScore = CreateText(topBar, "00", 58, FontStyle.Bold, Bone, TextAnchor.MiddleCenter,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(150f, 70f), new Vector2(-278f, -4f));
            CreateText(topBar, "AZURE", 18, FontStyle.Bold, Blue, TextAnchor.MiddleCenter,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(160f, 36f), new Vector2(-118f, 24f));
            _blueArmy = CreateText(topBar, "ARMY  0/24", 14, FontStyle.Bold, Muted, TextAnchor.MiddleCenter,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(180f, 28f), new Vector2(-116f, -24f));
        }

        private void BuildHeroPanel(Transform parent)
        {
            RectTransform panel = CreatePanel(
                parent,
                "Captain Panel",
                Ink,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(390f, 142f),
                new Vector2(218f, 194f));
            CreateAccent(panel, Red, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(7f, -8f), new Vector2(5f, 0f));
            CreateText(panel, "CAPTAIN  /  RED ONE", 16, FontStyle.Bold, Bone, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240f, 30f), new Vector2(136f, -24f));

            RectTransform healthBar = CreatePanel(
                panel,
                "Health Bar",
                new Color(0.12f, 0.08f, 0.1f, 1f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(240f, 28f),
                new Vector2(140f, 4f));
            GameObject fillObject = new GameObject("Health Fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(healthBar, false);
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            Stretch(fillRect, 3f);
            _healthFill = fillObject.GetComponent<Image>();
            _healthFill.type = Image.Type.Filled;
            _healthFill.fillMethod = Image.FillMethod.Horizontal;
            _healthFill.fillOrigin = 0;
            _healthFill.raycastTarget = false;
            _healthText = CreateText(healthBar, "100 / 100 HP", 14, FontStyle.Bold, Bone, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            _cashText = CreateText(panel, "$ 0", 30, FontStyle.Bold, Gold, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(140f, 50f), new Vector2(86f, 34f));
            _modePill = CreatePanel(
                panel,
                "Mode Pill",
                Gold,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(150f, 38f),
                new Vector2(-88f, 34f)).GetComponent<Image>();
            _modeText = CreateText(_modePill.transform, "BASKETBALL", 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _statusText = CreateText(panel, "READY", 13, FontStyle.Bold, Muted, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(120f, 28f), new Vector2(-73f, -24f));

            _enemyIntentText = CreateText(parent, "RIVAL  READING THE COURT", 14, FontStyle.Bold, Blue, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(380f, 34f), new Vector2(-212f, -140f));
        }

        private void BuildCrosshair(Transform parent)
        {
            _crosshair = CreateRect(
                parent,
                "Aim Reticle",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(78f, 78f),
                new Vector2(0f, 35f));
            _crosshairRing = CreatePanel(
                _crosshair,
                "Reticle Core",
                Gold,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(10f, 10f),
                Vector2.zero).GetComponent<Image>();
            CreateAccent(_crosshair, Bone, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(3f, 18f), new Vector2(0f, -8f));
            CreateAccent(_crosshair, Bone, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(3f, 18f), new Vector2(0f, 8f));
            CreateAccent(_crosshair, Bone, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 3f), new Vector2(8f, 0f));
            CreateAccent(_crosshair, Bone, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(18f, 3f), new Vector2(-8f, 0f));
            _crosshairMode = CreateText(_crosshair, "SHOT", 10, FontStyle.Bold, Bone, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(80f, 20f), new Vector2(0f, -18f));
        }

        private void BuildShotMeter(Transform parent)
        {
            RectTransform root = CreatePanel(
                parent,
                "Shot Timing Meter",
                Ink,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(520f, 88f),
                new Vector2(0f, 344f));
            _meterGroup = root.gameObject.AddComponent<CanvasGroup>();
            _meterPrompt = CreateText(root, "HOLD SHOOT", 13, FontStyle.Bold, Gold, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(130f, 28f), new Vector2(76f, -17f));
            _meterReadout = CreateText(root, "RELEASE WINDOW", 13, FontStyle.Bold, Bone, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(190f, 28f), new Vector2(-104f, -17f));

            RectTransform bar = CreateRect(
                root,
                "Five Band Bar",
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 38f),
                new Vector2(0f, 25f));
            bar.offsetMin = new Vector2(18f, 18f);
            bar.offsetMax = new Vector2(-18f, 50f);
            CreateNormalizedBand(bar, "Early", 0f, 0.36f, new Color(0.7f, 0.08f, 0.13f, 1f));
            CreateNormalizedBand(bar, "Slightly Early", 0.36f, 0.46f, new Color(1f, 0.46f, 0.12f, 1f));
            _perfectBand = CreateNormalizedBand(bar, "Perfect", 0.46f, 0.54f, Mint);
            CreateNormalizedBand(bar, "Slightly Late", 0.54f, 0.64f, new Color(1f, 0.46f, 0.12f, 1f));
            CreateNormalizedBand(bar, "Late", 0.64f, 1f, new Color(0.7f, 0.08f, 0.13f, 1f));

            _meterNeedle = CreateRect(bar, "Needle", Vector2.zero, new Vector2(0f, 1f), new Vector2(5f, 0f), Vector2.zero);
            Image needleImage = _meterNeedle.gameObject.AddComponent<Image>();
            needleImage.color = Color.white;
            needleImage.raycastTarget = false;
            Outline outline = _meterNeedle.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        private void BuildCards(Transform parent)
        {
            RectTransform deckBackdrop = CreatePanel(
                parent,
                "Live Hand Backdrop",
                new Color(0.012f, 0.016f, 0.03f, 0.95f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(960f, 270f),
                new Vector2(0f, 158f));
            CreateText(deckBackdrop, "LIVE HAND  //  SCORE TO EARN CASH, DEPLOY WITHOUT PAUSING", 13, FontStyle.Bold, Muted, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(720f, 28f), new Vector2(0f, -18f));

            for (int index = 0; index < _cardSlots.Length; index++)
            {
                float x = -337.5f + index * 225f;
                RectTransform cardRoot = CreatePanel(
                    deckBackdrop,
                    "Card Slot " + (index + 1),
                    SoftInk,
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(205f, 222f),
                    new Vector2(x, 117f));
                _cardSlots[index] = new CardSlotView(this, cardRoot, _font, index);
            }
        }

        private void BuildFeedback(Transform parent)
        {
            RectTransform panel = CreatePanel(
                parent,
                "Arena Feedback",
                new Color(0.02f, 0.2f, 0.16f, 0.94f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(520f, 64f),
                new Vector2(0f, 182f));
            _feedbackPanel = panel.GetComponent<Image>();
            _feedbackGroup = panel.gameObject.AddComponent<CanvasGroup>();
            _feedbackGroup.alpha = 0f;
            _feedbackText = CreateText(panel, string.Empty, 23, FontStyle.Bold, Bone, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        private void BuildKnockout(Transform parent)
        {
            RectTransform wash = CreatePanel(
                parent,
                "Match Result Wash",
                new Color(0.02f, 0.006f, 0.015f, 0.82f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            wash.offsetMin = Vector2.zero;
            wash.offsetMax = Vector2.zero;
            _knockoutGroup = wash.gameObject.AddComponent<CanvasGroup>();
            _knockoutTitle = CreateText(wash, "KNOCKOUT", 94, FontStyle.Bold, Gold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(980f, 130f), new Vector2(0f, 48f));
            _knockoutDetail = CreateText(wash, string.Empty, 25, FontStyle.Bold, Bone, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(980f, 70f), new Vector2(0f, -55f));
        }

        private void BuildControls(Transform parent)
        {
            RectTransform strip = CreatePanel(
                parent,
                "Controls Strip",
                Ink,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(1540f, 42f),
                new Vector2(0f, 25f));
            _controlsText = CreateText(strip, string.Empty, 13, FontStyle.Bold, new Color(0.78f, 0.82f, 0.9f, 1f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(-28f, 0f), Vector2.zero);
        }

        private void Animate(float now)
        {
            if (!_built)
            {
                return;
            }

            float perfectPulse = 0.78f + Mathf.Sin(now * 7.5f) * 0.18f;
            _perfectBand.color = Color.Lerp(new Color(0.12f, 0.7f, 0.43f, 1f), Mint, perfectPulse);
            float crosshairPulse = _charging ? 1f + Mathf.Sin(now * 11f) * 0.08f : 1f;
            _crosshair.localScale = Vector3.one * crosshairPulse;

            if (_feedbackGroup.alpha > 0f)
            {
                _feedbackGroup.transform.localScale = Vector3.Lerp(
                    _feedbackGroup.transform.localScale,
                    Vector3.one,
                    1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                if (now > _feedbackHideAt)
                {
                    _feedbackGroup.alpha = Mathf.MoveTowards(
                        _feedbackGroup.alpha,
                        0f,
                        Time.unscaledDeltaTime * 3.4f);
                }
            }

            for (int index = 0; index < _cardSlots.Length; index++)
            {
                _cardSlots[index]?.Animate(now);
            }
        }

        private static string GetTimingLabel(ShotTimingGrade timing)
        {
            switch (timing)
            {
                case ShotTimingGrade.Perfect:
                    return "PERFECT";
                case ShotTimingGrade.SlightlyEarly:
                    return "SLIGHTLY EARLY";
                case ShotTimingGrade.SlightlyLate:
                    return "SLIGHTLY LATE";
                case ShotTimingGrade.Late:
                    return "LATE";
                default:
                    return "EARLY";
            }
        }

        private static string GetDpadHint(int index)
        {
            switch (index)
            {
                case 0:
                    return "D-UP";
                case 1:
                    return "D-RIGHT";
                case 2:
                    return "D-DOWN";
                default:
                    return "D-LEFT";
            }
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystemObject = new GameObject(
                "BasketWar Event System",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(eventSystemObject);
        }

        private RectTransform CreatePanel(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 size,
            Vector2 anchoredPosition)
        {
            RectTransform rect = CreateRect(parent, name, anchorMin, anchorMax, size, anchoredPosition);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static RectTransform CreateRect(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 size,
            Vector2 anchoredPosition)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
            return rect;
        }

        private Text CreateText(
            Transform parent,
            string value,
            int size,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 dimensions,
            Vector2 anchoredPosition)
        {
            RectTransform rect = CreateRect(parent, value + " Label", anchorMin, anchorMax, dimensions, anchoredPosition);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = _font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            Shadow shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.88f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        private static Image CreateNormalizedBand(
            RectTransform parent,
            string name,
            float minimum,
            float maximum,
            Color color)
        {
            GameObject bandObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            bandObject.transform.SetParent(parent, false);
            RectTransform rect = bandObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(minimum, 0f);
            rect.anchorMax = new Vector2(maximum, 1f);
            rect.offsetMin = new Vector2(1f, 0f);
            rect.offsetMax = new Vector2(-1f, 0f);
            Image image = bandObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void CreateAccent(
            Transform parent,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 size,
            Vector2 anchoredPosition)
        {
            RectTransform accent = CreateRect(parent, "Accent", anchorMin, anchorMax, size, anchoredPosition);
            Image image = accent.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private sealed class CardSlotView
        {
            private readonly ArenaHudView _owner;
            private readonly RectTransform _root;
            private readonly Image _panel;
            private readonly Image _art;
            private readonly Text _glyph;
            private readonly Text _cost;
            private readonly Text _name;
            private readonly Text _kind;
            private readonly Text _description;
            private readonly Text _inputHint;
            private readonly Button _button;
            private bool _playable;

            public CardSlotView(ArenaHudView owner, RectTransform root, Font font, int slot)
            {
                _owner = owner;
                _root = root;
                _panel = root.GetComponent<Image>();
                _panel.raycastTarget = true;
                _button = root.gameObject.AddComponent<Button>();
                _button.targetGraphic = _panel;
                int capturedSlot = slot;
                _button.onClick.AddListener(() => _owner.RaiseCardClicked(capturedSlot));

                ColorBlock colors = _button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
                colors.pressedColor = new Color(0.82f, 0.86f, 0.94f, 1f);
                colors.disabledColor = new Color(0.48f, 0.48f, 0.52f, 0.75f);
                colors.colorMultiplier = 1f;
                _button.colors = colors;

                RectTransform artFrame = owner.CreatePanel(
                    root,
                    "Artwork Frame",
                    new Color(0.09f, 0.11f, 0.16f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(187f, 101f),
                    new Vector2(0f, -59f));
                GameObject artObject = new GameObject("Artwork", typeof(RectTransform), typeof(Image));
                artObject.transform.SetParent(artFrame, false);
                RectTransform artRect = artObject.GetComponent<RectTransform>();
                Stretch(artRect, 3f);
                _art = artObject.GetComponent<Image>();
                _art.preserveAspect = true;
                _art.raycastTarget = false;
                _glyph = owner.CreateText(
                    artFrame,
                    "?",
                    44,
                    FontStyle.Bold,
                    Muted,
                    TextAnchor.MiddleCenter,
                    Vector2.zero,
                    Vector2.one,
                    Vector2.zero,
                    Vector2.zero);

                RectTransform costCoin = owner.CreatePanel(
                    root,
                    "Cost",
                    Gold,
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(45f, 36f),
                    new Vector2(26f, -20f));
                _cost = owner.CreateText(
                    costCoin,
                    "0",
                    20,
                    FontStyle.Bold,
                    new Color(0.12f, 0.08f, 0.03f, 1f),
                    TextAnchor.MiddleCenter,
                    Vector2.zero,
                    Vector2.one,
                    Vector2.zero,
                    Vector2.zero);
                _inputHint = owner.CreateText(
                    root,
                    (slot + 1).ToString(),
                    12,
                    FontStyle.Bold,
                    Bone,
                    TextAnchor.MiddleCenter,
                    new Vector2(1f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(66f, 24f),
                    new Vector2(-37f, -15f));
                _kind = owner.CreateText(
                    root,
                    "CARD",
                    10,
                    FontStyle.Bold,
                    Gold,
                    TextAnchor.MiddleLeft,
                    new Vector2(0f, 0f),
                    new Vector2(0f, 0f),
                    new Vector2(90f, 22f),
                    new Vector2(54f, 93f));
                _name = owner.CreateText(
                    root,
                    "EMPTY SLOT",
                    15,
                    FontStyle.Bold,
                    Bone,
                    TextAnchor.UpperLeft,
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(-20f, 42f),
                    new Vector2(0f, 66f));
                _description = owner.CreateText(
                    root,
                    string.Empty,
                    10,
                    FontStyle.Normal,
                    new Color(0.74f, 0.77f, 0.84f, 1f),
                    TextAnchor.UpperLeft,
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(-20f, 44f),
                    new Vector2(0f, 26f));
            }

            public void SetInputHint(string hint)
            {
                _inputHint.text = hint;
            }

            public void SetEmpty(int slot)
            {
                _playable = false;
                _button.interactable = false;
                _panel.color = new Color(0.035f, 0.04f, 0.06f, 0.75f);
                _art.sprite = null;
                _art.color = new Color(0.07f, 0.08f, 0.11f, 1f);
                _glyph.gameObject.SetActive(true);
                _glyph.text = "—";
                _cost.text = "—";
                _kind.text = "DRAWING";
                _name.text = "EMPTY SLOT";
                _description.text = string.Empty;
            }

            public void SetCard(
                int slot,
                RuntimeCardDefinition definition,
                Sprite artwork,
                bool affordable,
                bool playable)
            {
                if (definition == null)
                {
                    SetEmpty(slot);
                    return;
                }

                _playable = playable;
                _button.interactable = true;
                _panel.color = playable
                    ? new Color(0.065f, 0.082f, 0.13f, 0.98f)
                    : new Color(0.055f, 0.055f, 0.07f, 0.92f);
                _art.sprite = artwork;
                _art.color = artwork != null
                    ? (affordable ? Color.white : new Color(0.5f, 0.5f, 0.55f, 1f))
                    : GetFallbackColor(definition.Kind, affordable);
                _glyph.gameObject.SetActive(artwork == null);
                _glyph.text = CardPresentationText.GetKindLabel(definition.Kind).Substring(0, 1);
                _cost.text = definition.Cost.ToString();
                _cost.color = affordable ? new Color(0.12f, 0.08f, 0.03f, 1f) : Red;
                _kind.text = CardPresentationText.GetKindLabel(definition.Kind);
                _kind.color = GetKindColor(definition.Kind);
                _name.text = CardPresentationText.GetDisplayName(definition.ContentId);
                _description.text = CardPresentationText.GetDescription(definition);
            }

            public void Animate(float now)
            {
                float desiredScale = _playable
                    ? 1f + (Mathf.Sin(now * 3.5f + _root.GetSiblingIndex()) + 1f) * 0.005f
                    : 1f;
                _root.localScale = Vector3.Lerp(
                    _root.localScale,
                    Vector3.one * desiredScale,
                    1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            }

            private static Color GetKindColor(CardKind kind)
            {
                switch (kind)
                {
                    case CardKind.Fighter:
                        return new Color(1f, 0.48f, 0.22f, 1f);
                    case CardKind.Wildcard:
                        return new Color(0.68f, 0.35f, 1f, 1f);
                    case CardKind.ShooterRecruit:
                        return Blue;
                    default:
                        return Mint;
                }
            }

            private static Color GetFallbackColor(CardKind kind, bool affordable)
            {
                Color color = GetKindColor(kind);
                color = Color.Lerp(new Color(0.05f, 0.06f, 0.09f, 1f), color, 0.34f);
                if (!affordable)
                {
                    color = Color.Lerp(color, Color.black, 0.45f);
                }

                return color;
            }
        }
    }
}
