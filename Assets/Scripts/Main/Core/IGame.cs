public interface IGame
{
    string GetGameName();
    void Initialize();
    void StartGame();
    void UpdateGame();
    void EndGame();
    bool IsGameActive();
}
