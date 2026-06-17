using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class CopyHotUpdateDllToStreamingAssets
{
    [MenuItem("Tools/HybridCLR/Copy Files To StreamingAssets")]
    public static void Copy()
    {
        string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
        if (string.IsNullOrEmpty(projectRoot))
        {
            Debug.LogError("[CopyHotUpdateDll] Could not resolve project root.");
            return;
        }

        BuildTarget activeTarget = EditorUserBuildSettings.activeBuildTarget;
        string platform = activeTarget.ToString();

        string[] candidates =
        {
            Path.Combine(projectRoot, "HybridCLRData", "HotUpdateDlls", platform, "HotUpdate.dll"),
            Path.Combine(projectRoot, "HybridCLRData", "HotUpdateDlls", platform, "HotUpdate.dll.bytes"),
            Path.Combine(projectRoot, "HybridCLRData", "HotUpdateDlls", platform, "HotUpdate", "HotUpdate.dll"),
            Path.Combine(projectRoot, "HybridCLRData", "HotUpdateDlls", platform, "HotUpdate", "HotUpdate.dll.bytes"),
            Path.Combine(projectRoot, "Library", "ScriptAssemblies", "HotUpdate.dll")
        };

        string sourcePath = null;
        for (int i = 0; i < candidates.Length; i++)
        {
            if (File.Exists(candidates[i]))
            {
                sourcePath = candidates[i];
                break;
            }
        }

        if (string.IsNullOrEmpty(sourcePath))
        {
            Debug.LogError($"[CopyHotUpdateDll] HotUpdate.dll not found for platform '{platform}'. Build hot update DLLs first.");
            return;
        }

        string streamingAssetsDir = Path.Combine(Application.dataPath, "StreamingAssets");
        string destinationPath = Path.Combine(streamingAssetsDir, "HotUpdate.dll.bytes");
        string metadataSourcePath = Path.Combine(projectRoot, "HybridCLRData", "AssembliesPostIl2CppStrip", platform, "mscorlib.dll");
        string metadataDir = Path.Combine(streamingAssetsDir, "AOTMetadata");
        string metadataDestinationPath = Path.Combine(metadataDir, "mscorlib.dll.bytes");
        string legacyMetadataDir = Path.Combine(streamingAssetsDir, "AOTMeta");

        if (!File.Exists(metadataSourcePath))
        {
            Debug.LogError($"[CopyHotUpdateDll] mscorlib.dll not found for platform '{platform}': {metadataSourcePath}");
            return;
        }

        try
        {
            Directory.CreateDirectory(streamingAssetsDir);
            Directory.CreateDirectory(metadataDir);

            if (Directory.Exists(legacyMetadataDir))
            {
                Directory.Delete(legacyMetadataDir, true);
            }

            File.Copy(sourcePath, destinationPath, true);
            long hotUpdateBytes = new FileInfo(destinationPath).Length;
            Debug.Log($"[CopyHotUpdateDll] Copied HotUpdate DLL to '{destinationPath}' ({hotUpdateBytes} bytes).");

            File.Copy(metadataSourcePath, metadataDestinationPath, true);
            long metadataBytes = new FileInfo(metadataDestinationPath).Length;
            Debug.Log($"[CopyHotUpdateDll] Copied mscorlib metadata to '{metadataDestinationPath}' ({metadataBytes} bytes).");

            AssetDatabase.Refresh();
            Debug.Log("[CopyHotUpdateDll] All required files copied successfully.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CopyHotUpdateDll] Copy failed: {ex.Message}");
        }
    }
}
