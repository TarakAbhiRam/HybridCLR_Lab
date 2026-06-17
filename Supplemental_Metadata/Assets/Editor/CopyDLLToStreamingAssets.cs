using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class CopyDLLToStreamingAssets
{
    [MenuItem("HybridCLR/Copy DLL to StreamingAssets")]
    public static void CopyDLL()
    {
        // Get the active build target (e.g., StandaloneOSX, Android, iOS)
        BuildTarget activeTarget = EditorUserBuildSettings.activeBuildTarget;
        string platform = activeTarget.ToString();

        // Construct the source and destination paths
        string sourcePath = Path.Combine(Application.dataPath, "../HybridCLRData/HotUpdateDlls", platform, "HotUpdate.dll");
        string destFolder = Path.Combine(Application.dataPath, "StreamingAssets");
        string destPath = Path.Combine(destFolder, "HotUpdate.dll.bytes");
        string strippedAotFolder = Path.Combine(Application.dataPath, "../HybridCLRData/AssembliesPostIl2CppStrip", platform);
        string destAotFolder = Path.Combine(destFolder, "AOTMeta");

        // Normalize paths for better error messages/logging
        sourcePath = Path.GetFullPath(sourcePath);
        
        try
        {
            // Ensure StreamingAssets directory exists
            if (!Directory.Exists(destFolder))
            {
                Directory.CreateDirectory(destFolder);
            }

            if (File.Exists(sourcePath))
            {
                File.Copy(sourcePath, destPath, true);
                Debug.Log($"[Success] Copied HotUpdate.dll from {sourcePath} to {destPath}");
            }
            else
            {
                Debug.LogError($"[Failed] Could not find HotUpdate.dll at source path: {sourcePath}");
            }

            if (!Directory.Exists(destAotFolder))
            {
                Directory.CreateDirectory(destAotFolder);
            }

            foreach (string assemblyName in AOTGenericReferences.PatchedAOTAssemblyList)
            {
                string srcAotDll = Path.Combine(strippedAotFolder, assemblyName);
                string dstAotBytes = Path.Combine(destAotFolder, assemblyName + ".bytes");
                if (File.Exists(srcAotDll))
                {
                    File.Copy(srcAotDll, dstAotBytes, true);
                    Debug.Log($"[Success] Copied AOT metadata source {srcAotDll} to {dstAotBytes}");
                }
                else
                {
                    Debug.LogError($"[Failed] Missing stripped AOT DLL: {srcAotDll}");
                }
            }

            AssetDatabase.Refresh();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Failed] Exception occurred while copying DLL: {ex.Message}");
        }
    }
}
