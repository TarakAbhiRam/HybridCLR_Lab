using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System;

public class DownloadManager : MonoBehaviour
{
    [Header("Server")]
    [SerializeField] private string serverURL = "http://localhost:8000";
    private const string HOTUPDATE_CACHE_FILENAME = "HotUpdate_v2.dll.bytes";
    private const string HOTUPDATE_SERVER_FILENAME = "HotUpdate_v2.dll";
    private const string METADATA_CACHE_FILENAME = "mscorlib.dll";
    private const string METADATA_SERVER_FILENAME = "mscorlib.dll";
    private bool isDownloading;

    public Action<bool, string> OnDownloadComplete;
    public Action<float> OnDownloadProgress;

    public void DownloadLatestDLL()
    {
        if (isDownloading)
        {
            Debug.LogWarning("[DownloadManager] Download already in progress.");
            return;
        }

        StartCoroutine(DownloadCoroutine());
    }

    private IEnumerator DownloadCoroutine()
    {
        isDownloading = true;
        byte[] hotUpdateBytes = null;
        byte[] metadataBytes = null;

        yield return DownloadFile(serverURL + "/" + HOTUPDATE_SERVER_FILENAME, HOTUPDATE_SERVER_FILENAME,
            bytes => hotUpdateBytes = bytes,
            (success, error) =>
            {
                if (!success)
                {
                    Debug.LogError("[DownloadManager] Failed: " + error);
                    OnDownloadComplete?.Invoke(false, error);
                }
            });

        if (hotUpdateBytes == null)
        {
            isDownloading = false;
            yield break;
        }

        yield return DownloadFile(serverURL + "/" + METADATA_SERVER_FILENAME, METADATA_SERVER_FILENAME,
            bytes => metadataBytes = bytes,
            (success, error) =>
            {
                if (!success)
                {
                    Debug.LogError("[DownloadManager] Failed: " + error);
                    OnDownloadComplete?.Invoke(false, error);
                }
            });

        if (metadataBytes == null)
        {
            isDownloading = false;
            yield break;
        }

        bool hotUpdateSaved = DLLCache.SaveToCache(HOTUPDATE_CACHE_FILENAME, hotUpdateBytes);
        bool metadataSaved = DLLCache.SaveToCache(METADATA_CACHE_FILENAME, metadataBytes);
        bool saved = hotUpdateSaved && metadataSaved;

        OnDownloadComplete?.Invoke(saved,
            saved
                ? "Downloaded HotUpdate_v2.dll and mscorlib.dll successfully"
                : "Failed to save downloaded files");

        isDownloading = false;
    }

    private IEnumerator DownloadFile(string url, string displayName, Action<byte[]> onSuccess, Action<bool, string> onComplete)
    {
        Debug.Log("[DownloadManager] Downloading from: " + url);
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 30;
            var op = request.SendWebRequest();

            while (!op.isDone)
            {
                OnDownloadProgress?.Invoke(op.progress);
                yield return null;
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                onComplete(false, "Failed to download " + displayName + ": " + request.error);
                yield break;
            }

            byte[] bytes = request.downloadHandler.data;
            Debug.Log("[DownloadManager] Download complete: " + displayName + " Bytes: " + bytes.Length);
            onSuccess(bytes);
            onComplete(true, null);
        }
    }
}
