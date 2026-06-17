using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class ContentLoader : MonoBehaviour
{
    [SerializeField] private bool verboseProgressLogs = true;

    public event Action OnLoadComplete;
    public event Action<string> OnLoadFailed;
    public event Action<float> OnProgress;

    private float lastProgressLog = -1f;

    public IEnumerator LoadGameContent(GameManifest game)
    {
        if (game == null)
        {
            const string error = "Game manifest is null.";
            Debug.LogError($"[ContentLoader] {error}");
            SafeInvokeLoadFailed(error);
            yield break;
        }

        // Proto2 path: multi-DLL manifest
        if (game.dlls != null && game.dlls.Count > 0)
        {
            yield return StartCoroutine(LoadProto2Content(game));
            yield break;
        }

        // Proto1 fallback path
        yield return StartCoroutine(LoadProto1Content(game));
    }

    // ─── Proto2 ────────────────────────────────────────────────────────────────

    private IEnumerator LoadProto2Content(GameManifest game)
    {
        Debug.Log($"[ContentLoader] Proto2: loading {game.dlls.Count} DLL(s) for '{game.name}'.");

        var dllBytesMap = new Dictionary<string, byte[]>();
        int totalDlls = game.dlls.Count;

        for (int i = 0; i < totalDlls; i++)
        {
            var entry = game.dlls[i];

            // Skip download if already loaded and load_once is true
            if (entry.load_once && AssemblyManager.IsAssemblyLoaded(entry.assembly_name))
            {
                Debug.Log($"[ContentLoader] Skipping download for cached assembly '{entry.assembly_name}'.");
                EmitProgress((i + 1f) / totalDlls * 0.7f, $"dll-{entry.id}-cached");
                continue;
            }

            var baseUrl = !string.IsNullOrWhiteSpace(GameRegistry.Instance.BaseUrl)
                ? GameRegistry.Instance.BaseUrl
                : GameRegistry.Instance.ServerURL;

            var url = UrlResolver.Resolve(entry.url, baseUrl);
            if (string.IsNullOrWhiteSpace(url))
            {
                var error = $"DLL URL empty for id='{entry.id}'.";
                Debug.LogError($"[ContentLoader] {error}");
                SafeInvokeLoadFailed(error);
                yield break;
            }

            var finalUrl = UrlResolver.AppendCacheBuster(url);
            Debug.Log($"[ContentLoader] Downloading DLL '{entry.id}' from: {finalUrl}");

            using (var req = UnityWebRequest.Get(finalUrl))
            {
                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    EmitProgress((i + req.downloadProgress) / totalDlls * 0.7f, $"dll-{entry.id}");
                    yield return null;
                }

                if (req.result != UnityWebRequest.Result.Success)
                {
                    var error = $"DLL download failed for id='{entry.id}': {req.error}";
                    Debug.LogError($"[ContentLoader] {error}");
                    SafeInvokeLoadFailed(error);
                    yield break;
                }

                var bytes = req.downloadHandler.data;
                if (bytes == null || bytes.Length == 0)
                {
                    var error = $"Downloaded DLL data empty for id='{entry.id}'.";
                    Debug.LogError($"[ContentLoader] {error}");
                    SafeInvokeLoadFailed(error);
                    yield break;
                }

                dllBytesMap[entry.id] = bytes;
                Debug.Log($"[ContentLoader] DLL '{entry.id}' downloaded: {bytes.Length} bytes, " +
                          $"MD5={FileHashValidator.ComputeMD5(bytes)}");
            }

            EmitProgress((i + 1f) / totalDlls * 0.7f, $"dll-{entry.id}-complete");
        }

        GameRuntimeBridge.SetDllBytesMap(dllBytesMap);

        // For Proto1 compat set CurrentDllBytes to the first non-shared DLL
        foreach (var entry in game.dlls)
        {
            if (!entry.is_shared && dllBytesMap.TryGetValue(entry.id, out var mainBytes) &&
                mainBytes != null && mainBytes.Length > 0)
            {
                GameRuntimeBridge.SetCurrentDllBytes(mainBytes);
                var baseUrl = !string.IsNullOrWhiteSpace(GameRegistry.Instance.BaseUrl)
                    ? GameRegistry.Instance.BaseUrl
                    : GameRegistry.Instance.ServerURL;
                GameRuntimeBridge.SetCurrentDllDownloadUrl(UrlResolver.Resolve(entry.url, baseUrl));
                break;
            }
        }

        EmitProgress(0.7f, "dlls-complete");

        // Download asset bundles
        if (game.asset_bundles != null && game.asset_bundles.Count > 0)
        {
            var firstBundle = game.asset_bundles[0];
            var baseUrl = !string.IsNullOrWhiteSpace(GameRegistry.Instance.BaseUrl)
                ? GameRegistry.Instance.BaseUrl
                : GameRegistry.Instance.ServerURL;
            var bundleUrl = UrlResolver.Resolve(firstBundle.url, baseUrl);
            var finalBundleUrl = UrlResolver.AppendCacheBuster(bundleUrl);
            Debug.Log($"[ContentLoader] Downloading AssetBundle '{firstBundle.id}' from: {finalBundleUrl}");

            using (var req = UnityWebRequest.Get(finalBundleUrl))
            {
                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    EmitProgress(0.7f + req.downloadProgress * 0.3f, "assetbundle-download");
                    yield return null;
                }

                if (req.result != UnityWebRequest.Result.Success)
                {
                    var error = $"AssetBundle download failed: {req.error}";
                    Debug.LogError($"[ContentLoader] {error}");
                    SafeInvokeLoadFailed(error);
                    yield break;
                }

                var assetBytes = req.downloadHandler.data;
                if (assetBytes == null || assetBytes.Length == 0)
                {
                    const string error = "AssetBundle download returned empty data.";
                    Debug.LogError($"[ContentLoader] {error}");
                    SafeInvokeLoadFailed(error);
                    yield break;
                }

                GameRuntimeBridge.SetCurrentBundleBytes(assetBytes);
                Debug.Log($"[ContentLoader] AssetBundle '{firstBundle.id}' downloaded: {assetBytes.Length} bytes.");
            }
        }

        // Optional: metadata_dlls (non-fatal on failure)
        if (game.metadata_dlls != null)
        {
            foreach (var meta in game.metadata_dlls)
            {
                if (string.IsNullOrWhiteSpace(meta.url))
                    continue;

                var baseUrl = !string.IsNullOrWhiteSpace(GameRegistry.Instance.BaseUrl)
                    ? GameRegistry.Instance.BaseUrl
                    : GameRegistry.Instance.ServerURL;
                var url = UrlResolver.Resolve(meta.url, baseUrl);

                using (var req = UnityWebRequest.Get(UrlResolver.AppendCacheBuster(url)))
                {
                    yield return req.SendWebRequest();
                    if (req.result != UnityWebRequest.Result.Success)
                    {
                        var msg = $"Metadata DLL '{meta.id}' download failed: {req.error}";
                        if (meta.required)
                        {
                            Debug.LogError($"[ContentLoader] {msg}");
                            SafeInvokeLoadFailed(msg);
                            yield break;
                        }
                        Debug.LogWarning($"[ContentLoader] {msg} (non-fatal).");
                    }
                }
            }
        }

        EmitProgress(1f, "complete");
        Debug.Log($"[ContentLoader] Proto2 content load complete for '{game.name}'.");
        SafeInvokeLoadComplete();
    }

    // ─── Proto1 fallback ───────────────────────────────────────────────────────

    private IEnumerator LoadProto1Content(GameManifest game)
    {
        Debug.Log($"[ContentLoader] Proto1 path: loading '{game.name}'. " +
                  $"DLL URL='{game.dll_url}', Assets URL='{game.assets_url}'");

        var dllUrl = ResolveUrl(game.dll_url);
        if (string.IsNullOrWhiteSpace(dllUrl))
        {
            const string error = "DLL URL was empty.";
            Debug.LogError($"[ContentLoader] {error}");
            SafeInvokeLoadFailed(error);
            yield break;
        }

        var finalDllUrl = UrlResolver.AppendCacheBuster(dllUrl);
        GameRuntimeBridge.SetCurrentDllDownloadUrl(finalDllUrl);

        Debug.Log($"[ContentLoader] Downloading DLL from: {finalDllUrl}");
        using (var dllRequest = UnityWebRequest.Get(finalDllUrl))
        {
            var op = dllRequest.SendWebRequest();
            while (!op.isDone)
            {
                EmitProgress(dllRequest.downloadProgress * 0.8f, "dll-download");
                yield return null;
            }

            if (dllRequest.result != UnityWebRequest.Result.Success)
            {
                var error = $"DLL download failed: {dllRequest.error}, responseCode={dllRequest.responseCode}";
                Debug.LogError($"[ContentLoader] {error}");
                SafeInvokeLoadFailed(error);
                yield break;
            }

            var dllBytes = dllRequest.downloadHandler.data;
            if (dllBytes == null || dllBytes.Length == 0)
            {
                const string error = "Downloaded DLL data was empty.";
                Debug.LogError($"[ContentLoader] {error}");
                SafeInvokeLoadFailed(error);
                yield break;
            }

            Debug.Log($"[ContentLoader] DLL downloaded: {dllBytes.Length} bytes, " +
                      $"MD5={FileHashValidator.ComputeMD5(dllBytes)}");
            GameRuntimeBridge.SetCurrentDllBytes(dllBytes);
        }

        EmitProgress(0.8f, "dll-download-complete");

        if (string.IsNullOrWhiteSpace(game.assets_url))
        {
            const string error = "assets_url is required. AssetBundle-first mode is enforced.";
            Debug.LogError($"[ContentLoader] {error}");
            SafeInvokeLoadFailed(error);
            yield break;
        }

        var assetsUrl = ResolveUrl(game.assets_url);
        var finalAssetsUrl = UrlResolver.AppendCacheBuster(assetsUrl);
        Debug.Log($"[ContentLoader] Downloading AssetBundle from: {finalAssetsUrl}");

        using (var assetRequest = UnityWebRequest.Get(finalAssetsUrl))
        {
            var op = assetRequest.SendWebRequest();
            while (!op.isDone)
            {
                EmitProgress(0.8f + assetRequest.downloadProgress * 0.2f, "assetbundle-download");
                yield return null;
            }

            if (assetRequest.result != UnityWebRequest.Result.Success)
            {
                var error = $"AssetBundle download failed: {assetRequest.error}, responseCode={assetRequest.responseCode}";
                Debug.LogError($"[ContentLoader] {error}");
                SafeInvokeLoadFailed(error);
                yield break;
            }

            var assetBytes = assetRequest.downloadHandler.data;
            if (assetBytes == null || assetBytes.Length == 0)
            {
                const string error = "AssetBundle download succeeded but returned empty data.";
                Debug.LogError($"[ContentLoader] {error}");
                SafeInvokeLoadFailed(error);
                yield break;
            }

            GameRuntimeBridge.SetCurrentBundleBytes(assetBytes);
            Debug.Log($"[ContentLoader] AssetBundle downloaded: {assetBytes.Length} bytes.");
        }

        EmitProgress(1f, "complete");
        Debug.Log($"[ContentLoader] Proto1 content load complete for '{game.name}'.");
        SafeInvokeLoadComplete();
    }

    private static string ResolveUrl(string rawUrl)
    {
        var baseUrl = !string.IsNullOrWhiteSpace(GameRegistry.Instance.BaseUrl)
            ? GameRegistry.Instance.BaseUrl
            : GameRegistry.Instance.ServerURL;
        return UrlResolver.Resolve(rawUrl, baseUrl);
    }

    private void EmitProgress(float progress, string stage)
    {
        var clamped = Mathf.Clamp01(progress);

        try
        {
            OnProgress?.Invoke(clamped);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ContentLoader] OnProgress subscriber exception: {ex}");
        }

        if (!verboseProgressLogs)
        {
            return;
        }

        if (Mathf.Abs(clamped - lastProgressLog) >= 0.1f || clamped >= 1f)
        {
            lastProgressLog = clamped;
            Debug.Log($"[ContentLoader] Progress ({stage}): {clamped:P0}");
        }
    }

    private void SafeInvokeLoadFailed(string error)
    {
        try
        {
            OnLoadFailed?.Invoke(error);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ContentLoader] OnLoadFailed subscriber exception: {ex}");
        }
    }

    private void SafeInvokeLoadComplete()
    {
        try
        {
            OnLoadComplete?.Invoke();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ContentLoader] OnLoadComplete subscriber exception: {ex}");
        }
    }
}
