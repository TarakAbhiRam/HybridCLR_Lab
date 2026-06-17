using System.Collections.Generic;
using UnityEngine;

public static class GameRuntimeBridge
{
    public static GameObject CurrentGameRoot { get; private set; }
    public static AssetBundle CurrentAssetBundle { get; private set; }
    public static GameShell CurrentGameShell { get; private set; }
    public static byte[] CurrentDllBytes { get; private set; }
    public static byte[] CurrentBundleBytes { get; private set; }
    public static string CurrentDllDownloadUrl { get; private set; }
    public static Dictionary<string, byte[]> DllBytesMap { get; private set; }
    public static GameRuntimeContext CurrentGameContext { get; private set; }

    public static void SetCurrentGameRoot(GameObject root)
    {
        CurrentGameRoot = root;
        if (root != null)
        {
            Debug.Log($"[GameRuntimeBridge] Current game root set to '{root.name}'.");
        }
    }

    public static void SetCurrentAssetBundle(AssetBundle assetBundle)
    {
        CurrentAssetBundle = assetBundle;
        if (assetBundle != null)
        {
            Debug.Log("[GameRuntimeBridge] Current AssetBundle set.");
        }
    }

    public static void SetCurrentGameShell(GameShell gameShell)
    {
        CurrentGameShell = gameShell;
        if (gameShell != null)
        {
            Debug.Log("[GameRuntimeBridge] Current GameShell set.");
        }
    }

    public static void SetCurrentDllBytes(byte[] dllBytes)
    {
        CurrentDllBytes = dllBytes;
        if (dllBytes != null)
        {
            Debug.Log($"[GameRuntimeBridge] Current DLL bytes set ({dllBytes.Length} bytes).");
        }
    }

    public static void SetCurrentBundleBytes(byte[] bundleBytes)
    {
        CurrentBundleBytes = bundleBytes;
        if (bundleBytes != null)
        {
            Debug.Log($"[GameRuntimeBridge] Current AssetBundle bytes set ({bundleBytes.Length} bytes).");
        }
    }

    public static void SetCurrentDllDownloadUrl(string url)
    {
        CurrentDllDownloadUrl = url;
    }

    public static void SetDllBytesMap(Dictionary<string, byte[]> map)
    {
        DllBytesMap = map;
        Debug.Log($"[GameRuntimeBridge] DllBytesMap set with {(map != null ? map.Count : 0)} entries.");
    }

    public static void SetCurrentGameContext(GameRuntimeContext context)
    {
        CurrentGameContext = context;
        if (context != null)
            Debug.Log($"[GameRuntimeBridge] GameRuntimeContext set for game '{context.GameId}'.");
    }

    public static void Clear()
    {
        CurrentGameRoot = null;
        CurrentAssetBundle = null;
        CurrentGameShell = null;
        CurrentDllBytes = null;
        CurrentBundleBytes = null;
        CurrentDllDownloadUrl = null;
        DllBytesMap = null;
        CurrentGameContext = null;
        Debug.Log("[GameRuntimeBridge] Cleared runtime state.");
    }
}
