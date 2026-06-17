using System;
using UnityEngine;

public static class AssetBundleManager
{
    public static AssetBundle LoadFromMemory(byte[] bytes)
    {
        if (bytes == null || bytes.Length == 0)
        {
            Debug.LogError("[AssetBundleManager] Bytes were null or empty.");
            return null;
        }

        var bundle = AssetBundle.LoadFromMemory(bytes);
        if (bundle == null)
            Debug.LogError("[AssetBundleManager] Failed to load AssetBundle from memory bytes.");
        else
            Debug.Log("[AssetBundleManager] AssetBundle loaded from memory.");

        return bundle;
    }

    /// <summary>
    /// Attempts to load a prefab by exact name, then falls back to partial path matching.
    /// </summary>
    public static GameObject FindRootPrefab(AssetBundle bundle, string prefabName)
    {
        if (bundle == null || string.IsNullOrWhiteSpace(prefabName))
            return null;

        var direct = bundle.LoadAsset<GameObject>(prefabName);
        if (direct != null)
            return direct;

        foreach (var assetName in bundle.GetAllAssetNames())
        {
            if (assetName.EndsWith("/" + prefabName, StringComparison.OrdinalIgnoreCase) ||
                assetName.EndsWith("/" + prefabName + ".prefab", StringComparison.OrdinalIgnoreCase) ||
                assetName.Equals(prefabName, StringComparison.OrdinalIgnoreCase))
            {
                return bundle.LoadAsset<GameObject>(assetName);
            }
        }

        Debug.LogWarning($"[AssetBundleManager] Could not find prefab '{prefabName}' in bundle.");
        return null;
    }

    public static void UnloadBundle(AssetBundle bundle, bool unloadAllObjects)
    {
        if (bundle == null)
            return;
        bundle.Unload(unloadAllObjects);
        Debug.Log($"[AssetBundleManager] Unloaded AssetBundle (unloadAllObjects={unloadAllObjects}).");
    }
}
