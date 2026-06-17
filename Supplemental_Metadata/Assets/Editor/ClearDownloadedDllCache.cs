using System.IO;
using UnityEditor;
using UnityEngine;

public static class ClearDownloadedDllCache
{
    private const string CacheFolderName = "DownloadedDLLs";

    [MenuItem("HybridCLR/Clear Downloaded DLL Cache")]
    public static void ClearCache()
    {
        string cacheRoot = Path.Combine(Application.persistentDataPath, CacheFolderName);
        string filePath = Path.Combine(cacheRoot, "HotUpdate_v2.dll.bytes");

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
            Debug.Log("[CacheClear] Deleted: " + filePath);
        }
        else
        {
            Debug.Log("[CacheClear] File not found: " + filePath);
        }

        if (Directory.Exists(cacheRoot) && Directory.GetFiles(cacheRoot).Length == 0)
        {
            Directory.Delete(cacheRoot);
            Debug.Log("[CacheClear] Deleted empty folder: " + cacheRoot);
        }

        AssetDatabase.Refresh();
    }
}
