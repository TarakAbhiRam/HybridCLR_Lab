// File: Assets/Scripts/Main/DownloadManager.cs
// This stays in Main assembly (AOT compiled)

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Handles downloading new DLL versions from server.
/// Simplified: Direct download without version check for dev iteration.
/// </summary>
public class DownloadManager : MonoBehaviour
{
    [Header("Server Configuration")]
    [SerializeField] private string serverURL = "http://localhost:8000";
    public string ServerURL => serverURL;
    
    // We save it as .bytes so Unity can load it as a TextAsset if needed (though we use File.ReadAllBytes)
    // and to match GameLoader expectations.
    private const string DLL_FILENAME = "HotUpdate_v2.dll.bytes";
    private const string REMOTE_DLL_FILENAME = "HotUpdate_v2.dll";

    // Callbacks
    public System.Action<bool, string, string> OnUpdateCheckComplete;
    public System.Action OnDownloadStarted;
    public System.Action<float> OnDownloadProgress;
    public System.Action<bool, string> OnDownloadComplete;

    /// <summary>
    /// Check if update is available on server.
    /// In this dev mode, we assume there is ALWAYS an update if the file exists.
    /// </summary>
    public void CheckForUpdates()
    {
        // Skip version check, just trigger "update found" immediately
        // The URL assumes the file is at the root of the server
        string downloadUrl = $"{serverURL}/{REMOTE_DLL_FILENAME}";
        Debug.Log($"[DownloadManager] Bypass check. Downloading directly: {downloadUrl}");
        
        OnUpdateCheckComplete?.Invoke(true, downloadUrl, "Hot Reload Build v2");
    }

    /// <summary>
    /// Download the new DLL from server.
    /// </summary>
    public void DownloadUpdate(string dllURL)
    {
        StartCoroutine(DownloadDLLCoroutine(dllURL));
    }

    private IEnumerator DownloadDLLCoroutine(string dllURL)
    {
        Debug.Log($"[DownloadManager] Downloading DLL from: {dllURL}");
        OnDownloadStarted?.Invoke();

        // Append timestamp to prevent caching
        string finalUrl = dllURL + (dllURL.Contains("?") ? "&" : "?") + $"t={DateTime.Now.Ticks}";

        using (UnityWebRequest request = UnityWebRequest.Get(finalUrl))
        {
            request.timeout = 30; // Longer timeout for file download

            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            
            while (!operation.isDone)
            {
                OnDownloadProgress?.Invoke(operation.progress);
                yield return null;
            }
            OnDownloadProgress?.Invoke(1.0f);

            if (request.result != UnityWebRequest.Result.Success)
            {
                string errorMsg = $"Download failed. URL: {dllURL} Error: {request.error}";
                Debug.LogError($"[DownloadManager] ❌ {errorMsg}");
                OnDownloadComplete?.Invoke(false, errorMsg);
                yield break;
            }

            byte[] dllBytes = request.downloadHandler.data;
            Debug.Log($"[DownloadManager] Downloaded {dllBytes.Length} bytes");

            // Save to cache
            bool saved = DLLCache.SaveToCache(DLL_FILENAME, dllBytes);
            
            if (saved)
            {
                // Update version pref just to track something
                PlayerPrefs.SetString("DLLVersion", DateTime.Now.ToString());
                PlayerPrefs.Save();

                Debug.Log($"[DownloadManager] ✅ DLL updated successfully!");
                OnDownloadComplete?.Invoke(true, "Update downloaded!");
            }
            else
            {
                Debug.LogError($"[DownloadManager] ❌ Failed to save DLL to cache");
                OnDownloadComplete?.Invoke(false, "Failed to save update");
            }
        }
    }
}