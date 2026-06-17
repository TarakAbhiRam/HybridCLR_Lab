// File: Assets/Scripts/Main/DLLCache.cs

using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Manages DLL loading priority: downloaded updates first, then Local Server.
/// </summary>
public static class DLLCache
{
    private const string DLL_CACHE_FOLDER = "DownloadedDLLs";

    public static string GetDLLPath(string dllFileName)
    {
        // 1. Check PersistentDataPath (Downloaded Cache)
        string cachePath = GetCachePath(dllFileName);
        if (File.Exists(cachePath))
        {
            Debug.Log($"[DLLCache] ✅ Found in Download Cache: {cachePath}");
            return cachePath;
        }

        // 2. Check StreamingAssets (Base / Shipped Version)
        string streamingAssetPath = Path.Combine(Application.streamingAssetsPath, dllFileName);
        if (File.Exists(streamingAssetPath))
        {
             Debug.Log($"[DLLCache] 📦 Found in StreamingAssets: {streamingAssetPath}");
             return streamingAssetPath;
        }

        return null;
    }

    public static bool SaveToCache(string dllFileName, byte[] dllBytes)
    {
        try
        {
            string cachePath = GetCachePath(dllFileName);
            
            string cacheDir = Path.GetDirectoryName(cachePath);
            if (!Directory.Exists(cacheDir))
            {
                Directory.CreateDirectory(cacheDir);
            }

            File.WriteAllBytes(cachePath, dllBytes);
            Debug.Log($"[DLLCache] ✅ Saved DLL to cache: {cachePath} ({dllBytes.Length} bytes)");
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[DLLCache] ❌ Failed to save DLL: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Delete cached DLL (useful for clearing corrupted downloads).
    /// </summary>
    /// <param name="dllFileName">Name of DLL file to delete</param>
    public static void ClearCache(string dllFileName)
    {
        try
        {
            string cachePath = GetCachePath(dllFileName);
            
            if (File.Exists(cachePath))
            {
                File.Delete(cachePath);
                Debug.Log($"[DLLCache] 🗑️ Deleted cached DLL: {cachePath}");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[DLLCache] ❌ Failed to delete cache: {ex.Message}");
        }
    }

    /// <summary>
    /// Check if a downloaded version exists in cache.
    /// </summary>
    public static bool HasCachedVersion(string dllFileName)
    {
        string cachePath = GetCachePath(dllFileName);
        return File.Exists(cachePath);
    }

    /// <summary>
    /// Get the full path to a cached DLL file.
    /// </summary>
    public static string GetCachedDLLPath(string dllFileName)
    {
        return GetCachePath(dllFileName);
    }

    /// <summary>
    /// Get the full path to cached DLL location.
    /// </summary>
    private static string GetCachePath(string dllFileName)
    {
        return Path.Combine(Application.persistentDataPath, DLL_CACHE_FOLDER, dllFileName);
    }

    /// <summary>
    /// Get the cache directory path (for debugging).
    /// </summary>
    public static string GetCacheDirectory()
    {
        return Path.Combine(Application.persistentDataPath, DLL_CACHE_FOLDER);
    }
}