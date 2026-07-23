using System;
using System.Threading.Tasks;
using BasketWar.Networking;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BasketWar.Presentation
{
    /// <summary>
    /// Self-contained controller-first frontend. The generated scene only needs
    /// this component and an optional key-art sprite assignment.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FrontendMenuController : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(11, 13, 20, 255);
        private static readonly Color Parchment = new Color32(244, 222, 172, 255);
        private static readonly Color Brass = new Color32(221, 158, 63, 255);
        private static readonly Color Blue = new Color32(37, 118, 213, 255);
        private static readonly Color Red = new Color32(191, 49, 53, 255);

        [SerializeField] private Sprite backgroundArtwork;
        [SerializeField] private Sprite logoArtwork;
        [SerializeField] private string arenaSceneName = "Arena";

        private BasketWarSessionCoordinator sessionCoordinator;
        private Font font;
        private GameObject menuPanel;
        private GameObject partyPanel;
        private Text statusText;
        private Text partyCodeText;
        private Text partyCountText;
        private InputField joinCodeInput;
        private Button firstButton;
        private Button startMatchButton;
        private bool actionPending;

        public Sprite BackgroundArtwork
        {
            get => backgroundArtwork;
            set => backgroundArtwork = value;
        }

        public Sprite LogoArtwork
        {
            get => logoArtwork;
            set => logoArtwork = value;
        }

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            EnsureSessionCoordinator();
            BuildInterface();
        }

        private void OnEnable()
        {
            if (sessionCoordinator != null)
            {
                sessionCoordinator.SnapshotChanged += HandleSessionSnapshot;
            }
        }

        private void Start()
        {
            HandleSessionSnapshot(sessionCoordinator.Snapshot);
            if (firstButton != null)
            {
                EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
            }
        }

        private void OnDisable()
        {
            if (sessionCoordinator != null)
            {
                sessionCoordinator.SnapshotChanged -= HandleSessionSnapshot;
            }
        }

        private void EnsureSessionCoordinator()
        {
            sessionCoordinator = BasketWarSessionCoordinator.Instance;
            if (sessionCoordinator != null)
            {
                return;
            }

            var coordinatorObject = new GameObject("[BasketWar Session]");
            sessionCoordinator = coordinatorObject.AddComponent<BasketWarSessionCoordinator>();
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            var inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private void BuildInterface()
        {
            var canvasObject = new GameObject(
                "Frontend Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            CreateBackground(canvasObject.transform);
            CreateTitle(canvasObject.transform);
            menuPanel = CreateMenuPanel(canvasObject.transform);
            partyPanel = CreatePartyPanel(canvasObject.transform);
            CreateFooter(canvasObject.transform);
        }

        private void CreateBackground(Transform parent)
        {
            var background = CreateUiObject("Key Art", parent, typeof(Image));
            Stretch(background.GetComponent<RectTransform>());

            var image = background.GetComponent<Image>();
            image.sprite = backgroundArtwork;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = backgroundArtwork == null
                ? new Color32(15, 20, 31, 255)
                : Color.white;

            var wash = CreateUiObject("Readability Wash", parent, typeof(Image));
            Stretch(wash.GetComponent<RectTransform>());
            wash.GetComponent<Image>().color = new Color(0.015f, 0.02f, 0.035f, 0.24f);
            wash.GetComponent<Image>().raycastTarget = false;
        }

        private void CreateTitle(Transform parent)
        {
            if (logoArtwork != null)
            {
                var logoObject = CreateUiObject("BasketWar Logo", parent, typeof(Image));
                var logo = logoObject.GetComponent<Image>();
                logo.sprite = logoArtwork;
                logo.preserveAspect = true;
                logo.raycastTarget = false;
                SetRect(logo.rectTransform, 0.5f, 1f, 0.5f, 1f, -530f, -325f, 530f, -12f);
            }
            else
            {
                var title = CreateText(
                    "BASKETWAR",
                    parent,
                    82,
                    FontStyle.Bold,
                    Parchment,
                    TextAnchor.UpperCenter);
                SetRect(title.rectTransform, 0.5f, 1f, 0.5f, 1f, -520f, -40f, 520f, 70f);
                AddOutline(title.gameObject, new Color(0.08f, 0.02f, 0.01f, 0.95f), new Vector2(4f, -4f));
            }

            var subtitle = CreateText(
                "SCORE. SUMMON. SURVIVE.",
                parent,
                24,
                FontStyle.Bold,
                Brass,
                TextAnchor.MiddleCenter);
            SetRect(
                subtitle.rectTransform,
                0.5f,
                1f,
                0.5f,
                1f,
                -400f,
                logoArtwork == null ? -150f : -342f,
                400f,
                logoArtwork == null ? -105f : -297f);
            AddOutline(subtitle.gameObject, Ink, new Vector2(2f, -2f));
        }

        private GameObject CreateMenuPanel(Transform parent)
        {
            var panel = CreatePanel("Main Menu", parent);
            SetRect(panel.GetComponent<RectTransform>(), 0f, 0f, 0f, 1f, 64f, 86f, 530f, -205f);

            var heading = CreateText(
                "CHOOSE YOUR WAR",
                panel.transform,
                27,
                FontStyle.Bold,
                Parchment,
                TextAnchor.MiddleLeft);
            SetRect(heading.rectTransform, 0f, 1f, 1f, 1f, 28f, -76f, -28f, -22f);

            var y = -92f;
            firstButton = CreateButton(
                "OFFLINE 1v1",
                panel.transform,
                Blue,
                () => RunAction(() => StartOfflineAsync(false)));
            PlaceButton(firstButton, y);
            y -= 72f;

            var offlineTwo = CreateButton(
                "OFFLINE 2v2  •  EXPERIMENTAL",
                panel.transform,
                Blue,
                () => RunAction(() => StartOfflineAsync(true)));
            PlaceButton(offlineTwo, y);
            y -= 86f;

            var divider = CreateText(
                "PRIVATE ONLINE  •  SESSION LAB",
                panel.transform,
                18,
                FontStyle.Bold,
                Brass,
                TextAnchor.MiddleLeft);
            SetRect(divider.rectTransform, 0f, 1f, 1f, 1f, 28f, y - 22f, -28f, y + 22f);
            y -= 54f;

            var hostOne = CreateButton(
                "HOST 1v1 SESSION",
                panel.transform,
                Red,
                () => RunAction(() => HostAsync(false)));
            PlaceButton(hostOne, y);
            y -= 72f;

            var hostTwo = CreateButton(
                "HOST 2v2 SESSION",
                panel.transform,
                Red,
                () => RunAction(() => HostAsync(true)));
            PlaceButton(hostTwo, y);
            y -= 82f;

            joinCodeInput = CreateInputField(panel.transform);
            SetRect(joinCodeInput.GetComponent<RectTransform>(), 0f, 1f, 1f, 1f, 28f, y - 56f, -148f, y);

            var joinButton = CreateButton(
                "JOIN",
                panel.transform,
                Brass,
                () => RunAction(JoinAsync));
            SetRect(joinButton.GetComponent<RectTransform>(), 1f, 1f, 1f, 1f, -132f, y - 56f, -28f, y);
            y -= 76f;

            statusText = CreateText(
                "Ready.",
                panel.transform,
                17,
                FontStyle.Normal,
                new Color32(220, 224, 231, 255),
                TextAnchor.UpperLeft);
            statusText.horizontalOverflow = HorizontalWrapMode.Wrap;
            statusText.verticalOverflow = VerticalWrapMode.Overflow;
            SetRect(statusText.rectTransform, 0f, 0f, 1f, 0f, 28f, 24f, -28f, 84f);

            return panel;
        }

        private GameObject CreatePartyPanel(Transform parent)
        {
            var panel = CreatePanel("Party", parent);
            SetRect(panel.GetComponent<RectTransform>(), 0f, 0f, 0f, 1f, 64f, 86f, 530f, -205f);

            var heading = CreateText(
                "PRIVATE PARTY",
                panel.transform,
                28,
                FontStyle.Bold,
                Parchment,
                TextAnchor.MiddleCenter);
            SetRect(heading.rectTransform, 0f, 1f, 1f, 1f, 24f, -78f, -24f, -22f);

            var label = CreateText(
                "JOIN CODE",
                panel.transform,
                18,
                FontStyle.Bold,
                Brass,
                TextAnchor.MiddleCenter);
            SetRect(label.rectTransform, 0f, 1f, 1f, 1f, 24f, -142f, -24f, -100f);

            partyCodeText = CreateText(
                "------",
                panel.transform,
                50,
                FontStyle.Bold,
                Color.white,
                TextAnchor.MiddleCenter);
            partyCodeText.resizeTextForBestFit = true;
            partyCodeText.resizeTextMinSize = 24;
            partyCodeText.resizeTextMaxSize = 50;
            SetRect(partyCodeText.rectTransform, 0f, 1f, 1f, 1f, 28f, -220f, -28f, -148f);
            AddOutline(partyCodeText.gameObject, Ink, new Vector2(3f, -3f));

            partyCountText = CreateText(
                "1 / 2 WARRIORS",
                panel.transform,
                22,
                FontStyle.Bold,
                Parchment,
                TextAnchor.MiddleCenter);
            SetRect(partyCountText.rectTransform, 0f, 1f, 1f, 1f, 24f, -290f, -24f, -242f);

            var instruction = CreateText(
                "Share the code, then begin when your party is ready. Empty slots in offline practice are filled by AI.",
                panel.transform,
                17,
                FontStyle.Normal,
                new Color32(215, 220, 230, 255),
                TextAnchor.UpperCenter);
            SetRect(instruction.rectTransform, 0f, 1f, 1f, 1f, 40f, -390f, -40f, -308f);

            startMatchButton = CreateButton(
                "ENTER THE ARENA",
                panel.transform,
                Brass,
                BeginHostedMatch);
            SetRect(startMatchButton.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 28f, 118f, -28f, 180f);

            var leaveButton = CreateButton(
                "LEAVE PARTY",
                panel.transform,
                new Color32(75, 80, 92, 255),
                () => RunAction(LeavePartyAsync));
            SetRect(leaveButton.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 28f, 42f, -28f, 100f);

            panel.SetActive(false);
            return panel;
        }

        private void CreateFooter(Transform parent)
        {
            var footer = CreateText(
                "MOVE  WASD / LEFT STICK   •   SHOOT  SPACE / R2   •   MODE  Q / TRIANGLE   •   MENU  ENTER / CROSS",
                parent,
                17,
                FontStyle.Bold,
                new Color32(210, 215, 225, 255),
                TextAnchor.MiddleCenter);
            SetRect(footer.rectTransform, 0f, 0f, 1f, 0f, 40f, 18f, -40f, 62f);
            AddOutline(footer.gameObject, Ink, new Vector2(2f, -2f));
        }

        private async Task StartOfflineAsync(bool twoVersusTwo)
        {
            if (twoVersusTwo)
            {
                await sessionCoordinator.StartOfflineTwoVersusTwoAsync();
            }
            else
            {
                await sessionCoordinator.StartOfflineOneVersusOneAsync();
            }

            if (sessionCoordinator.Snapshot.IsConnected)
            {
                SceneManager.LoadScene(arenaSceneName, LoadSceneMode.Single);
            }
        }

        private async Task HostAsync(bool twoVersusTwo)
        {
            if (twoVersusTwo)
            {
                await sessionCoordinator.HostTwoVersusTwoAsync();
            }
            else
            {
                await sessionCoordinator.HostOneVersusOneAsync();
            }
        }

        private async Task JoinAsync()
        {
            await sessionCoordinator.JoinPrivateAsync(joinCodeInput.text);
        }

        private async Task LeavePartyAsync()
        {
            await sessionCoordinator.LeaveAsync();
        }

        private void BeginHostedMatch()
        {
            if (!sessionCoordinator.StartSynchronizedArena(arenaSceneName))
            {
                statusText.text = "Only the party host can start the arena.";
            }
        }

        private async void RunAction(Func<Task> action)
        {
            if (actionPending)
            {
                return;
            }

            actionPending = true;
            SetButtonsInteractable(false);

            try
            {
                await action();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                statusText.text = exception.Message;
            }
            finally
            {
                actionPending = false;
                SetButtonsInteractable(true);
            }
        }

        private void HandleSessionSnapshot(SessionSnapshot snapshot)
        {
            if (statusText == null)
            {
                return;
            }

            switch (snapshot.State)
            {
                case SessionConnectionState.Idle:
                    statusText.text = "Ready.";
                    menuPanel.SetActive(true);
                    partyPanel.SetActive(false);
                    break;
                case SessionConnectionState.StartingOffline:
                    statusText.text = "Raising the local arena...";
                    break;
                case SessionConnectionState.InitializingServices:
                    statusText.text = "Connecting to Unity services...";
                    break;
                case SessionConnectionState.SigningIn:
                    statusText.text = "Signing in securely...";
                    break;
                case SessionConnectionState.Hosting:
                    statusText.text = "Forging a private party...";
                    break;
                case SessionConnectionState.Joining:
                    statusText.text = "Joining the party...";
                    break;
                case SessionConnectionState.Connected:
                    if (snapshot.IsOffline)
                    {
                        statusText.text = "Local authority ready.";
                        break;
                    }

                    menuPanel.SetActive(false);
                    partyPanel.SetActive(true);
                    partyCodeText.text = string.IsNullOrEmpty(snapshot.JoinCode)
                        ? "------"
                        : snapshot.JoinCode;
                    partyCountText.text = $"{snapshot.PlayerCount} / {snapshot.MaxPlayers} WARRIORS";
                    startMatchButton.gameObject.SetActive(snapshot.IsHost);
                    break;
                case SessionConnectionState.Leaving:
                    statusText.text = "Leaving party...";
                    break;
                case SessionConnectionState.Error:
                    menuPanel.SetActive(true);
                    partyPanel.SetActive(false);
                    statusText.text = string.IsNullOrEmpty(snapshot.Error)
                        ? "The session could not be completed."
                        : snapshot.Error;
                    break;
            }
        }

        private void SetButtonsInteractable(bool interactable)
        {
            var buttons = GetComponentsInChildren<Button>(true);
            foreach (var button in buttons)
            {
                button.interactable = interactable;
            }
        }

        private GameObject CreatePanel(string name, Transform parent)
        {
            var panel = CreateUiObject(name, parent, typeof(Image), typeof(Outline));
            var image = panel.GetComponent<Image>();
            image.color = new Color(0.025f, 0.035f, 0.055f, 0.91f);

            var outline = panel.GetComponent<Outline>();
            outline.effectColor = new Color(Brass.r, Brass.g, Brass.b, 0.7f);
            outline.effectDistance = new Vector2(2f, -2f);
            return panel;
        }

        private Button CreateButton(string label, Transform parent, Color accent, UnityEngine.Events.UnityAction action)
        {
            var buttonObject = CreateUiObject(label, parent, typeof(Image), typeof(Button), typeof(Outline));
            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(accent.r * 0.52f, accent.g * 0.52f, accent.b * 0.52f, 0.98f);

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.22f, 1.22f, 1.22f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.7f);
            button.colors = colors;
            button.onClick.AddListener(action);

            var outline = buttonObject.GetComponent<Outline>();
            outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);

            var text = CreateText(label, buttonObject.transform, 21, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, 12f);
            text.raycastTarget = false;
            AddOutline(text.gameObject, Ink, new Vector2(1f, -1f));
            return button;
        }

        private InputField CreateInputField(Transform parent)
        {
            var fieldObject = CreateUiObject("Join Code", parent, typeof(Image), typeof(InputField), typeof(Outline));
            var image = fieldObject.GetComponent<Image>();
            image.color = new Color32(238, 239, 232, 245);

            var outline = fieldObject.GetComponent<Outline>();
            outline.effectColor = new Color(Brass.r, Brass.g, Brass.b, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);

            var inputText = CreateText(string.Empty, fieldObject.transform, 21, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
            SetRect(inputText.rectTransform, 0f, 0f, 1f, 1f, 14f, 5f, -12f, -5f);

            var placeholder = CreateText("JOIN CODE", fieldObject.transform, 18, FontStyle.Bold, new Color32(85, 87, 94, 180), TextAnchor.MiddleLeft);
            SetRect(placeholder.rectTransform, 0f, 0f, 1f, 1f, 14f, 5f, -12f, -5f);

            var field = fieldObject.GetComponent<InputField>();
            field.textComponent = inputText;
            field.placeholder = placeholder;
            field.characterLimit = 12;
            field.contentType = InputField.ContentType.Alphanumeric;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }

        private Text CreateText(
            string value,
            Transform parent,
            int size,
            FontStyle style,
            Color color,
            TextAnchor alignment)
        {
            var textObject = CreateUiObject("Text", parent, typeof(Text));
            var text = textObject.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static void AddOutline(GameObject target, Color color, Vector2 distance)
        {
            var outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
        }

        private static GameObject CreateUiObject(string name, Transform parent, params Type[] components)
        {
            var uiObject = new GameObject(name, typeof(RectTransform));
            uiObject.transform.SetParent(parent, false);
            foreach (var component in components)
            {
                uiObject.AddComponent(component);
            }

            return uiObject;
        }

        private static void PlaceButton(Button button, float top)
        {
            SetRect(button.GetComponent<RectTransform>(), 0f, 1f, 1f, 1f, 28f, top - 58f, -28f, top);
        }

        private static void Stretch(RectTransform rectTransform, float inset = 0f)
        {
            SetRect(rectTransform, 0f, 0f, 1f, 1f, inset, inset, -inset, -inset);
        }

        private static void SetRect(
            RectTransform rectTransform,
            float anchorMinX,
            float anchorMinY,
            float anchorMaxX,
            float anchorMaxY,
            float offsetMinX,
            float offsetMinY,
            float offsetMaxX,
            float offsetMaxY)
        {
            rectTransform.anchorMin = new Vector2(anchorMinX, anchorMinY);
            rectTransform.anchorMax = new Vector2(anchorMaxX, anchorMaxY);
            rectTransform.offsetMin = new Vector2(offsetMinX, offsetMinY);
            rectTransform.offsetMax = new Vector2(offsetMaxX, offsetMaxY);
        }
    }
}
