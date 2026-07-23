namespace BasketWar.Networking
{
    public enum SessionConnectionState
    {
        Idle = 0,
        StartingOffline = 1,
        InitializingServices = 2,
        SigningIn = 3,
        Hosting = 4,
        Joining = 5,
        Connected = 6,
        Leaving = 7,
        Error = 8
    }
}
