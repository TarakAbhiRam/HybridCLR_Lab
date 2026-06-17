using System;
using System.Collections.Generic;
using UnityEngine;

public static class VersionCache
{
    private static readonly Dictionary<string, string> cache =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public static void Set(string id, string version)
    {
        if (string.IsNullOrWhiteSpace(id))
            return;
        cache[id] = version ?? string.Empty;
    }

    public static string Get(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;
        cache.TryGetValue(id, out var version);
        return version;
    }

    public static bool HasChanged(string id, string newVersion)
    {
        if (string.IsNullOrWhiteSpace(id))
            return false;
        if (!cache.TryGetValue(id, out var cached))
            return true;
        return !string.Equals(cached, newVersion, StringComparison.Ordinal);
    }

    public static void Clear()
    {
        cache.Clear();
        Debug.Log("[VersionCache] Cleared.");
    }
}
