using System.IO;
using UnityEditor;
using UnityEngine;

public static class HybridCLRMenu
{
    private const string MenuPath = "Tools/HybridCLR/Copy HotUpdate DLL To StreamingAssets";

    [MenuItem(MenuPath)]
    public static void CopyHotUpdateDllToStreamingAssets()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string sourcePath = FindSourceDll(projectRoot);

        if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
        {
            sourcePath = EditorUtility.OpenFilePanel("Select HotUpdate.dll", projectRoot, "dll");
            if (string.IsNullOrEmpty(sourcePath))
            {
                Debug.LogWarning("Copy canceled. HotUpdate.dll was not selected.");
                return;
            }
        }

        string streamingAssetsDir = Path.Combine(Application.dataPath, "StreamingAssets");
        Directory.CreateDirectory(streamingAssetsDir);

        string destinationPath = Path.Combine(streamingAssetsDir, "HotUpdate.dll.bytes");
        File.Copy(sourcePath, destinationPath, true);

        AssetDatabase.Refresh();
        Debug.Log($"Copied HotUpdate DLL to: {destinationPath}");
    }

    private static string FindSourceDll(string projectRoot)
    {
        string buildTargetName = EditorUserBuildSettings.activeBuildTarget.ToString();

        string[] candidates =
        {
            Path.Combine(projectRoot, "HybridCLRData", "HotUpdateDlls", buildTargetName, "HotUpdate.dll"),
            Path.Combine(projectRoot, "HybridCLRData", "HotUpdateDlls", "HotUpdate.dll"),
            Path.Combine(projectRoot, "Library", "ScriptAssemblies", "HotUpdate.dll")
        };

        foreach (string candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        string hybridClrDataDir = Path.Combine(projectRoot, "HybridCLRData");
        if (Directory.Exists(hybridClrDataDir))
        {
            string[] matches = Directory.GetFiles(hybridClrDataDir, "HotUpdate.dll", SearchOption.AllDirectories);
            if (matches.Length > 0)
            {
                return matches[0];
            }
        }

        return null;
    }
}
