// File: Assets/Scripts/Main/GameLoader.cs

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Loads tictac.dll and discovers all IGame implementations.
/// </summary>
public static class GameLoader
{
    private static Assembly tictacAssembly;
    private static bool isLoaded = false;

    public static bool IsLoaded() => isLoaded && tictacAssembly != null;

    public static void LoadTicTacAssembly()
    {
        if (isLoaded)
        {
            Debug.LogWarning("tictac assembly already loaded!");
            return;
        }

        try
        {
            // LOGIC:
            // 1. Load base 'tictac.dll' from StreamingAssets on first boot.
            // 2. After a successful download, load cached 'tictac_v2.dll' on reloads.

            string dllPath = null;
            bool useUpdate = PlayerPrefs.GetInt("UseUpdate", 0) == 1;

            if (useUpdate && DLLCache.HasCachedVersion("tictac_v2.dll.bytes"))
            {
                dllPath = DLLCache.GetCachedDLLPath("tictac_v2.dll.bytes");
                Debug.Log($"[GameLoader] 🚀 Using cached Update (v2) at: {dllPath}");
            }

            if (dllPath == null)
            {
                Debug.Log("[GameLoader] ℹ️ Loading base version from StreamingAssets...");
                dllPath = DLLCache.GetDLLPath("tictac.dll.bytes");
            }

            if (dllPath == null)
            {
                Debug.LogError("❌ Critical: Neither 'tictac_v2.dll' nor 'tictac.dll' found!");
                return;
            }

            byte[] dllBytes = File.ReadAllBytes(dllPath);
            Debug.Log($"Loaded DLL bytes: {dllBytes.Length} bytes from {dllPath}");

            tictacAssembly = Assembly.Load(dllBytes);
            isLoaded = true;

            Debug.Log($" tictac assembly loaded successfully: {tictacAssembly.FullName}");
            Debug.Log($"   Assembly has {tictacAssembly.GetTypes().Length} types");
        }
        catch (Exception e)
        {
            Debug.LogError($" Failed to load tictac assembly: {e.Message}");
            Debug.LogError(e.StackTrace);
        }
    }

    public static void ReloadTicTacAssembly()
    {
        isLoaded = false;
        tictacAssembly = null;
        LoadTicTacAssembly();
    }

    public static Assembly GetHotUpdateAssembly() => tictacAssembly;

    public static List<IGame> DiscoverGames()
    {
        List<IGame> games = new List<IGame>();

        if (!isLoaded || tictacAssembly == null)
        {
            Debug.LogError("Cannot discover games - tictac assembly not loaded!");
            return games;
        }

        try
        {
            Type[] allTypes = tictacAssembly.GetTypes();
            Type gameInterface = typeof(IGame);

            foreach (Type type in allTypes)
            {
                if (type.IsInterface || type.IsAbstract) continue;

                if (gameInterface.IsAssignableFrom(type))
                {
                    Debug.Log($"Found game: {type.Name}");
                    games.Add((IGame)Activator.CreateInstance(type));
                }
            }

            Debug.Log($"✅ Discovered {games.Count} game(s) in tictac assembly");
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Failed to discover games: {e.Message}");
            Debug.LogError(e.StackTrace);
        }

        return games;
    }

    public static IGame GetGameByName(string gameName)
    {
        var games = DiscoverGames();
        return games.FirstOrDefault(g => g.GetGameName() == gameName);
    }
}