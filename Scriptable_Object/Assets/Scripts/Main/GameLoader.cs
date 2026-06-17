using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class GameLoader
{
    private static Dictionary<string, Assembly> loadedAssemblies = new Dictionary<string, Assembly>();

    public static Assembly LoadAssembly(string dllName)
{
    if (loadedAssemblies.ContainsKey(dllName))
    {
        Debug.LogWarning($"[GameLoader] {dllName} already loaded.");
        return loadedAssemblies[dllName];
    }

    string dllPath = null;
    bool useUpdate = PlayerPrefs.GetInt("UseUpdate", 0) == 1;

    if (useUpdate && DLLCache.HasCachedVersion(dllName + "_v2.dll.bytes"))
    {
        dllPath = DLLCache.GetCachedDLLPath(dllName + "_v2.dll.bytes");
        Debug.Log($"[GameLoader] 🚀 Using cached v2 at: {dllPath}");
    }

    if (dllPath == null)
    {
        dllPath = DLLCache.GetDLLPath(dllName + ".bytes");
        Debug.Log($"[GameLoader] ℹ️ Loading base version from StreamingAssets...");
    }

    if (dllPath == null)
    {
        Debug.LogError($"❌ DLL not found: {dllName}");
        return null;
    }

    byte[] bytes = File.ReadAllBytes(dllPath);
    Assembly assembly = Assembly.Load(bytes);
    loadedAssemblies[dllName] = assembly;

    Debug.Log($"[GameLoader] Loaded: {dllName}");
    return assembly;
}

    public static bool TryUnloadAssembly(string dllName)
    {
        if (!loadedAssemblies.ContainsKey(dllName))
        {
            Debug.LogWarning($"[GameLoader] Cannot unload {dllName}: not found in loaded cache.");
            return false;
        }

        loadedAssemblies.Remove(dllName);
        Debug.LogWarning($"[GameLoader] Removed {dllName} from cache only. True assembly unloading requires HybridCLR Professional version.");
        return true;
    }





    public static void UnloadAll()
    {
        if (loadedAssemblies.Count == 0)
        {
            return;
        }

        loadedAssemblies.Clear();
        Debug.LogWarning("[GameLoader] Cleared assembly cache. True assembly unloading requires HybridCLR Professional version.");
    }
}