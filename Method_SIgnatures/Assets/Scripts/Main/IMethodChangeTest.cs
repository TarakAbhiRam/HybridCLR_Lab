using System;

public interface IMethodChangeTest
{
    string GetGameName();
    void Initialize();
    void StartGame();
    void Configure(int difficulty);
    void SetLogger(System.Action<string> logger);
}