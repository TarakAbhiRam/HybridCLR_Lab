using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class DownloadManager : MonoBehaviour
{
    [SerializeField] private string serverURL = "http://localhost:8000";

    private const string DLL_FILENAME = "camera_v2.dll.bytes";

    public event Action<bool, string, string> OnUpdateCheckComplete;
    public event Action OnDownloadStarted;
    public event Action<float> OnDownloadProgress;
    public event Action<bool, string> OnDownloadComplete;

    public void CheckForUpdates()
    {
        Debug.Log("[DownloadManager] CheckForUpdates() called");
        ScreenLogger.Instance.LogYellow("Checking for updates...");
        string url = $"{serverURL}/camera_v2.dll";
        Debug.Log($"[DownloadManager] Update URL: {url}");
        ScreenLogger.Instance.LogYellow($"Update found at: {url}");
        OnUpdateCheckComplete?.Invoke(true, url, "v2 - Camera feed now renders live");
    }

    public void DownloadUpdate(string url)
    {
        StartCoroutine(DownloadCoroutine(url));
    }

    private IEnumerator DownloadCoroutine(string url)
    {
        Debug.Log($"[DownloadManager] DownloadCoroutine started: {url}");
        ScreenLogger.Instance.LogYellow($"Starting download from: {url}");
        OnDownloadStarted?.Invoke();

        string timestampedUrl = $"{url}?t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

        using (UnityWebRequest request = UnityWebRequest.Get(timestampedUrl))
        {
            request.SendWebRequest();

            while (!request.isDone)
            {
                OnDownloadProgress?.Invoke(request.downloadProgress);
                yield return null;
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[DownloadManager] Download failed: {request.error} (URL: {url})");
                ScreenLogger.Instance.LogRed($"Download failed: {request.error}");
                OnDownloadComplete?.Invoke(false, request.error);
                yield break;
            }

            byte[] data = request.downloadHandler.data;
            Debug.Log($"[DownloadManager] Downloaded {data.Length} bytes");
            ScreenLogger.Instance.LogGreen($"Downloaded {data.Length} bytes");

            if (DLLCache.SaveToCache(DLL_FILENAME, data))
            {
                ScreenLogger.Instance.LogGreen("Saved. Setting UseUpdate pref.");
                PlayerPrefs.SetInt("UseUpdate", 1);
                PlayerPrefs.Save();
                OnDownloadComplete?.Invoke(true, "Update ready");
            }
            else
            {
                ScreenLogger.Instance.LogRed("Save failed");
                OnDownloadComplete?.Invoke(false, "Save failed");
            }
        }
    }
}
