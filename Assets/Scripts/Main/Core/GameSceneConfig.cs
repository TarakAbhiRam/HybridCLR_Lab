using UnityEngine;

/// <summary>
/// Attach this to any hot-update game's root prefab in the Unity editor.
/// GameShell reads it automatically at game start and restores everything on exit.
/// Game DLLs never need to touch RenderSettings directly.
/// </summary>
public sealed class GameSceneConfig : MonoBehaviour
{
    [Header("Fog")]
    public bool  fogEnabled       = false;
    public Color fogColor         = new Color(0.68f, 0.70f, 0.75f, 1f);
    public FogMode fogMode        = FogMode.Linear;
    public float fogStartDistance = 0f;
    public float fogEndDistance   = 300f;
    public float fogDensity       = 0.01f;
}
