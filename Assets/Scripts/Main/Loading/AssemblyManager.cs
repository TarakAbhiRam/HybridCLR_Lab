using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class AssemblyManager
{
    private static readonly Dictionary<string, Assembly> loadedAssemblies =
        new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyDictionary<string, Assembly> LoadedAssemblies => loadedAssemblies;

    /// <summary>
    /// Validates that all depends_on references in the entry list can be resolved
    /// either from already-loaded assemblies or from within the same list.
    /// </summary>
    public static bool ValidateDependencyChain(List<DllManifestEntry> entries)
    {
        if (entries == null || entries.Count == 0)
            return true;

        var available = new HashSet<string>(loadedAssemblies.Keys, StringComparer.OrdinalIgnoreCase);
        foreach (var e in entries)
            available.Add(e.assembly_name);

        foreach (var entry in entries)
        {
            if (string.IsNullOrWhiteSpace(entry.depends_on))
                continue;

            foreach (var dep in entry.depends_on.Split(','))
            {
                var trimmed = dep.Trim();
                if (string.IsNullOrWhiteSpace(trimmed))
                    continue;

                if (!available.Contains(trimmed))
                {
                    Debug.LogError($"[AssemblyManager] Dependency '{trimmed}' required by " +
                                   $"'{entry.assembly_name}' not found in dlls[] or already-loaded assemblies.");
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Loads assemblies in the order provided. Skips any already-loaded by assembly_name.
    /// </summary>
    public static void LoadAssembliesOrdered(List<DllManifestEntry> entries, Dictionary<string, byte[]> bytesMap)
    {
        if (entries == null || bytesMap == null)
            return;

        foreach (var entry in entries)
        {
            if (string.IsNullOrWhiteSpace(entry.assembly_name))
                continue;

            if (loadedAssemblies.ContainsKey(entry.assembly_name))
            {
                Debug.Log($"[AssemblyManager] Reusing {entry.assembly_name} (already loaded).");
                continue;
            }

            if (!bytesMap.TryGetValue(entry.id, out var bytes) || bytes == null || bytes.Length == 0)
            {
                Debug.LogError($"[AssemblyManager] No bytes found for dll id='{entry.id}' " +
                               $"(assembly_name='{entry.assembly_name}'). Skipping.");
                continue;
            }

            try
            {
#if UNITY_EDITOR
                // In the Editor, Unity has already compiled and loaded this assembly.
                // Loading a second copy from bytes creates a type-identity split:
                // types from the downloaded copy != types from the pre-compiled copy,
                // which breaks component_bindings and typeof() lookups.
                // Reuse the pre-compiled assembly instead.
                var editorAsm = System.Array.Find(
                    AppDomain.CurrentDomain.GetAssemblies(),
                    a => string.Equals(a.GetName().Name, entry.assembly_name, StringComparison.OrdinalIgnoreCase));
                var assembly = editorAsm ?? Assembly.Load(bytes);
                Debug.Log(editorAsm != null
                    ? $"[AssemblyManager] Editor: reused pre-compiled '{entry.assembly_name}'"
                    : $"[AssemblyManager] Editor: pre-compiled '{entry.assembly_name}' not found, loaded from bytes.");
#else
                var assembly = Assembly.Load(bytes);
                Debug.Log($"[AssemblyManager] Loaded {entry.assembly_name} (fresh). FullName={assembly.FullName}");
#endif
                loadedAssemblies[entry.assembly_name] = assembly;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AssemblyManager] Failed to load assembly '{entry.assembly_name}': {ex}");
            }
        }
    }

    public static Assembly GetLoadedAssembly(string assemblyName)
    {
        if (string.IsNullOrWhiteSpace(assemblyName))
            return null;
        loadedAssemblies.TryGetValue(assemblyName, out var asm);
        return asm;
    }

    public static bool IsAssemblyLoaded(string assemblyName)
    {
        return !string.IsNullOrWhiteSpace(assemblyName) && loadedAssemblies.ContainsKey(assemblyName);
    }

    /// <summary>
    /// Clears the tracking dictionary only. AppDomain assemblies are permanent
    /// (HybridCLR/Mono limitation) — they cannot be unloaded.
    /// </summary>
    public static void Clear()
    {
        loadedAssemblies.Clear();
        Debug.Log("[AssemblyManager] Cleared assembly tracking dict. AppDomain assemblies are permanent.");
    }
}
