using System;
using System.Collections.Generic;
using UnityEngine;

public class GameShell : MonoBehaviour
{
    private void Start()
    {
        List<IGame> games = null;
        IGame selectedGame = null;

        try
        {
            DebugScreen.Log("[GameShell] Starting test");
            GameLoader.LoadAssemblies();
            DebugScreen.Log($"[GameShell] Assemblies loaded: {GameLoader.IsLoaded()}");
        }
        catch (Exception ex)
        {
            DebugScreen.Log($"[GameShell] Load failed: {ex.Message}");
        }

        try
        {
            games = GameLoader.DiscoverGames();
            DebugScreen.Log($"[GameShell] Games found: {games.Count}");
        }
        catch (Exception ex)
        {
            DebugScreen.Log($"[GameShell] Discover failed: {ex.Message}");
        }

        try
        {
            if (games != null)
            {
                foreach (IGame game in games)
                {
                    if (game.GetGameName() == "Dependency Test Game")
                    {
                        selectedGame = game;
                        break;
                    }
                }
            }

            if (selectedGame == null)
            {
                DebugScreen.Log("[GameShell] Target game not found");
                return;
            }

            DebugScreen.Log("[GameShell] Running Dependency Test Game");
        }
        catch (Exception ex)
        {
            DebugScreen.Log($"[GameShell] Select failed: {ex.Message}");
            return;
        }

        try
        {
            selectedGame.Initialize();
        }
        catch (Exception ex)
        {
            DebugScreen.Log($"[GameShell] Initialize failed: {ex.Message}");
        }

        try
        {
            selectedGame.StartGame();
            DebugScreen.Log("[GameShell] Test complete");
        }
        catch (Exception ex)
        {
            DebugScreen.Log($"[GameShell] Start failed: {ex.Message}");
        }
    }
}