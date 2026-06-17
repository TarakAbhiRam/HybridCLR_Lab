public interface IGame
{
    void Initialize();
    void StartGame();
    void UpdateGame();
    void EndGame();
    string GetGameName();
    bool IsGameActive();
}
