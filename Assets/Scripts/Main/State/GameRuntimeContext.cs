using System.Reflection;
using UnityEngine;

public class GameRuntimeContext
{
    public GameObject GameRoot { get; set; }
    public Assembly GameAssembly { get; set; }
    public AssetBundle GameBundle { get; set; }
    public GameManifest GameManifest { get; set; }
    public string GameId { get; set; }
    public string GameVersion { get; set; }
}
