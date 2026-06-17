// File: Assets/Scripts/TicTac/TicTacToeWrapper.cs
// This gets loaded from tictac.dll dynamically
// Almost identical to your original GameManager!
/// <summary>
/// Wraps your existing TicTacToeGame logic
/// This is basically your GameManager, but loadable from DLL
/// </summary>

using UnityEngine.UI;
using TMPro;
public class TicTacToeWrapper : IGame, ITicTacToeGame
{
    // Your original game logic instance
    private TicTacToeGame game;
    
    // State
    private bool isActive;

    // UI References (received from GameShell, not created)
    private Button[] buttons;
    private Button restartButton;
    private TextMeshProUGUI statusText;

    // ==================== IGame INTERFACE ====================

    public string GetGameName()
    {
        return "Tic Tac Toe";
    }

    public bool IsGameActive()
    {
        return isActive;
    }

    public void Initialize()
    {
        // Create game logic instance
        game = new TicTacToeGame();
    }

    public void StartGame()
    {
        isActive = true;
        
        // Setup button listeners (just like your original GameManager.Start())
        InitBoard();
        restartButton.onClick.AddListener(RestartGame);
        UpdateStatus();
    }

    public void UpdateGame()
    {
        // No per-frame updates needed for turn-based game
    }

    public void EndGame()
    {
        isActive = false;
    }

    // ==================== ITicTacToeGame INTERFACE ====================

    public void SetupUI(Button[] gameButtons, Button restart, TextMeshProUGUI status)
    {
        this.buttons = gameButtons;
        this.restartButton = restart;
        this.statusText = status;
    }

    // ==================== YOUR ORIGINAL GAMEMANAGER LOGIC ====================
    // This is EXACTLY your GameManager.cs code, just renamed methods

    void InitBoard()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
           
            buttons[i].onClick.RemoveAllListeners();
            
            buttons[i].onClick.AddListener(() => OnCellClicked(index));
            buttons[i].GetComponentInChildren<TextMeshProUGUI>().text = "";
            buttons[i].interactable = true;
        }
    }

    void OnCellClicked(int index)
    {
        // Player X
        if (!game.MakeMove(index))
            return;

        buttons[index].GetComponentInChildren<TextMeshProUGUI>().text = "p";

        if (HandleResult())
            return;
       
        game.SwitchPlayer();

        // AI O
        int aiIndex = game.MakeAIMove();
        if (aiIndex >= 0)
        {
            buttons[aiIndex].GetComponentInChildren<TextMeshProUGUI>().text = "AI";
        }
        
        if (HandleResult())
            return;

        game.SwitchPlayer();
        UpdateStatus();
    }

    bool HandleResult()
    {
        GameResult result = game.Evaluate();

        if (result == GameResult.Win)
        {
            statusText.text = game.CurrentPlayer == 1
                ? "Player X Wins"
                : "AI Wins";
            DisableBoard();
            return true;
        }

        if (result == GameResult.Draw)
        {
            statusText.text = "Draw";
            DisableBoard();
            return true;
        }

        return false;
    }

    void UpdateStatus()
    {
        statusText.text = "Player X Turn";
    }

    void DisableBoard()
    {
        foreach (var b in buttons)
            b.interactable = false;
    }

    void RestartGame()
    {
        // 1. Freeze the ball (Visual feedback of crash)
        //BallController.FreezeAll();

        // 2. INTENTIONAL BUG to trigger crash reporter
        throw new System.Exception("❌ CRITICAL BUG: Restart functionality broken in v1! Please download latest update.");
    }
}