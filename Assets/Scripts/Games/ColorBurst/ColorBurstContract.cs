namespace ColorBurst
{
    public sealed class ColorBurstContract : IGameContract
    {
        public string GameId => "colorburst";
        public string EntryClass => "ColorBurst.ColorBurstGame";
        public string RootPrefabName => "ColorBurstRoot";
    }
}
