using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildAndCopyAssetBundle
{
    private const string BuildOutputFolder = "AssetBundles";
    private const string BundleName = "hotupdate";
    private const string HotUpdateDllName = "HotUpdate.dll";
    private const string HotUpdateBytesName = "HotUpdate.dll.bytes";

    [MenuItem("Tools/Build and Copy AssetBundle")]
    public static void BuildAndCopy()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string outputPath = Path.Combine(projectRoot, BuildOutputFolder);
        string bundleAssetsPath = Path.Combine(Application.dataPath, "BundleAssets");
        string streamingAssetsPath = Path.Combine(Application.dataPath, "StreamingAssets");
        string sourceDllPath = Path.Combine(projectRoot, "HybridCLRData", "HotUpdateDlls", "StandaloneOSX", HotUpdateDllName);
        string bytesBundleAssetPath = Path.Combine(bundleAssetsPath, HotUpdateBytesName);

        if (!Directory.Exists(outputPath))
        {
            Directory.CreateDirectory(outputPath);
        }

        if (!Directory.Exists(streamingAssetsPath))
        {
            Directory.CreateDirectory(streamingAssetsPath);
        }

        if (!Directory.Exists(bundleAssetsPath))
        {
            Directory.CreateDirectory(bundleAssetsPath);
        }

        if (!File.Exists(sourceDllPath))
        {
            Debug.LogError($"Source DLL not found: {sourceDllPath}. Compile scripts first so HotUpdate.dll is generated.");
            return;
        }

        File.Copy(sourceDllPath, bytesBundleAssetPath, true);

        if (File.Exists(Path.Combine(outputPath, BundleName)))
        {
            File.Delete(Path.Combine(outputPath, BundleName));
        }

        string streamingBundleAssetPath = "Assets/StreamingAssets/" + BundleName;
        if (File.Exists(Path.Combine(streamingAssetsPath, BundleName)))
        {
            AssetDatabase.DeleteAsset(streamingBundleAssetPath);
        }

        string bytesAssetRelativePath = "Assets/BundleAssets/" + HotUpdateBytesName;
        AssetDatabase.ImportAsset(bytesAssetRelativePath, ImportAssetOptions.ForceSynchronousImport);

        AssetBundleBuild[] builds =
        {
            new AssetBundleBuild
            {
                assetBundleName = BundleName,
                assetNames = new[] { bytesAssetRelativePath, "Assets/BundleAssets/Sphere.prefab" },
                addressableNames = new[] { HotUpdateDllName, "Sphere" }
            }
        };

        AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(
            outputPath,
            builds,
            BuildAssetBundleOptions.ForceRebuildAssetBundle,
            EditorUserBuildSettings.activeBuildTarget);

        if (manifest == null)
        {
            Debug.LogError("BuildAssetBundles returned null manifest.");
            return;
        }

        string sourceBundlePath = Path.Combine(outputPath, BundleName);
        string destinationBundlePath = Path.Combine(streamingAssetsPath, BundleName);

        if (File.Exists(sourceBundlePath))
        {
            File.Copy(sourceBundlePath, destinationBundlePath, true);
            Debug.Log($"Copied AssetBundle: {sourceBundlePath} -> {destinationBundlePath}");
            Debug.Log($"Prepared bundle source DLL bytes: {bytesBundleAssetPath}");
        }
        else
        {
            Debug.LogWarning($"AssetBundle not found: {sourceBundlePath}");
        }

        AssetDatabase.Refresh();
    }

    [MenuItem("Tools/Clear AssetBundle")]
    public static void ClearAssetBundle()
    {
        string streamingBundleAssetPath = "Assets/StreamingAssets/" + BundleName;

        if (File.Exists(Path.Combine(Application.dataPath, "StreamingAssets", BundleName)))
        {
            AssetDatabase.DeleteAsset(streamingBundleAssetPath);
            Debug.Log($"Deleted AssetBundle: {streamingBundleAssetPath}");
        }
        else
        {
            Debug.Log($"No copied AssetBundle to delete at: {streamingBundleAssetPath}");
        }

        AssetDatabase.Refresh();
    }
}
