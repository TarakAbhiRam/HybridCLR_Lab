using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GameShell : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI logText;

    private void Start()
    {
        Application.logMessageReceived += OnLogMessageReceived;
        SetStatus("Loading");

        Debug.Log("[GameShell] Starting game shell test.");

        // Guard must be opaque to IL2CPP so the generic instantiations survive stripping.
        // Time.realtimeSinceStartup is always >= 0, so this never runs, but IL2CPP cannot prove that.
        if (Time.realtimeSinceStartup < 0f) AOTGenericReferences.UseGenericTypes();

        GameLoader.Load();
        if (!GameLoader.IsLoaded)
        {
            SetStatus("Fail");
            Debug.LogError("[GameShell] FAIL: HotUpdate assembly failed to load.");
            return;
        }

        SetStatus("Loaded");

        List<IGame> games = GameLoader.DiscoverGames();
        if (games.Count == 0)
        {
            SetStatus("Fail");
            Debug.LogError("[GameShell] FAIL: No IGame implementations discovered.");
            return;
        }

        IGame game = games[0];
        Debug.Log($"[GameShell] PASS: Found game '{game.GetGameName()}'. Running lifecycle.");

        game.Initialize();
        game.StartGame();
        bool updateSucceeded = false;

        try
        {
            game.UpdateGame();
            AppendLog("[PASS] List<Vector3> worked");
            SetStatus("Pass");
            updateSucceeded = true;
        }
        catch (System.Exception ex)
        {
            AppendLog($"[FAIL] {ex.GetType().Name}: {ex.Message}");
            SetStatus("Fail");
        }

        if (updateSucceeded)
        {
            Debug.Log("[GameShell] PASS: Lifecycle executed successfully.");
        }
        else
        {
            Debug.LogError("[GameShell] FAIL: Lifecycle ended with UpdateGame exception.");
        }
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= OnLogMessageReceived;
    }

    private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
    {
        if (condition.StartsWith("[GameLoader] Loading AOT metadata from:", StringComparison.Ordinal) ||
            condition.StartsWith("[GameLoader] Read ", StringComparison.Ordinal) ||
            condition.StartsWith("[GameLoader] Loaded AOT metadata:", StringComparison.Ordinal))
        {
            return;
        }

        AppendLog(condition);
    }

    private void SetStatus(string value)
    {
        if (statusText != null)
        {
            statusText.text = value;
        }
    }

    private void AppendLog(string line)
    {
        if (logText == null)
        {
            return;
        }

        if (string.IsNullOrEmpty(logText.text))
        {
            logText.text = line;
        }
        else
        {
            logText.text += "\n" + line;
        }
    }
}
