using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BasketWar.Networking
{
    /// <summary>
    /// Owns the lifetime of an offline NGO host or a private Unity Multiplayer
    /// Services session. Gameplay code consumes the immutable Snapshot and does
    /// not depend directly on Relay, Lobby, or Authentication.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BasketWarSessionCoordinator : MonoBehaviour
    {
        private const int OneVersusOnePlayers = 2;
        private const int TwoVersusTwoPlayers = 4;

        [SerializeField] private bool persistBetweenScenes = true;
        [SerializeField] private bool enableSceneManagement = true;

        private ISession currentSession;
        private SessionConnectionState state;
        private string lastError = string.Empty;
        private bool isOffline;
        private int offlineMaxPlayers;
        private bool operationInProgress;

        public static BasketWarSessionCoordinator Instance { get; private set; }

        public event Action<SessionSnapshot> SnapshotChanged;

        public SessionSnapshot Snapshot
        {
            get
            {
                return new SessionSnapshot(
                    state,
                    isOffline,
                    isOffline || (currentSession != null && currentSession.IsHost),
                    currentSession?.Id,
                    currentSession?.Code,
                    isOffline && state == SessionConnectionState.Connected
                        ? 1
                        : currentSession?.PlayerCount ?? 0,
                    isOffline ? offlineMaxPlayers : currentSession?.MaxPlayers ?? 0,
                    lastError);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            state = SessionConnectionState.Idle;

            if (persistBetweenScenes)
            {
                DontDestroyOnLoad(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            UnbindSession();
            Instance = null;
        }

        public Task HostOneVersusOneAsync()
        {
            return HostPrivateAsync(OneVersusOnePlayers);
        }

        public Task HostTwoVersusTwoAsync()
        {
            return HostPrivateAsync(TwoVersusTwoPlayers);
        }

        public Task StartOfflineOneVersusOneAsync()
        {
            return StartOfflineAsync(OneVersusOnePlayers);
        }

        public Task StartOfflineTwoVersusTwoAsync()
        {
            return StartOfflineAsync(TwoVersusTwoPlayers);
        }

        public async Task StartOfflineAsync(int maxPlayers)
        {
            ValidateMaxPlayers(maxPlayers);

            if (!TryBeginOperation(SessionConnectionState.StartingOffline))
            {
                return;
            }

            try
            {
                await LeaveCurrentSessionInternalAsync();
                EnsureNetworkManager();

                var manager = NetworkManager.Singleton;
                if (manager.IsListening)
                {
                    manager.Shutdown();
                }

                var transport = manager.GetComponent<UnityTransport>();
                transport.SetConnectionData("127.0.0.1", 7777, "127.0.0.1");

                if (!manager.StartHost())
                {
                    throw new InvalidOperationException("The local authoritative host could not start.");
                }

                isOffline = true;
                offlineMaxPlayers = maxPlayers;
                SetState(SessionConnectionState.Connected);
            }
            catch (Exception exception)
            {
                SetError(exception);
            }
            finally
            {
                operationInProgress = false;
            }
        }

        public async Task HostPrivateAsync(int maxPlayers)
        {
            ValidateMaxPlayers(maxPlayers);

            if (!TryBeginOperation(SessionConnectionState.InitializingServices))
            {
                return;
            }

            try
            {
                await LeaveCurrentSessionInternalAsync();
                EnsureNetworkManager();
                await InitializeServicesAndSignInAsync();
                SetState(SessionConnectionState.Hosting);

                var options = new SessionOptions
                {
                    Name = maxPlayers == OneVersusOnePlayers
                        ? "BasketWar 1v1"
                        : "BasketWar 2v2",
                    MaxPlayers = maxPlayers,
                    IsPrivate = true,
                    IsLocked = false
                }.WithRelayNetwork();

                var session = await MultiplayerService.Instance.CreateSessionAsync(options);
                BindSession(session);
                isOffline = false;
                SetState(SessionConnectionState.Connected);
            }
            catch (Exception exception)
            {
                SetError(exception);
            }
            finally
            {
                operationInProgress = false;
            }
        }

        public async Task JoinPrivateAsync(string joinCode)
        {
            var normalizedCode = string.IsNullOrWhiteSpace(joinCode)
                ? string.Empty
                : joinCode.Trim().ToUpperInvariant();

            if (normalizedCode.Length == 0)
            {
                SetError(new ArgumentException("Enter a valid BasketWar join code.", nameof(joinCode)));
                return;
            }

            if (!TryBeginOperation(SessionConnectionState.InitializingServices))
            {
                return;
            }

            try
            {
                await LeaveCurrentSessionInternalAsync();
                EnsureNetworkManager();
                await InitializeServicesAndSignInAsync();
                SetState(SessionConnectionState.Joining);

                var session = await MultiplayerService.Instance.JoinSessionByCodeAsync(normalizedCode);
                BindSession(session);
                isOffline = false;
                SetState(SessionConnectionState.Connected);
            }
            catch (Exception exception)
            {
                SetError(exception);
            }
            finally
            {
                operationInProgress = false;
            }
        }

        public async Task LeaveAsync()
        {
            if (!TryBeginOperation(SessionConnectionState.Leaving))
            {
                return;
            }

            try
            {
                await LeaveCurrentSessionInternalAsync();
                SetState(SessionConnectionState.Idle);
            }
            catch (Exception exception)
            {
                SetError(exception);
            }
            finally
            {
                operationInProgress = false;
            }
        }

        public bool StartSynchronizedArena(string sceneName = "Arena")
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                throw new ArgumentException("A scene name is required.", nameof(sceneName));
            }

            var manager = NetworkManager.Singleton;
            if (manager == null || !manager.IsListening || !manager.IsServer)
            {
                return false;
            }

            if (isOffline || !manager.NetworkConfig.EnableSceneManagement)
            {
                SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
                return true;
            }

            var status = manager.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            return status == SceneEventProgressStatus.Started;
        }

        public void ClearError()
        {
            if (state != SessionConnectionState.Error)
            {
                return;
            }

            lastError = string.Empty;
            SetState(SessionConnectionState.Idle);
        }

        private static void ValidateMaxPlayers(int maxPlayers)
        {
            if (maxPlayers != OneVersusOnePlayers && maxPlayers != TwoVersusTwoPlayers)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxPlayers),
                    maxPlayers,
                    "BasketWar sessions support exactly 2 players (1v1) or 4 players (2v2).");
            }
        }

        private bool TryBeginOperation(SessionConnectionState nextState)
        {
            if (operationInProgress)
            {
                return false;
            }

            operationInProgress = true;
            lastError = string.Empty;
            SetState(nextState);
            return true;
        }

        private async Task InitializeServicesAndSignInAsync()
        {
            SetState(SessionConnectionState.InitializingServices);

            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                SetState(SessionConnectionState.SigningIn);
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }

        private void EnsureNetworkManager()
        {
            if (NetworkManager.Singleton != null)
            {
                var existingTransport = NetworkManager.Singleton.GetComponent<UnityTransport>();
                if (existingTransport == null)
                {
                    throw new InvalidOperationException(
                        "The active NetworkManager requires a UnityTransport component.");
                }

                if (NetworkManager.Singleton.NetworkConfig == null)
                {
                    NetworkManager.Singleton.NetworkConfig = CreateNetworkConfig(existingTransport);
                }

                return;
            }

            var networkObject = new GameObject("[BasketWar Network]");
            networkObject.SetActive(false);

            var transport = networkObject.AddComponent<UnityTransport>();
            var manager = networkObject.AddComponent<NetworkManager>();
            manager.NetworkConfig = CreateNetworkConfig(transport);

            DontDestroyOnLoad(networkObject);
            networkObject.SetActive(true);
        }

        private NetworkConfig CreateNetworkConfig(UnityTransport transport)
        {
            return new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = enableSceneManagement,
                ProtocolVersion = 1,
                TickRate = 30
            };
        }

        private void BindSession(ISession session)
        {
            UnbindSession();
            currentSession = session ?? throw new ArgumentNullException(nameof(session));
            currentSession.Changed += HandleSessionChanged;
            currentSession.PlayerJoined += HandlePlayerChanged;
            currentSession.PlayerHasLeft += HandlePlayerChanged;
            currentSession.Deleted += HandleSessionEnded;
            currentSession.RemovedFromSession += HandleSessionEnded;
            currentSession.StateChanged += HandleSessionStateChanged;
            PublishSnapshot();
        }

        private void UnbindSession()
        {
            if (currentSession == null)
            {
                return;
            }

            currentSession.Changed -= HandleSessionChanged;
            currentSession.PlayerJoined -= HandlePlayerChanged;
            currentSession.PlayerHasLeft -= HandlePlayerChanged;
            currentSession.Deleted -= HandleSessionEnded;
            currentSession.RemovedFromSession -= HandleSessionEnded;
            currentSession.StateChanged -= HandleSessionStateChanged;
            currentSession = null;
        }

        private async Task LeaveCurrentSessionInternalAsync()
        {
            var sessionToLeave = currentSession;
            UnbindSession();

            if (sessionToLeave != null && sessionToLeave.IsMember)
            {
                await sessionToLeave.LeaveAsync();
            }

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }

            isOffline = false;
            offlineMaxPlayers = 0;
        }

        private void HandleSessionChanged()
        {
            PublishSnapshot();
        }

        private void HandlePlayerChanged(string _)
        {
            PublishSnapshot();
        }

        private void HandleSessionEnded()
        {
            UnbindSession();
            lastError = "The multiplayer session ended.";
            SetState(SessionConnectionState.Error);
        }

        private void HandleSessionStateChanged(SessionState sessionState)
        {
            if (sessionState == SessionState.Connected)
            {
                SetState(SessionConnectionState.Connected);
                return;
            }

            PublishSnapshot();
        }

        private void SetError(Exception exception)
        {
            lastError = exception?.Message ?? "Unknown multiplayer error.";
            Debug.LogException(exception, this);
            SetState(SessionConnectionState.Error);
        }

        private void SetState(SessionConnectionState nextState)
        {
            state = nextState;
            PublishSnapshot();
        }

        private void PublishSnapshot()
        {
            SnapshotChanged?.Invoke(Snapshot);
        }
    }
}
