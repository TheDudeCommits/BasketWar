namespace BasketWar.Networking
{
    public readonly struct SessionSnapshot
    {
        public SessionSnapshot(
            SessionConnectionState state,
            bool isOffline,
            bool isHost,
            string sessionId,
            string joinCode,
            int playerCount,
            int maxPlayers,
            string error)
        {
            State = state;
            IsOffline = isOffline;
            IsHost = isHost;
            SessionId = sessionId ?? string.Empty;
            JoinCode = joinCode ?? string.Empty;
            PlayerCount = playerCount;
            MaxPlayers = maxPlayers;
            Error = error ?? string.Empty;
        }

        public SessionConnectionState State { get; }
        public bool IsOffline { get; }
        public bool IsHost { get; }
        public string SessionId { get; }
        public string JoinCode { get; }
        public int PlayerCount { get; }
        public int MaxPlayers { get; }
        public string Error { get; }
        public bool IsConnected => State == SessionConnectionState.Connected;
    }
}
