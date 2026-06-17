namespace Clicker
{
    public sealed class ClickerContract : IGameContract
    {
        public string GameId => "clicker";
        public string EntryClass => "Clicker.ClickerGame";
        public string RootPrefabName => "ClickerRoot";
    }
}