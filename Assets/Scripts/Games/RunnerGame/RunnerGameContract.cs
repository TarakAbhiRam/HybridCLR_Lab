namespace RunnerGame
{
    public sealed class RunnerGameContract : IGameContract
    {
        public string GameId => "runnergame";
        public string EntryClass => "RunnerGame.RunnerGameGame";
        public string RootPrefabName => "RunnerGameRoot";
    }
}
