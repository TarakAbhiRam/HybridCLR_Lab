// File: Assets/Scripts/Main/GameShell.cs

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Reflection;
using System;

/// <summary>
/// Loads tictac.dll and starts the TicTacToe game
/// </summary> 
public class GameShell : MonoBehaviour
{ 
    [Header("UI References")]
    [SerializeField] private Button[] gameButtons = new Button[9];
    [SerializeField] private Button restartButton;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private GameObject ball;

    [Header("Update System")]
    [SerializeField] private DownloadManager downloadManager;
    [SerializeField] private GameObject updateDialog;
    [SerializeField] private TextMeshProUGUI updateMessageText;
    [SerializeField] private Button downloadButton;
    [SerializeField] private Button laterButton;
    
    [Header("Debug")]
    [SerializeField] private TextMeshProUGUI debugText;
    
    private IGame currentGame;
    private ITicTacToeGame tictactoeGame;

    /// <summary>
    /// PREVENT STRIPPING: References types used in DLLs so Unity preserves them.
    /// </summary>
    private void PreventCodeStripping()
    {
        var pm = new PhysicMaterial();
        var sc = new SphereCollider();
    }

    void Start()
    {
        // Ensure stripping prevention is "used"
        if (UnityEngine.Random.value > 1f) PreventCodeStripping();

        if (updateDialog != null) updateDialog.SetActive(false);
        if (downloadButton != null) downloadButton.onClick.AddListener(OnDownloadClicked);
        if (laterButton != null) laterButton.onClick.AddListener(() => updateDialog.SetActive(false));

        if (downloadManager == null) downloadManager = FindObjectOfType<DownloadManager>();
        if (downloadManager != null)
        {
            downloadManager.OnUpdateCheckComplete += HandleUpdateCheck;
            downloadManager.OnDownloadComplete += HandleDownloadComplete;
            downloadManager.OnDownloadStarted += HandleDownloadStarted;
            downloadManager.OnDownloadProgress += HandleDownloadProgress;
        }

        Application.logMessageReceived += HandleGlobalException;

        LoadAndStartGame();
    }

    void OnDestroy()
    {
        Application.logMessageReceived -= HandleGlobalException;
    }

    void Update()
    {
        if (currentGame != null && currentGame.IsGameActive())
        {
            currentGame.UpdateGame();
        }
    }

    private bool hasCrashed = false;
    void HandleGlobalException(string logString, string stackTrace, LogType type)
    {
        if (type == LogType.Exception && !hasCrashed)
        {
            hasCrashed = true;
            HandleGameCrash(logString);
        }
    }

    void HandleGameCrash(string errorMessage)
    {
        Debug.LogError($"[GameShell] 💥 Caught Crash: {errorMessage}");
        UpdateDebug($"💥 CRASH DETECTED: {errorMessage}");
        
        if (currentGame != null) currentGame.EndGame();
        
        statusText.text = "GAME CRASHED";
        foreach (var btn in gameButtons) btn.interactable = false;
        restartButton.interactable = false;

        UpdateDebug("Checking for fixes...");
        if (downloadManager != null)
        {
            downloadManager.CheckForUpdates();
        }
    }

    // ==================== UPDATE SYSTEM ====================

    private string currentDownloadURL;

    void HandleUpdateCheck(bool hasUpdate, string url, string changelog)
    {
        if (hasUpdate)
        {
            currentDownloadURL = url;
            
            UpdateDebug("Update found! Auto-downloading...");
            
            if (updateDialog != null)
            {
                updateDialog.SetActive(true);
                if (updateMessageText != null) 
                    updateMessageText.text = $"<b>Fix Found!</b>\n\nAuto-installing update:\n{changelog}";
                
                if (downloadButton != null) downloadButton.gameObject.SetActive(false);
                if (laterButton != null) laterButton.gameObject.SetActive(false);
            }

            downloadManager.DownloadUpdate(currentDownloadURL);
        }
        else
        {
            UpdateDebug("No updates available yet.");
            if (hasCrashed && statusText != null) statusText.text = "Crashed. No update found.";
        }
    }

    void ShowUpdateDialog(string changelog)
    {
        if (updateDialog != null)
        {
            updateMessageText.text = $"<b>Update Available!</b>\n\nFixes:\n{changelog}";
            updateDialog.SetActive(true);
            if (downloadButton != null) downloadButton.gameObject.SetActive(true);
            if (laterButton != null) laterButton.gameObject.SetActive(true);
        }
    }

    void OnDownloadClicked()
    {
        if (downloadManager != null && !string.IsNullOrEmpty(currentDownloadURL))
        {
            updateMessageText.text = "Downloading...";
            downloadButton.interactable = false;
            downloadManager.DownloadUpdate(currentDownloadURL);
        }
    }

    void HandleDownloadComplete(bool success, string message)
    {
        if (success)
        {
            PlayerPrefs.SetInt("UseUpdate", 1);
            PlayerPrefs.Save();
            UpdateDebug("✅ Download successful! Restarting...");
            Invoke(nameof(ReloadDLL), 1.0f);
        }
        else
        {
            if (updateMessageText != null) updateMessageText.text = $"Failed: {message}";
            UpdateDebug($"❌ Download Failed: {message}");
            if (downloadButton != null) downloadButton.interactable = true;
        }
    }

    void HandleDownloadStarted()
    {
        if (updateMessageText != null) 
            updateMessageText.text = "Initializing Download...";
    }

    void HandleDownloadProgress(float progress)
    {
        string message = $"Downloading... {(progress * 100):F0}%";
        if (updateMessageText != null) updateMessageText.text = message;

        if (Mathf.FloorToInt(progress * 100) % 10 == 0)
        {
            Debug.Log($"[GameShell] 📥 {message}");
        }
    }
    
    void LoadAndStartGame()
    {
        UpdateDebug("Loading tictac DLL...");

        GameLoader.LoadTicTacAssembly();

        if (!GameLoader.IsLoaded())
        {
            UpdateDebug("Failed to load DLL. Check Console.");
            Debug.LogError("DLL not loaded! Make sure to build it first.");
            return;
        }

        AttachBallController();

        List<IGame> availableGames = GameLoader.DiscoverGames();

        if (availableGames.Count == 0)
        {
            UpdateDebug("⚠️ No games found in Loaded DLL");
            return;
        }

        currentGame = availableGames.Find(g => g.GetGameName() == "Tic Tac Toe");
        
        if (currentGame == null)
        {
            UpdateDebug("❌ TicTacToe game not found!");
            return;
        }

        tictactoeGame = currentGame as ITicTacToeGame;
        if (tictactoeGame == null)
        {
            UpdateDebug("❌ Game doesn't implement ITicTacToeGame!");
            return;
        }

        currentGame.Initialize();
        tictactoeGame.SetupUI(gameButtons, restartButton, statusText);
        currentGame.StartGame();

        UpdateDebug($"✅ {currentGame.GetGameName()} loaded!");
    }

    void UpdateDebug(string message)
    {
        Debug.Log($"[GameShell] {message}");
        if (debugText != null) debugText.text = message;
    }

    public void ReloadDLL()
    {
        UpdateDebug("Reloading DLL...");

        hasCrashed = false;
        if (updateDialog != null) updateDialog.SetActive(false);
        if (downloadButton != null) downloadButton.gameObject.SetActive(true);
        if (laterButton != null) laterButton.gameObject.SetActive(true);

        if (currentGame != null)
        {
            currentGame.EndGame();
            currentGame = null;
        }
        GameLoader.ReloadTicTacAssembly();
        LoadAndStartGame();
    }

    void AttachBallController()
    {
        if (ball == null)
        {
            ball = GameObject.Find("BallController");
            if (ball == null) ball = GameObject.Find("Ball");
        }

        if (ball == null)
        {
            Debug.LogWarning("[GameShell] ⚠️ No 'BallController' found! Creating temporary Sphere.");
            ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "BallController";
            ball.transform.position = new Vector3(548, 624, -424.5f); 
        }

        Assembly hotAssembly = GameLoader.GetHotUpdateAssembly();
        if (hotAssembly == null) return;

        Type ballType = hotAssembly.GetType("BallController");
        
        if (ballType != null)
        {
            if (ball.GetComponent(ballType) == null)
            {
                ball.AddComponent(ballType);
                Debug.Log($"[GameShell] ✅ {ballType.Name} attached to {ball.name}");
            }
        }
        else
        {
            Debug.LogError($"[GameShell] ❌ Type 'BallController' not found in DLL.");
        }
    }
}

/// <summary>
/// Special interface for TicTacToe to receive UI references
/// This stays in Main assembly
/// </summary>
public interface ITicTacToeGame
{
    void SetupUI(Button[] buttons, Button restartButton, TextMeshProUGUI statusText);
}