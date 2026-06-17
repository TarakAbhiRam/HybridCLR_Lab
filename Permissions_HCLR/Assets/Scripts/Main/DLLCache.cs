using System;
using System.IO;
using UnityEngine;

public static class DLLCache
{
    private const string CACHE_FOLDER = "DownloadedDLLs";

    public static string GetStreamingAssetsPath(string fileName)
    {
        return Path.Combine(Application.streamingAssetsPath, fileName);
    }

    public static string GetCachePath(string fileName)
    {
        return Path.Combine(Application.persistentDataPath, CACHE_FOLDER, fileName);
    }

    public static bool HasCachedVersion(string fileName)
    {
        string path = GetCachePath(fileName);
        bool exists = File.Exists(path);
        Debug.Log($"[DLLCache] HasCachedVersion({fileName}): {exists} at {path}");
        return exists;
    }

    public static bool SaveToCache(string fileName, byte[] bytes)
    {
        try
        {
            string path = GetCachePath(fileName);
            string directory = Path.GetDirectoryName(path);

            if (!Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllBytes(path, bytes);
            ScreenLogger.Instance.LogGreen($"Saved to cache: {path} ({bytes.Length} bytes)");
            return true;
        }
        catch (Exception e)
        {
            ScreenLogger.Instance.LogRed($"Failed to save to cache: {e.Message}");
            return false;
        }
    }

    public static string GetActiveDLLPath(string baseFileName, string cachedFileName)
    {
        Debug.Log($"[DLLCache] GetActiveDLLPath: base={baseFileName}, cached={cachedFileName}");
        if (HasCachedVersion(cachedFileName))
        {
            string path = GetCachePath(cachedFileName);
            Debug.Log($"[DLLCache] Using cached version at: {path}");
            ScreenLogger.Instance.LogGreen("Using cached version");
            return path;
        }
        else
        {
            string path = GetStreamingAssetsPath(baseFileName);
            Debug.Log($"[DLLCache] Using StreamingAssets base version at: {path}");
            ScreenLogger.Instance.LogYellow("Using StreamingAssets base version");
            return path;
        }
    }
}
