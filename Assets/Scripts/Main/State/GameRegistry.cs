using System;
using UnityEngine;

public class GameRegistry : MonoBehaviour
{
    private static GameRegistry instance;
    private static ManifestData currentManifest;
    private static GameManifest selectedGame;
    private static string serverURL = "http://localhost:8000";
    private static string baseUrl = string.Empty;

    public static GameRegistry Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<GameRegistry>();
                if (instance == null)
                {
                    var go = new GameObject("GameRegistry");
                    instance = go.AddComponent<GameRegistry>();
                }
            }

            return instance;
        }
    }

    public ManifestData CurrentManifest
    {
        get => currentManifest;
        set => currentManifest = value;
    }

    public GameManifest SelectedGame
    {
        get => selectedGame;
        set => selectedGame = value;
    }

    public string ServerURL
    {
        get => serverURL;
        set => serverURL = string.IsNullOrWhiteSpace(value) ? "http://localhost:8000" : value;
    }

    public string BaseUrl
    {
        get => baseUrl;
        set => baseUrl = value ?? string.Empty;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            // Keep scene-local systems (MenuBuilder/ManifestLoader) alive on this GameObject.
            // Only this duplicate registry component is removed.
            Destroy(this);
            return;
        }

        instance = this;
    }

    public GameManifest GetGameById(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || CurrentManifest == null || CurrentManifest.games == null)
        {
            return null;
        }

        foreach (var game in CurrentManifest.games)
        {
            if (string.Equals(game.id, id, StringComparison.OrdinalIgnoreCase))
            {
                return game;
            }
        }

        return null;
    }
}
