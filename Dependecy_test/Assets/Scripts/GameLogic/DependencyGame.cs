using UnityEngine;

public class DependencyGame : IGame
{
    private SharedHelper helper;
 
    public void Initialize()
    {
        helper = new SharedHelper();
        Debug.Log($"[DependencyGame] {helper.GetMessage()}");
        Debug.Log($"[DependencyGame] 3 + 4 = {helper.Add(3, 4)}");
    }

    public void StartGame()
    {
        Debug.Log("[DependencyGame] StartGame ok");
    }

    public void UpdateGame()
    {
    }

    public void EndGame()
    {
    }

    public string GetGameName()
    {
        return "Dependency Test Game";
    }

    public bool IsGameActive()
    {
        return true;
    }
}