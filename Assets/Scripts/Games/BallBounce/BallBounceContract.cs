namespace BallBounce
{
    public sealed class BallBounceContract : IGameContract
    {
        public string GameId => "ballbounce";
        public string EntryClass => "BallBounce.BallBounceGame";
        public string RootPrefabName => "BallBounceRoot";
    }
}
