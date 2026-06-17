using System;
using System.Collections.Generic;

[Serializable]
public class ManifestData
{
    public string manifest_version;
    public string base_url;
    public string version;
    public List<GameManifest> games;
}

[Serializable]
public class GameManifest
{
    public string id;
    public string name;
    public string description;
    public string icon_color;
    public string version;
    public string entry_class;
    public string root_prefab;
    public List<DllManifestEntry> dlls;
    public List<AssetBundleManifestEntry> asset_bundles;
    public List<MetadataDllEntry> metadata_dlls;

    // Per-game component bindings: GameShell adds these to the hierarchy after
    // prefab instantiation so game DLLs don't need per-object AddComponent code.
    public List<ComponentBinding> component_bindings;

    // Optional scene-level render settings applied by GameShell on game start.
    // Use this when the game's AssetBundle cannot carry a GameSceneConfig component.
    public ManifestSceneConfig scene_config;

    // Optional version list. GameShell patches dlls/entry_class at load time based on
    // the player's selection stored in PlayerPrefs. Games without this list load
    // exactly as before — zero behaviour change.
    public string default_version;
    public List<GameVersionEntry> versions;

    // Proto1 backward-compat fields
    public string dll_url;
    public string assets_url;
    public string prefab_name;

    // When false, GameShell skips AssetBundle loading entirely and creates an
    // empty root GameObject instead. Use for code-only games that build their
    // scene at runtime (no prefab needed).
    public bool asset_bundle_required = true;
}

/// <summary>
/// Declares that <see cref="type"/> should be added to the GameObject named
/// <see cref="game_object"/> when this game's prefab is loaded.
/// Optional <see cref="fields"/> sets primitive / Vector3 field values on the
/// newly-added component via reflection (e.g. floats, bools, [x,y,z] arrays).
/// </summary>
[Serializable]
public class ComponentBinding
{
    /// <summary>Exact name of the target GameObject in the prefab hierarchy.</summary>
    public string game_object;

    /// <summary>Fully-qualified type name, e.g. "RunnerGame.RunnerPlayerController".</summary>
    public string type;

    /// <summary>
    /// Optional primitive / Vector3 field overrides keyed by field name.
    /// Supported value types: number (float/int), bool, string, [x,y,z] number array.
    /// </summary>
    public List<FieldOverride> fields;
}

[Serializable]
public class FieldOverride
{
    public string name;
    /// <summary>JSON value — can be a number, bool, string, or [x,y,z] array.</summary>
    public string value;
}

/// <summary>
/// Inline scene settings declared in manifest.json.
/// GameShell applies fog (and future settings) automatically on game start/end.
/// Parsed values: fog_mode accepts "Linear", "Exponential", "ExponentialSquared".
/// fog_color format: "r,g,b,a" with 0-1 floats.
/// </summary>
[Serializable]
public class ManifestSceneConfig
{
    public bool   fog_enabled;
    public string fog_color;           // "r,g,b,a"
    public string fog_mode;            // "Linear" | "Exponential" | "ExponentialSquared"
    public float  fog_start_distance;
    public float  fog_end_distance;
    public float  fog_density;
}

[Serializable]
public class MetadataDllEntry
{
    public string id;
    public string url;
    public bool required;
}

/// <summary>
/// One selectable version entry inside <see cref="GameManifest.versions"/>.
/// Non-empty fields override the parent manifest values at load time.
/// Empty fields fall back to the parent manifest values unchanged.
/// </summary>
[Serializable]
public class GameVersionEntry
{
    public string id;            // short key stored in PlayerPrefs, e.g. "v1"
    public string label;         // display text in overlay, e.g. "v1.0 (stable)"
    public string entry_class;   // overrides parent entry_class if non-empty
    public string dll_id;        // becomes dlls[0].id (bytesMap key)
    public string dll_url;       // overrides dlls[0].url
    public string assembly_name; // overrides dlls[0].assembly_name
    public string bundle_url;    // overrides asset_bundles[0].url; empty = share bundle
}
