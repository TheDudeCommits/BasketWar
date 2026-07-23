namespace BasketWar.Runtime.Basketball
{
    public struct DefenderContest
    {
        public DefenderContest(float pressure, bool blocked)
        {
            Pressure = pressure;
            Blocked = blocked;
        }

        public float Pressure { get; }

        public bool Blocked { get; }

        public static DefenderContest Uncontested
        {
            get { return new DefenderContest(0f, false); }
        }
    }
}
