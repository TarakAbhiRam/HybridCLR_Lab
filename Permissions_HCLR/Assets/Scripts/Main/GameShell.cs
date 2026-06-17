using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameShell : MonoBehaviour
{
    [SerializeField] private Button testCameraButton;
    [SerializeField] private Button checkUpdateButton;
    [SerializeField] private RawImage cameraDisplay;
    [SerializeField] private TextMeshProUGUI versionLabel;
    [SerializeField] private DownloadManager downloadManager;
    [SerializeField] private GameObject updatePanel;
    [SerializeField] private TextMeshProUGUI updateStatusText;

    private IPermissionGame currentGame;
    private bool hasCrashed = false;

    private void Start()
    {
        Debug.Log("[GameShell] Start() called");
        ScreenLogger.Instance.LogGreen("Shell ready");
        ScreenLogger.Instance.LogYellow("Registering exception handler...");

        Application.logMessageReceived += HandleGlobalException;

        updatePanel.SetActive(false);

        downloadManager.OnUpdateCheckComplete += HandleUpdateCheck;
        downloadManager.OnDownloadComplete += HandleDownloadComplete;
        downloadManager.OnDownloadStarted += HandleDownloadStarted;
        downloadManager.OnDownloadProgress += HandleDownloadProgress;

        checkUpdateButton.onClick.AddListener(() => downloadManager.CheckForUpdates());

        ScreenLogger.Instance.LogYellow("Loading AOT metadata...");
        AOTMetadataLoader.LoadMetadata();

        ScreenLogger.Instance.LogYellow("Loading base DLL...");
        LoadAndStartGame();
    }

    private void LoadAndStartGame()
    {
        Debug.Log("[GameShell] LoadAndStartGame() called");
        string path = DLLCache.GetActiveDLLPath("camera_v1.dll.bytes", "camera_v2.dll.bytes");
        Debug.Log($"[GameShell] DLL path resolved: {path}");
        ScreenLogger.Instance.LogYellow($"DLL path resolved: {path}");

        GameLoader.LoadAssembly(path);

        if (!GameLoader.IsLoaded())
        {
            ScreenLogger.Instance.LogRed("DLL load failed. Aborting.");
            return;
        }

        List<IPermissionGame> games = GameLoader.DiscoverGames();

        if (games.Count == 0)
        {
            ScreenLogger.Instance.LogRed("No games found in assembly");
            return;
        }

        currentGame = games[0];
        ScreenLogger.Instance.LogGreen($"Game found: {currentGame.GetGameName()} {currentGame.GetVersion()}");

        versionLabel.text = $"{currentGame.GetGameName()} — {currentGame.GetVersion()}";

        currentGame.Initialize();
        currentGame.StartGame();
        ScreenLogger.Instance.LogGreen("Game started");
    }

    private void HandleGlobalException(string log, string stack, LogType type)
    {
        if (type == LogType.Exception && !hasCrashed)
        {
            hasCrashed = true;
            Debug.Log($"[GameShell] CRASH DETECTED: {log}\n{stack}");
            ScreenLogger.Instance.LogRed($"CRASH DETECTED: {log}");

            if (currentGame != null)
                currentGame.EndGame();

            updatePanel.SetActive(true);
            updateStatusText.text = "Crash detected. Checking for updates...";

        }
    }

    private void HandleUpdateCheck(bool hasUpdate, string url, string changelog)
    {
        Debug.Log($"[GameShell] HandleUpdateCheck: hasUpdate={hasUpdate}, url={url}");
        if (hasUpdate)
        {
            ScreenLogger.Instance.LogGreen($"Update available: {changelog}");
            updateStatusText.text = "Update found! Downloading...";
            downloadManager.DownloadUpdate(url);
        }
        else
        {
            ScreenLogger.Instance.LogRed("No update available");
            updateStatusText.text = "No update found";
        }
    }

    private void HandleDownloadStarted()
    {
        Debug.Log("[GameShell] Download started");
        updateStatusText.text = "Download started...";
    }

    private void HandleDownloadProgress(float p)
    {
        updateStatusText.text = $"Downloading... {p * 100:F0}%";
    }

    private void HandleDownloadComplete(bool success, string msg)
    {
        Debug.Log($"[GameShell] HandleDownloadComplete: success={success}, msg={msg}");
        if (success)
        {
            ScreenLogger.Instance.LogGreen("Download complete. Reloading in 1 second...");
            updateStatusText.text = "Download complete. Reloading...";
            Invoke(nameof(ReloadDLL), 1f);
        }
        else
        {
            ScreenLogger.Instance.LogRed($"Download failed: {msg}");
            updateStatusText.text = $"Failed: {msg}";
        }
    }

    private void ReloadDLL()
    {
        Debug.Log("[GameShell] ReloadDLL() called");
        ScreenLogger.Instance.LogYellow("Reloading DLL...");
        hasCrashed = false;
        updatePanel.SetActive(false);

        currentGame?.EndGame();
        currentGame = null;

        GameLoader.ReloadAssembly(DLLCache.GetActiveDLLPath("camera_v1.dll.bytes", "camera_v2.dll.bytes"));
        LoadAndStartGame();
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= HandleGlobalException;
    }
}
