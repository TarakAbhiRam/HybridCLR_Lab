using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using HybridCLR;


public static class AOTMetadataLoader
{
    /// <summary>
    /// Load supplementary metadata for AOT assemblies so HybridCLR's interpreter
    /// can call generic methods (like FindObjectOfType<T>) that were stripped by IL2CPP.
    /// Must be called BEFORE loading any hot update DLLs.
    /// </summary>
    public static void LoadMetadata()
    {
        // These are the AOT assemblies that contain generic methods used by hot update code.
        // Add more if you get MissingMethodException for methods in other assemblies.
        List<string> aotAssemblies = new List<string>
        {
            "UnityEngine.CoreModule.dll",   // FindObjectOfType<T>, Instantiate<T>, GetComponent<T>, etc.
            "UnityEngine.UIModule.dll",      // UI-related generics
            "mscorlib.dll",                  // System generics (List<T>, Dictionary, etc.)
            "System.Core.dll",              // LINQ, etc.
        };

        string basePath = Application.streamingAssetsPath;

        foreach (string aotDll in aotAssemblies)
        {
            string path = Path.Combine(basePath, "AOTDlls", aotDll);

            if (!File.Exists(path))
            {
                Debug.LogWarning($"[AOTMetadata] Skipped (not found): {aotDll} at {path}");
                continue;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                LoadImageErrorCode err = RuntimeApi.LoadMetadataForAOTAssembly(bytes, HomologousImageMode.SuperSet);

                if (err == LoadImageErrorCode.OK)
                {
                    Debug.Log($"[AOTMetadata] Loaded supplementary metadata: {aotDll}");
                }
                else
                {
                    Debug.LogWarning($"[AOTMetadata] Failed to load {aotDll}: {err}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[AOTMetadata] Exception loading {aotDll}: {e.Message}");
            }
        }
    }
}
