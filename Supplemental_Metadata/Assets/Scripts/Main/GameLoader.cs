using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using HybridCLR;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class GameLoader : MonoBehaviour
{
    [SerializeField] private Text debugText;
    [SerializeField] private DownloadManager downloadManager;
    [SerializeField] private Button downloadButton;

    private bool isInitialized;

    void Awake()
    {
        AutoWireMissingReferences();
    }

    void Start()
    {
        if (isInitialized) return;
        isInitialized = true;

        EnsureEventSystem();
        if (debugText != null)
            debugText.text = "";

        LogInfo("App started.");

        if (downloadManager != null)
        {
            downloadManager.OnDownloadComplete += OnDownloadComplete;
            downloadManager.OnDownloadProgress += p => LogInfo("Downloading: " + (p * 100).ToString("F0") + "%");
        }
        else
        {
            LogWarn("DownloadManager is not assigned.");
        }

        if (downloadButton != null)
        {
            downloadButton.onClick.RemoveListener(OnDownloadClicked);
            downloadButton.onClick.AddListener(OnDownloadClicked);
        }
        else
        {
            LogWarn("Download button is not assigned.");
        }

        LoadAndRun();
    }

    void OnDestroy()
    {
        if (downloadButton != null)
            downloadButton.onClick.RemoveListener(OnDownloadClicked);

        if (downloadManager != null)
            downloadManager.OnDownloadComplete -= OnDownloadComplete;
    }

    void LoadAndRun()
    {
        try
        {
            string hotUpdatePath = DLLCache.GetCachedDLLPath("HotUpdate_v2.dll.bytes");
            byte[] bytes;

            if (hotUpdatePath != null)
            {
                string metadataPath = DLLCache.GetCachedDLLPath("mscorlib.dll");
                if (metadataPath == null)
                {
                    LogError("mscorlib.dll not found in cache for v2. Download from server first.");
                    return;
                }

                LogInfo("Loading cached HotUpdate_v2.dll.bytes...");
                byte[] metadata = File.ReadAllBytes(metadataPath);
                RuntimeApi.LoadMetadataForAOTAssembly(metadata, HomologousImageMode.SuperSet);
                LogInfo("Metadata loaded from cache: mscorlib.dll");

                bytes = File.ReadAllBytes(hotUpdatePath);
            }
            
            else
            {
                string v1Path = DLLCache.GetStreamingAssetsDLLPath("HotUpdate.dll.bytes");
                if (v1Path == null)
                {
                    LogError("No DLL found. Need cached v2 or StreamingAssets v1.");
                    return;
                }

                LogInfo("Cached v2 not found. Loading StreamingAssets v1 DLL...");
                bytes = File.ReadAllBytes(v1Path);
            }

            Assembly assembly = Assembly.Load(bytes);
            Type type = assembly.GetType("GenericTest");
            MethodInfo method = type.GetMethod("Run", BindingFlags.Static | BindingFlags.Public);
            string result = (string)method.Invoke(null, null);
            LogSuccess(result);
        }
        catch (Exception e)
        {
            Exception inner = e.InnerException ?? e;
            LogError("CRASH: " + inner.GetType().Name);
            LogError(inner.Message);
            if (inner.StackTrace != null)
            {
                foreach (string line in inner.StackTrace.Split('\n'))
                {
                    string trimmed = line.Trim();
                    if (trimmed.Length > 0)
                        LogError("  " + trimmed);
                }
            }
        }
    }

    void OnDownloadClicked()
    {
        LogInfo("Button clicked.");

        if (downloadManager == null)
        {
            LogError("DownloadManager missing. Cannot start download.");
            return;
        }

        LogInfo("Downloading HotUpdate_v2.dll and mscorlib.dll from server...");
        downloadManager.DownloadLatestDLL();
    }

    void OnDownloadComplete(bool success, string message)
    {
        if (success)
        {
            if (Application.isEditor)
            {
                LogSuccess("Download complete. Reloading in Editor...");
                LoadAndRun();
            }
            else
            {
                LogSuccess("Download complete. Restart app to load v2");
            }
        }
        else
        {
            LogError("Download failed: " + message);
        }
    }

    void LogInfo(string msg)
    {
        Log("INFO", msg);
    }

    void LogSuccess(string msg)
    {
        Log("OK", msg);
    }

    void LogWarn(string msg)
    {
        Log("WARN", msg);
    }

    void LogError(string msg)
    {
        Log("ERR", msg);
    }

    void Log(string level, string msg)
    {
        string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] [" + level + "] " + msg;
        Debug.Log("[GameLoader] " + line);
        if (debugText != null)
            debugText.text += line + "\n";
    }

    private void AutoWireMissingReferences()
    {
        if (downloadManager == null)
        {
            downloadManager = GetComponent<DownloadManager>();
            if (downloadManager == null)
                downloadManager = FindObjectOfType<DownloadManager>();
        }

        if (downloadButton == null)
        {
            GameObject go = GameObject.Find("DownloadV2Button");
            if (go != null)
                downloadButton = go.GetComponent<Button>();

            if (downloadButton == null)
                downloadButton = FindObjectOfType<Button>();
        }

        if (debugText == null)
            debugText = FindObjectOfType<Text>();
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;

        GameObject eventSystemGo = new GameObject("EventSystem");
        eventSystemGo.AddComponent<EventSystem>();
        eventSystemGo.AddComponent<StandaloneInputModule>();
        LogWarn("EventSystem missing. Created one at runtime.");
    }
}
