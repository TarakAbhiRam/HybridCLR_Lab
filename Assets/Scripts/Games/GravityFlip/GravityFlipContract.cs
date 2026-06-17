namespace GravityFlip
{
    public sealed class GravityFlipContract : IGameContract
    {
        public string GameId => "gravityflip";
        public string EntryClass => "GravityFlip.GravityFlipGame";
        public string RootPrefabName => "GravityFlipRoot";
    }
}
