#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class CopyHotUpdateDlls
{
    private const string SourceFolder = "HybridCLRData/HotUpdateDlls/StandaloneOSX";

    [MenuItem("HybridCLR/Copy Test 1 DLLs To StreamingAssets")]
    public static void CopyDlls()
    {
        CopySingleDll("SharedLib");
        CopySingleDll("GameLogic");
        AssetDatabase.Refresh();
        Debug.Log("[CopyHotUpdateDlls] Copy complete.");
    }

    private static void CopySingleDll(string assemblyName)
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string sourcePath = Path.Combine(projectRoot, SourceFolder, assemblyName + ".dll");
        string destinationFolder = Path.Combine(Application.dataPath, "StreamingAssets");
        string destinationPath = Path.Combine(destinationFolder, assemblyName + ".dll.bytes");

        if (!File.Exists(sourcePath))
        {
            Debug.LogError($"[CopyHotUpdateDlls] Missing source DLL: {sourcePath}");
            return;
        }

        if (!Directory.Exists(destinationFolder))
        {
            Directory.CreateDirectory(destinationFolder);
        }

        File.Copy(sourcePath, destinationPath, true);
        Debug.Log($"[CopyHotUpdateDlls] Copied {assemblyName}.dll to {destinationPath}");
    }
}
#endif