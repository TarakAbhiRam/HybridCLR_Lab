using UnityEngine;


/// Contract that all hot-updatable games must implement.
/// Think of this as the "cartridge slot specification" - 
/// all game cartridges must have these methods to plug into the system.

public interface IGame
{
    
    /// <summary>
    /// Called once when game is first loaded - pass any UI references here
    /// </summary>
    
    void Initialize();
    
    
    /// Called when player starts/restarts this game
    
    void StartGame();
    
    
    /// Called every frame while game is active
    
    void UpdateGame();
    
    
    /// Called when switching to another game or quitting
    
    void EndGame();
    
    
    /// Display name shown in game selection menu
    
    string GetGameName();
    
    
    /// Is the game currently running?
    
    bool IsGameActive();
}