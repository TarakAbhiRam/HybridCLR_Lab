using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class GameLoader
{
    private static Assembly _hotUpdateAssembly;

    public static bool IsLoaded => _hotUpdateAssembly != null;

    public static void LoadSupplementalMetadata()
    {
#if ENABLE_HYBRIDCLR
        string metadataDir = Path.Combine(Application.streamingAssetsPath, "AOTMetadata");
        string filePath = Path.Combine(metadataDir, "mscorlib.dll.bytes");

        if (!File.Exists(filePath))
        {
            Debug.LogError($"[GameLoader] AOT metadata file not found: {filePath}");
            return;
        }

        Type runtimeApiType = Type.GetType("HybridCLR.RuntimeApi, HybridCLR.Runtime");
        Type modeType = Type.GetType("HybridCLR.HomologousImageMode, HybridCLR.Runtime");
        if (runtimeApiType == null || modeType == null)
        {
            Debug.LogError("[GameLoader] HybridCLR runtime types not found; cannot load AOT metadata.");
            return;
        }

        object superSetMode = Enum.Parse(modeType, "SuperSet");
        MethodInfo loadMethod = runtimeApiType.GetMethod(
            "LoadMetadataForAOTAssembly",
            BindingFlags.Public | BindingFlags.Static,
            null,
            new[] { typeof(byte[]), modeType },
            null);

        if (loadMethod == null)
        {
            Debug.LogError("[GameLoader] RuntimeApi.LoadMetadataForAOTAssembly not found.");
            return;
        }

        Debug.Log($"[GameLoader] Loading AOT metadata from: {filePath}");
        byte[] dllBytes = File.ReadAllBytes(filePath);
        Debug.Log($"[GameLoader] Read mscorlib.dll.bytes ({dllBytes.Length} bytes)");

        object err = loadMethod.Invoke(null, new object[] { dllBytes, superSetMode });
        string errText = err?.ToString() ?? "null";

        if (string.Equals(errText, "OK", StringComparison.OrdinalIgnoreCase))
        {
            Debug.Log("[GameLoader] Loaded AOT metadata: mscorlib.dll.bytes");
        }
        else
        {
            Debug.LogError($"[GameLoader] Failed to load AOT metadata: mscorlib.dll.bytes, error: {errText}");
        }
#else
        Debug.Log("[GameLoader] HybridCLR not enabled, skipping supplemental metadata loading.");
#endif
    }

    public static void Load()
    {
        if (IsLoaded)
        {
            return;
        }

        LoadSupplementalMetadata();

        string dllPath = Path.Combine(Application.streamingAssetsPath, "HotUpdate.dll.bytes");
        if (!File.Exists(dllPath))
        {
            Debug.LogError($"[GameLoader] HotUpdate DLL not found: {dllPath}");
            return;
        }

        byte[] dllBytes = File.ReadAllBytes(dllPath);
        _hotUpdateAssembly = Assembly.Load(dllBytes);
        Debug.Log($"[GameLoader] Loaded HotUpdate assembly from: {dllPath}");
    }

    public static List<IGame> DiscoverGames()
    {
        List<IGame> games = new List<IGame>();

        if (!IsLoaded)
        {
            return games;
        }

        Type gameType = typeof(IGame);
        Type[] types = _hotUpdateAssembly.GetTypes();

        for (int i = 0; i < types.Length; i++)
        {
            Type candidate = types[i];
            if (candidate.IsAbstract || candidate.IsInterface)
            {
                continue;
            }

            if (!gameType.IsAssignableFrom(candidate))
            {
                continue;
            }

            if (Activator.CreateInstance(candidate) is IGame game)
            {
                games.Add(game);
            }
        }

        return games;
    }
}
