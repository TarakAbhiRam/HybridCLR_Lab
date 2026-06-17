using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class GameLoader
{
    private static Assembly hotAssembly;
    private static bool isLoaded;

    public static void LoadAssembly(string path)
    {
        try
        {
            Debug.Log($"[GameLoader] LoadAssembly called with path: {path}");
            ScreenLogger.Instance.LogYellow($"Loading assembly from: {path}");
            ScreenLogger.Instance.LogYellow("Reading bytes...");

            byte[] bytes = File.ReadAllBytes(path);
            ScreenLogger.Instance.LogYellow($"Bytes read: {bytes.Length} bytes");

            ScreenLogger.Instance.LogYellow("Calling Assembly.Load()...");
            hotAssembly = Assembly.Load(bytes);
            isLoaded = true;

            Debug.Log($"[GameLoader] Assembly loaded successfully: {hotAssembly.FullName}");
            ScreenLogger.Instance.LogGreen($"Assembly loaded: {hotAssembly.FullName}");
            ScreenLogger.Instance.LogGreen($"Types found: {hotAssembly.GetTypes().Length}");
        }
        catch (Exception e)
        {
            isLoaded = false;
            hotAssembly = null;
            Debug.LogError($"[GameLoader] Failed to load assembly: {e.Message}\n{e.StackTrace}");
            ScreenLogger.Instance.LogRed($"Failed to load assembly: {e.Message}");
        }
    }

    public static void ReloadAssembly(string path)
    {
        Debug.Log($"[GameLoader] ReloadAssembly called with path: {path}");
        isLoaded = false;
        hotAssembly = null;
        ScreenLogger.Instance.LogYellow("Reloading assembly...");
        LoadAssembly(path);
    }

    public static bool IsLoaded() => isLoaded;

    public static Assembly GetAssembly() => hotAssembly;

    public static List<IPermissionGame> DiscoverGames()
    {
        List<IPermissionGame> games = new List<IPermissionGame>();

        if (!isLoaded || hotAssembly == null)
        {
            ScreenLogger.Instance.LogRed("Assembly not loaded");
            return games;
        }

        foreach (Type type in hotAssembly.GetTypes())
        {
            if (typeof(IPermissionGame).IsAssignableFrom(type) && !type.IsInterface && !type.IsAbstract)
            {
                Debug.Log($"[GameLoader] Discovered game type: {type.FullName}");
                ScreenLogger.Instance.LogGreen($"Found game type: {type.FullName}");
                IPermissionGame game = (IPermissionGame)Activator.CreateInstance(type);
                games.Add(game);
            }
        }

        return games;
    }
}
