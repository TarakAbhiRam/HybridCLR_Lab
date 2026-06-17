using System.IO;
using UnityEngine;

public static class DLLCache
{
    private const string CACHE_FOLDER = "DownloadedDLLs";

    public static string GetStreamingAssetsDLLPath(string fileName)
    {
        string path = Path.Combine(Application.streamingAssetsPath, fileName);
        return File.Exists(path) ? path : null;
    }

    public static string GetCachedDLLPath(string fileName)
    {
        string path = GetCachePath(fileName);
        return File.Exists(path) ? path : null;
    }

    public static bool SaveToCache(string fileName, byte[] bytes)
    {
        try
        {
            string path = GetCachePath(fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
            Debug.Log("[DLLCache] Saved: " + path);
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError("[DLLCache] Failed to save: " + e.Message);
            return false;
        }
    }

    public static bool HasCached(string fileName)
    {
        return File.Exists(GetCachePath(fileName));
    }

    public static void ClearCache(string fileName)
    {
        string path = GetCachePath(fileName);
        if (File.Exists(path)) File.Delete(path);
    }

    private static string GetCachePath(string fileName)
    {
        return Path.Combine(Application.persistentDataPath, CACHE_FOLDER, fileName);
    }
}
