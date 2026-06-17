using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

public static class GameLoader
{
    private static Assembly gameLogicAssembly;
    private static bool isLoaded;

    public static void LoadAssemblies()
    {
        isLoaded = false;
        gameLogicAssembly = null;

        Assembly sharedLibAssembly = null;

        try
        {
            string sharedLibPath = Path.Combine(Application.streamingAssetsPath, "SharedLib.dll.bytes");
            byte[] sharedLibBytes = File.ReadAllBytes(sharedLibPath);
            sharedLibAssembly = Assembly.Load(sharedLibBytes);
            DebugScreen.Log("[GameLoader] SharedLib loaded");
        }
        catch (Exception ex)
        {
            DebugScreen.Log($"[GameLoader] SharedLib load failed: {ex.Message}");
        }

        try
        {
            string gameLogicPath = Path.Combine(Application.streamingAssetsPath, "GameLogic.dll.bytes");
            byte[] gameLogicBytes = File.ReadAllBytes(gameLogicPath);
            gameLogicAssembly = Assembly.Load(gameLogicBytes);
            DebugScreen.Log("[GameLoader] GameLogic loaded");
        }
        catch (Exception ex)
        {
            DebugScreen.Log($"[GameLoader] GameLogic load failed: {ex.Message}");
        }

        isLoaded = sharedLibAssembly != null && gameLogicAssembly != null;
        DebugScreen.Log($"[GameLoader] Ready: {isLoaded}");
    }

    public static List<IGame> DiscoverGames()
    {
        var games = new List<IGame>();

        if (!isLoaded || gameLogicAssembly == null)
        {
            DebugScreen.Log("[GameLoader] Discover skipped");
            return games;
        }

        try
        {
            Type[] gameTypes = gameLogicAssembly
                .GetTypes()
                .Where(type => typeof(IGame).IsAssignableFrom(type) && !type.IsAbstract && !type.IsInterface)
                .ToArray();

            foreach (Type gameType in gameTypes)
            {
                try
                {
                    IGame game = (IGame)Activator.CreateInstance(gameType);
                    games.Add(game);
                }
                catch (Exception ex)
                {
                    DebugScreen.Log($"[GameLoader] Instantiate failed: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            DebugScreen.Log($"[GameLoader] Discover failed: {ex.Message}");
        }

        DebugScreen.Log($"[GameLoader] Found {games.Count} game(s)");
        return games;
    }

    public static bool IsLoaded()
    {
        return isLoaded;
    }
}