using System.Collections.Generic;
using UnityEngine;

public static class DLLCache
{
    private static readonly Dictionary<string, byte[]> cache =
        new Dictionary<string, byte[]>(System.StringComparer.OrdinalIgnoreCase);

    public static void Store(string assemblyName, byte[] bytes)
    {
        if (string.IsNullOrWhiteSpace(assemblyName) || bytes == null)
            return;
        cache[assemblyName] = bytes;
        Debug.Log($"[DLLCache] Stored '{assemblyName}' ({bytes.Length} bytes).");
    }

    public static bool TryGet(string assemblyName, out byte[] bytes)
    {
        bytes = null;
        return !string.IsNullOrWhiteSpace(assemblyName) && cache.TryGetValue(assemblyName, out bytes);
    }

    public static void Invalidate(string assemblyName)
    {
        if (!string.IsNullOrWhiteSpace(assemblyName))
            cache.Remove(assemblyName);
    }

    public static void Clear()
    {
        cache.Clear();
        Debug.Log("[DLLCache] Cleared.");
    }
}
