using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class DownloadManager : MonoBehaviour
{
    public IEnumerator DownloadAssetBundle(
        string baseUrl,
        Action<AssetBundle, string> onComplete,
        bool clearUnityCache,
        bool addCacheBuster)
    {
        if (clearUnityCache)
        {
            Caching.ClearCache();
        }

        string requestUrl = baseUrl;
        if (addCacheBuster)
        {
            string separator = baseUrl.Contains("?") ? "&" : "?";
            requestUrl = baseUrl + separator + "t=" + DateTime.UtcNow.Ticks;
        }

        using UnityWebRequest request = UnityWebRequestAssetBundle.GetAssetBundle(requestUrl);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            onComplete?.Invoke(null, request.error);
            yield break;
        }

        AssetBundle bundle = DownloadHandlerAssetBundle.GetContent(request);
        if (bundle == null)
        {
            onComplete?.Invoke(null, "Downloaded bundle is null.");
            yield break;
        }

        onComplete?.Invoke(bundle, null);
    }
}
