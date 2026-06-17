using System.Collections.Generic;
using UnityEngine;

public static class AssetBundleCache
{
    private static readonly Dictionary<string, byte[]> cache =
        new Dictionary<string, byte[]>(System.StringComparer.OrdinalIgnoreCase);

    public static void Store(string bundleId, byte[] bytes)
    {
        if (string.IsNullOrWhiteSpace(bundleId) || bytes == null)
            return;
        cache[bundleId] = bytes;
        Debug.Log($"[AssetBundleCache] Stored '{bundleId}' ({bytes.Length} bytes).");
    }

    public static bool TryGet(string bundleId, out byte[] bytes)
    {
        bytes = null;
        return !string.IsNullOrWhiteSpace(bundleId) && cache.TryGetValue(bundleId, out bytes);
    }

    public static void Invalidate(string bundleId)
    {
        if (!string.IsNullOrWhiteSpace(bundleId))
            cache.Remove(bundleId);
    }

    public static void Clear()
    {
        cache.Clear();
        Debug.Log("[AssetBundleCache] Cleared.");
    }
}
