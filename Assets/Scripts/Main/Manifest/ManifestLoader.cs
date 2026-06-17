using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class ManifestLoader : MonoBehaviour
{
    [SerializeField] private string serverURL = "http://localhost:8000";

    public event Action<ManifestData> OnManifestLoaded;
    public event Action<string> OnManifestFailed;

    public string ServerURL => serverURL;

    private void Awake()
    {
        Debug.Log($"[ManifestLoader] Initialized on '{name}'. Server base URL='{serverURL}'.");
    }

    public void FetchManifest()
    {
        Debug.Log($"[ManifestLoader] FetchManifest called. serverURL='{serverURL}'");
        StartCoroutine(FetchManifestRoutine());
    }

    private IEnumerator FetchManifestRoutine()
    {
        var url = BuildManifestUrl();
        Debug.Log($"[ManifestLoader] Fetching manifest from: {url}");

        using (var request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                var error = $"Manifest request failed: {request.error}, responseCode={request.responseCode}, url={url}";
                Fail(error);
                yield break;
            }

            var json = request.downloadHandler.text;
            Debug.Log($"[ManifestLoader] Manifest response OK. responseCode={request.responseCode}, bytes={request.downloadedBytes}, textLength={(json == null ? 0 : json.Length)}");
            if (string.IsNullOrWhiteSpace(json))
            {
                var error = "Manifest response was empty.";
                Fail(error);
                yield break;
            }

            ManifestData manifest;
            try
            {
                manifest = JsonUtility.FromJson<ManifestData>(json);
            }
            catch (Exception ex)
            {
                var error = $"Manifest JSON parse failed: {ex.Message}";
                Fail(error, ex);
                yield break;
            }

            if (manifest == null)
            {
                var error = "Manifest parse returned null.";
                Fail(error);
                yield break;
            }

            GameRegistry.Instance.CurrentManifest = manifest;
            GameRegistry.Instance.ServerURL = serverURL;
            GameRegistry.Instance.BaseUrl = !string.IsNullOrWhiteSpace(manifest.base_url)
                ? manifest.base_url
                : serverURL.TrimEnd('/') + "/";

            Debug.Log($"[ManifestLoader] Manifest loaded. manifest_version={manifest.manifest_version}, " +
                      $"base_url={GameRegistry.Instance.BaseUrl}, version={manifest.version}, " +
                      $"games={(manifest.games == null ? 0 : manifest.games.Count)}");
            try
            {
                OnManifestLoaded?.Invoke(manifest);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ManifestLoader] OnManifestLoaded subscriber exception: {ex}");
            }
        }
    }

    private void Fail(string error, Exception ex = null)
    {
        if (ex == null)
        {
            Debug.LogError($"[ManifestLoader] {error}");
        }
        else
        {
            Debug.LogError($"[ManifestLoader] {error} Exception={ex}");
        }

        try
        {
            OnManifestFailed?.Invoke(error);
        }
        catch (Exception subscriberEx)
        {
            Debug.LogError($"[ManifestLoader] OnManifestFailed subscriber exception: {subscriberEx}");
        }
    }

    private string BuildManifestUrl()
    {
        var trimmed = (serverURL ?? string.Empty).TrimEnd('/');
        var ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return $"{trimmed}/manifest.json?t={ts}";
    }
}
