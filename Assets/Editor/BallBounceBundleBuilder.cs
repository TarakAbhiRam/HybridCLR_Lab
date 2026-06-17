using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class GameBundleBuilder
{
    private const string DefaultPlatformFolder = "StandaloneOSX";
    private const string DefaultBundleSuffix = "_content";

    [MenuItem("Tools/AssetBundles/Assign Label To Selected Prefab")]
    public static void AssignLabelToSelectedPrefab()
    {
        var prefabPath = GetSelectedPrefabPath();
        if (string.IsNullOrWhiteSpace(prefabPath))
        {
            EditorUtility.DisplayDialog(
                "AssetBundle Builder",
                "Select a prefab asset in the Project window first.",
                "OK");
            return;
        }

        var bundleName = BuildBundleNameFromPrefabPath(prefabPath);
        EnsureBundleLabel(prefabPath, bundleName);
        AssetDatabase.SaveAssets();

        Debug.Log("[GameBundleBuilder] Bundle label set. prefab='" + prefabPath + "', bundle='" + bundleName + "'.");
        EditorUtility.DisplayDialog("AssetBundle Builder", "Assigned bundle label: " + bundleName, "OK");
    }

    [MenuItem("Tools/AssetBundles/Build Selected Prefab Bundle")]
    public static void BuildSelectedPrefabBundle()
    {
        var prefabPath = GetSelectedPrefabPath();
        if (string.IsNullOrWhiteSpace(prefabPath))
        {
            EditorUtility.DisplayDialog(
                "AssetBundle Builder",
                "Select a prefab asset in the Project window first.",
                "OK");
            return;
        }

        var fileName = Path.GetFileNameWithoutExtension(prefabPath);
        var bundleName = BuildBundleNameFromPrefabPath(prefabPath);
        var outputDir = GetOutputDirectoryForPrefab(prefabPath);

        // Special case: BallBounceRoot uses fixed naming and location
        if (string.Equals(fileName, "BallBounceRoot", StringComparison.Ordinal))
        {
            bundleName = "ballbounce_content";
            outputDir = GetAbsoluteOutputDirectoryFromRelative("Server/games/BallBounce/bundles/" + DefaultPlatformFolder);
        }

        EnsureBundleLabel(prefabPath, bundleName);
        Directory.CreateDirectory(outputDir);

        var build = new AssetBundleBuild
        {
            assetBundleName = bundleName,
            assetNames = new[] { prefabPath }
        };

        var manifest = BuildPipeline.BuildAssetBundles(
            outputDir,
            new[] { build },
            BuildAssetBundleOptions.None,
            BuildTarget.StandaloneOSX);

        if (manifest == null)
        {
            EditorUtility.DisplayDialog("AssetBundle Builder", "AssetBundle build failed. Check Console.", "OK");
            return;
        }

        AssetDatabase.Refresh();

        var bundlePath = Path.Combine(outputDir, bundleName);
        Debug.Log("[GameBundleBuilder] Bundle build succeeded.");
        Debug.Log("[GameBundleBuilder] Prefab: " + prefabPath);
        Debug.Log("[GameBundleBuilder] Bundle: " + bundleName);
        Debug.Log("[GameBundleBuilder] Output: " + bundlePath);

        EditorUtility.DisplayDialog(
            "AssetBundle Builder",
            "Bundle created at:\n" + bundlePath,
            "OK");
    }

    [MenuItem("Tools/BallBounce/Build Bundle")]
    public static void BuildBallBounceBundleShortcut()
    {
        var prefabPath = FindPrefabPathByExactName("BallBounceRoot");
        if (prefabPath == null)
        {
            EditorUtility.DisplayDialog(
                "BallBounce Build",
                "Could not find a prefab named BallBounceRoot. Create it first in the Project window.",
                "OK");
            return;
        }

        BuildBundleForPrefab(prefabPath, "ballbounce_content", "Server/games/BallBounce/bundles/" + DefaultPlatformFolder, "BallBounce Build");
    }

    [MenuItem("Tools/Clicker/Build Bundle")]
    public static void BuildClickerBundleShortcut()
    {
        var prefabPath = FindPrefabPathByExactName("ClickerRoot");
        if (prefabPath == null)
        {
            EditorUtility.DisplayDialog(
                "Clicker Build",
                "Could not find a prefab named ClickerRoot. Create it first in the Project window.",
                "OK");
            return;
        }

        BuildBundleForPrefab(prefabPath, "clicker_content", "Server/games/Clicker/bundles/" + DefaultPlatformFolder, "Clicker Build");
    }

    private static void BuildBundleForPrefab(string prefabPath, string bundleName, string relativeOutputDirectory, string dialogTitle)
    {
        if (string.IsNullOrWhiteSpace(prefabPath))
        {
            return;
        }

        EnsureBundleLabel(prefabPath, bundleName);

        var outputDir = GetAbsoluteOutputDirectoryFromRelative(relativeOutputDirectory);
        Directory.CreateDirectory(outputDir);

        var build = new AssetBundleBuild
        {
            assetBundleName = bundleName,
            assetNames = new[] { prefabPath }
        };

        var manifest = BuildPipeline.BuildAssetBundles(
            outputDir,
            new[] { build },
            BuildAssetBundleOptions.None,
            BuildTarget.StandaloneOSX);

        if (manifest == null)
        {
            EditorUtility.DisplayDialog(dialogTitle, "AssetBundle build failed. Check Console.", "OK");
            return;
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog(dialogTitle, "Bundle created at:\n" + Path.Combine(outputDir, bundleName), "OK");
    }

    private static string GetSelectedPrefabPath()
    {
        var selected = Selection.activeObject;
        if (selected == null)
        {
            return null;
        }

        var path = AssetDatabase.GetAssetPath(selected);
        if (string.IsNullOrWhiteSpace(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return path;
    }

    private static string FindPrefabPathByExactName(string prefabName)
    {
        var guids = AssetDatabase.FindAssets("t:Prefab " + prefabName);
        if (guids == null || guids.Length == 0)
        {
            return null;
        }

        for (var i = 0; i < guids.Length; i++)
        {
            var path = AssetDatabase.GUIDToAssetPath(guids[i]);
            var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
            if (string.Equals(fileNameWithoutExtension, prefabName, StringComparison.Ordinal))
            {
                return path;
            }
        }

        return null;
    }

    private static string BuildBundleNameFromPrefabPath(string prefabPath)
    {
        var fileName = Path.GetFileNameWithoutExtension(prefabPath);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return "game" + DefaultBundleSuffix;
        }

        if (fileName.EndsWith("Root", StringComparison.OrdinalIgnoreCase))
        {
            fileName = fileName.Substring(0, fileName.Length - 4);
        }

        fileName = ToSnakeLower(fileName);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            fileName = "game";
        }

        return fileName + DefaultBundleSuffix;
    }

    private static string GetOutputDirectoryForPrefab(string prefabPath)
    {
        var normalized = prefabPath.Replace('\\', '/');
        var gamesMarker = "/Scripts/Games/";
        var markerIndex = normalized.IndexOf(gamesMarker, StringComparison.Ordinal);
        if (markerIndex < 0)
        {
            return GetAbsoluteOutputDirectoryFromRelative("Server/games/Common/bundles/" + DefaultPlatformFolder);
        }

        var afterMarker = normalized.Substring(markerIndex + gamesMarker.Length);
        var parts = afterMarker.Split('/');
        var gameName = parts.Length > 0 ? parts[0] : "Common";
        if (string.IsNullOrWhiteSpace(gameName))
        {
            gameName = "Common";
        }

        return GetAbsoluteOutputDirectoryFromRelative("Server/games/" + gameName + "/bundles/" + DefaultPlatformFolder);
    }

    private static string GetAbsoluteOutputDirectoryFromRelative(string relativeOutputDirectory)
    {
        var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
        if (string.IsNullOrWhiteSpace(projectRoot))
        {
            throw new InvalidOperationException("Could not resolve Unity project root from Application.dataPath.");
        }

        return Path.Combine(projectRoot, relativeOutputDirectory);
    }

    private static void EnsureBundleLabel(string prefabPath, string bundleName)
    {
        var importer = AssetImporter.GetAtPath(prefabPath);
        if (importer == null)
        {
            throw new InvalidOperationException("Could not resolve AssetImporter for prefab: " + prefabPath);
        }

        importer.assetBundleName = bundleName;
        importer.SaveAndReimport();
    }

    private static string ToSnakeLower(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(value.Length + 8);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (char.IsLetterOrDigit(c))
            {
                if (char.IsUpper(c) && i > 0)
                {
                    var prev = value[i - 1];
                    if (char.IsLower(prev) || char.IsDigit(prev))
                    {
                        sb.Append('_');
                    }
                }

                sb.Append(char.ToLowerInvariant(c));
            }
            else if (sb.Length > 0 && sb[sb.Length - 1] != '_')
            {
                sb.Append('_');
            }
        }

        return sb.ToString().Trim('_');
    }
}
