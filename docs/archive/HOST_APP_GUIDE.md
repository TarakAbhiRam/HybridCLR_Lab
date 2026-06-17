# Building a HybridCLR Hot-Update Host Application

This guide covers how to build a Unity host application capable of loading and running
independently-developed mini-games as hot-update DLLs + AssetBundles at runtime.
The architecture described here is based on the Proto_app project.

---

## 1. Requirements

- Unity 2022.3 LTS (or later with IL2CPP support)
- HybridCLR package (com.code-philosophy.hybridclr)
- Target platform: StandaloneOSX / Windows / Android / iOS
- Python 3 (for the local dev server)

---

## 2. Unity Project Setup

### 2.1 Create the project
x
Create a standard 3D Unity project. Name it anything — `ProtoApp`, `GameShell`, etc.

### 2.2 Install HybridCLR

1. Open `Window → Package Manager → Add package by name`:
   ```
   com.code-philosophy.hybridclr
   ```
2. After installation: `HybridCLR → Installer → Install`.
3. Open `HybridCLR → Settings`:
   - Set **Hot Update Assemblies**: leave empty for now (host has no hot-update code).
   - Enable `Use Global IL2CPP`.

### 2.3 Player Settings

`Edit → Project Settings → Player`:
- **Scripting Backend**: IL2CPP
- **Api Compatibility Level**: .NET Standard 2.1
- **Allow 'unsafe' Code**: enabled (required by HybridCLR internally)
- **Architecture** (macOS): x86_64

### 2.4 Add required tags

Go to `Edit → Project Settings → Tags and Layers` and add every tag that ANY guest
game will use (e.g., `Obstacle`, `Player`, `Ground`). Tags are resolved at runtime
from the HOST binary — they must exist in the host project.

---

## 3. Host Architecture

```
ManifestLoader          Downloads manifest.json from server
       ↓
MenuBuilder             Renders a button per game in the manifest
       ↓  (user taps)
GameShell               Orchestrates the full game lifecycle:
   ├─ ContentLoader         Downloads DLL + AssetBundle bytes
   ├─ AssemblyManager       Loads DLL via Assembly.Load()
   ├─ ApplyComponentBindings  Attaches hot-update MonoBehaviours (from manifest)
   ├─ IGame.Initialize()    Wires cross-component references
   ├─ IGame.StartGame()     Starts gameplay; ApplyGameSceneConfig() runs after
   └─ IGame.EndGame()       Restores host render settings; cleans up
       ↓
GameRuntimeBridge       Static singleton — exposes CurrentGameRoot, DllBytesMap, etc.
```

---

## 4. Core Scripts

### 4.1 IGame interface
Place in `Assets/Scripts/Main/Core/IGame.cs`. Every guest game's entry class implements this.

```csharp
public interface IGame
{
    string GetGameName();
    void Initialize();   // find and wire components, no gameplay yet
    void StartGame();    // enable physics/input, mark isActive = true
    void UpdateGame();   // called every frame by GameShell.Update()
    void EndGame();      // disable gameplay, called on Escape or game-over
    bool IsGameActive(); // GameShell.Update() calls UpdateGame() only when true
}
```

### 4.2 GameManifest data classes
`Assets/Scripts/Main/Manifest/ManifestData.cs`

```csharp
[Serializable] public class ManifestData
{
    public string manifest_version;
    public string base_url;
    public List<GameManifest> games;
}

[Serializable] public class GameManifest
{
    public string id;
    public string name;
    public string description;
    public string icon_color;
    public string version;
    public string entry_class;        // e.g. "MyGame.MyGameGame"
    public string root_prefab;        // e.g. "MyGameRoot"
    public List<DllManifestEntry>         dlls;
    public List<AssetBundleManifestEntry> asset_bundles;
    public List<MetadataDllEntry>         metadata_dlls;
    public List<ComponentBinding>         component_bindings; // see §6
    public ManifestSceneConfig            scene_config;       // see §7
}

[Serializable] public class DllManifestEntry
{
    public string id;
    public string assembly_name;   // matches the .asmdef name in the game project
    public string url;             // relative to base_url
    public bool   load_once;       // if true, skip re-download on second load
    public bool   is_shared;
    public string depends_on;
}

[Serializable] public class AssetBundleManifestEntry
{
    public string id;
    public string url;
    public string root_prefab;
    public string version;
}

[Serializable] public class ComponentBinding
{
    public string game_object;   // exact GameObject name in hierarchy
    public string type;          // fully-qualified type, e.g. "MyGame.MyController"
    public List<FieldOverride> fields;
}

[Serializable] public class FieldOverride
{
    public string name;   // C# field name
    public string value;  // serialized as string; parsed to float/int/bool/Vector3
}

[Serializable] public class ManifestSceneConfig
{
    public bool   fog_enabled;
    public string fog_color;           // "r,g,b,a"  (0-1 floats)
    public string fog_mode;            // "Linear" | "Exponential" | "ExponentialSquared"
    public float  fog_start_distance;
    public float  fog_end_distance;
    public float  fog_density;
}
```

### 4.3 GameRuntimeBridge
Static class that carries live state between the AOT host and the hot-update DLL.
Both the host and every game DLL reference the `Main` assembly, so this is the
shared communication channel.

```csharp
public static class GameRuntimeBridge
{
    public static GameObject                CurrentGameRoot    { get; private set; }
    public static Dictionary<string,byte[]> DllBytesMap        { get; private set; }
    public static GameRuntimeContext        CurrentGameContext  { get; private set; }
    // ... SetCurrentGameRoot(), SetDllBytesMap(), Clear(), etc.
}
```

### 4.4 GameShell (key sections)

```csharp
public class GameShell : MonoBehaviour
{
    private IGame        currentGame;
    private GameManifest _currentManifest;

    // --- called when user selects a game ---
    public void SelectAndLoadGame(GameManifest game)
    {
        GameRegistry.Instance.SelectedGame = game;
        StartCoroutine(BootstrapSelectedGame());
    }

    // --- coroutine: download → load DLL → load bundle → initialize → start ---
    private IEnumerator BootstrapSelectedGame() { ... }

    private void LoadAndRunGame(GameManifest selectedGame)
    {
        _currentManifest = selectedGame;
        // 1. Load DLL bytes via AssemblyManager
        // 2. TryLoadAssetBundle → instantiates prefab, sets GameRuntimeBridge.CurrentGameRoot
        // 3. StartCoroutine(InitializeAndStartGameRoutine())
    }

    private IEnumerator InitializeAndStartGameRoutine()
    {
        ApplyComponentBindings(_currentManifest);  // §6 — host attaches MonoBehaviours
        currentGame.Initialize();                  // game wires cross-refs
        currentGame.StartGame();
        ApplyGameSceneConfig();                    // §7 — fog, etc.
    }

    public void EndCurrentGame()
    {
        RestoreRenderSettings();
        currentGame?.EndGame();
        CleanupBundleObjects();
    }
}
```

### 4.5 GameSceneConfig component
`Assets/Scripts/Main/Core/GameSceneConfig.cs` — an AOT MonoBehaviour game developers
attach to their prefab root to declare fog settings. GameShell reads it automatically.

```csharp
public sealed class GameSceneConfig : MonoBehaviour
{
    public bool    fogEnabled       = false;
    public Color   fogColor         = new Color(0.68f, 0.70f, 0.75f, 1f);
    public FogMode fogMode          = FogMode.Linear;
    public float   fogStartDistance = 0f;
    public float   fogEndDistance   = 300f;
    public float   fogDensity       = 0.01f;
}
```

---

## 5. Manifest JSON Structure

Served from a static HTTP server (local dev: `python3 -m http.server 8000`).

```json
{
  "manifest_version": "2",
  "base_url": "http://localhost:8000/",
  "version": "1.0",
  "games": [
    {
      "id": "mygame",
      "name": "My Game",
      "description": "Short description.",
      "icon_color": "#FF6B35",
      "version": "1.0.0",
      "entry_class": "MyGame.MyGameGame",
      "root_prefab": "MyGameRoot",
      "dlls": [
        {
          "id": "mygame_dll",
          "assembly_name": "mygame",
          "url": "games/MyGame/mygame.dll",
          "load_once": true,
          "is_shared": false,
          "depends_on": ""
        }
      ],
      "asset_bundles": [
        {
          "id": "mygame_bundle",
          "url": "games/MyGame/bundles/StandaloneOSX/mygame_content",
          "root_prefab": "MyGameRoot",
          "version": "1.0.0"
        }
      ],
      "metadata_dlls": [],
      "scene_config": {
        "fog_enabled": true,
        "fog_color": "0.678,0.702,0.745,1.0",
        "fog_mode": "Linear",
        "fog_start_distance": 0.0,
        "fog_end_distance": 300.0,
        "fog_density": 0.02
      },
      "component_bindings": [
        {
          "game_object": "Player",
          "type": "MyGame.PlayerController",
          "fields": [
            { "name": "speed", "value": "10" }
          ]
        }
      ]
    }
  ]
}
```

### Server folder layout
```
Server/
  manifest.json
  games/
    MyGame/
      mygame.dll
      bundles/
        StandaloneOSX/
          mygame_content        ← AssetBundle file (no extension)
```

---

## 6. Component Bindings System

### Why it exists
In IL2CPP + HybridCLR, Unity resolves MonoBehaviour script references in AssetBundles
using a GUID→type table baked at **compile time**. Hot-update DLL types do not exist in
this table. Every hot-update MonoBehaviour attached in the editor will show as
"Missing Script" at runtime — they will never fire Awake/Start/Update.

### How it works
`GameShell.ApplyComponentBindings()` runs before `IGame.Initialize()`. It:
1. Reads `component_bindings` from the manifest.
2. Walks the instantiated prefab hierarchy.
3. Calls `go.AddComponent(resolvedType)` for each binding.
4. Sets declared primitive field values via reflection.

The game's `Initialize()` then only needs to wire **cross-component references**
(fields that point to other components or GameObjects) — no AddComponent calls needed.

### Field value format in manifest
| C# field type | JSON value string example |
|---|---|
| `float` | `"6000"` |
| `int` | `"3"` |
| `bool` | `"true"` |
| `string` | `"hello"` |
| `Vector3` | `"0,2,-5"` (comma-separated x,y,z) |

### What is NOT handled by component_bindings
Cross-component object references (e.g., `cameraScript.target = playerTransform`)
cannot be expressed as a JSON string. Wire these in `IGame.Initialize()`.

---

## 7. Scene Settings

`RenderSettings` (fog, skybox, ambient light) is a global Unity state — not stored
in prefabs. Two ways to apply per-game settings:

**Option A — manifest `scene_config`** (no bundle rebuild needed):
Add the `scene_config` block to the game's manifest entry. GameShell saves the host's
current render state, applies the game's values on `StartGame`, and restores them on
`EndGame`.

**Option B — `GameSceneConfig` component** (requires bundle rebuild):
Attach the `GameSceneConfig` MonoBehaviour (from the host's Main assembly) to the
game's root prefab in the Unity editor. GameShell detects and applies it automatically.
Option B takes priority over Option A if both are present.

---

## 8. AOTGenericReferences

Located at `Assets/HybridCLRGenerate/AOTGenericReferences.cs`.
After every host rebuild, run `HybridCLR → Generate → All` and rebuild.

If a guest game uses a generic type that IL2CPP hasn't pre-generated code for,
you will get `MissingMethodException` at runtime. Add stubs here:

```csharp
public class AOTGenericReferences : MonoBehaviour
{
    public static readonly IReadOnlyList<string> PatchedAOTAssemblyList = new List<string>
    {
        "UnityEngine.AssetBundleModule.dll",
        "UnityEngine.CoreModule.dll",
    };

    public void RefMethods()
    {
        // Force code generation for generics used by guest games:
        // System.ValueTuple<UnityEngine.Vector3, UnityEngine.Vector3> _ =
        //     new System.ValueTuple<UnityEngine.Vector3, UnityEngine.Vector3>(default, default);
    }
}
```

Only add AOT-native types as generic parameters here. Hot-update DLL types
as generic parameters will fail regardless — see §Portable Game Guide.

---

## 9. Build Process

1. `HybridCLR → Generate → All`
2. `File → Build Settings → Build` (select StandaloneOSX / your target)
3. Run the server: `cd Server && python3 -m http.server 8000`
4. Launch the built `.app`

The host binary only needs to be rebuilt when:
- New tags are added to TagManager
- New AOT generic types are needed
- Host architecture changes (new scripts in Main assembly)
- HybridCLR version is updated

Guest game updates (DLL + bundle) do **not** require a host rebuild.

---

## 10. Adding a New Game

1. Add a new entry to `Server/manifest.json` with all fields filled.
2. Place `mygame.dll` at the declared `dlls[0].url` path under `Server/`.
3. Place the AssetBundle at the declared `asset_bundles[0].url` path.
4. Add `component_bindings` for all hot-update MonoBehaviours the game uses.
5. Add any tags the game uses to the host's `ProjectSettings/TagManager.asset`.
6. If needed, add `scene_config` for fog/lighting.
7. Restart the server.

No host rebuild is required unless step 5 adds new tags or step 4 requires a
new type not resolvable by the current host binary.

---

## 11. FAQ

**Q: The game loads but nothing moves and there are no errors. What happened?**
All hot-update MonoBehaviours on the prefab are silently missing. Unity shows no crash —
the GameObjects exist but the scripts are ghost instances. Check Logs/Player.log for:
`The referenced script (MyGame.SomeScript) on this Behaviour is missing!`
Fix: add every hot-update MonoBehaviour to `component_bindings` in the manifest.

---

**Q: I added `component_bindings` and the scripts are running, but the player/camera/UI
behaves as if the cross-references are null. What's missing?**
`component_bindings` only calls `AddComponent` and sets primitive fields. Object references
(e.g., `cameraScript.target = playerTransform`) are not in JSON. Wire them in
`IGame.Initialize()` → `WireComponents()` by finding GameObjects by name.

---

**Q: I get `MissingMethodException` on a Dictionary or List operation at runtime.**
The container is parameterized with a hot-update DLL type. IL2CPP has no generated code
for that generic instantiation. Replace with parallel arrays of AOT-native types
(`Transform[]`, `Vector3[]`, `Rigidbody[]`, etc.).

---

**Q: Fog/lighting is completely different from the original game scene.**
Scene render settings are not stored in prefabs. Add a `scene_config` block to the
game's manifest entry with the fog values from the original `.unity` scene file.
Run `grep -A 10 "m_Fog:" Assets/Scenes/YourScene.unity` in the game project to get them.

---

**Q: `UnityException: Tag: Obstacle is not defined` at runtime.**
The tag exists in the game project but not in the host binary. Add it to
`Edit → Project Settings → Tags and Layers` in the HOST project, then rebuild the host.

---

**Q: `There can be only one active Event System.` warning on load.**
The game's root prefab contains an EventSystem that conflicts with the host's.
Remove the `EventSystem` GameObject from the game prefab and rebuild the AssetBundle.

---

**Q: The game downloads and instantiates, but the entry class is never found / the
screen stays on the loading panel.**
Check that `entry_class` in the manifest exactly matches the fully-qualified class name
(namespace + class name, e.g. `"RunnerGame.RunnerGameGame"`). Also confirm the
`assembly_name` field matches the `.asmdef` filename in the game project exactly.

---

**Q: The host rebuild succeeded but the app still shows an old version of the game.**
The DLL or bundle on the server is stale. Redeploy the new `mygame.dll` and bundle files
to the `Server/` folder and restart `python3 -m http.server 8000`.

---

**Q: `HybridCLR → Generate → All` fails or produces errors.**
Make sure the host project's scripting backend is set to IL2CPP in Player Settings
before running Generate. Also ensure the HybridCLR installer ran successfully
(`HybridCLR → Installer → Install` — it must show "已安装" / "Installed").

---

**Q: A new game type needs a generic like `List<MyHotUpdateType>`. Can I add an
AOTGenericReferences stub to make it work?**
No. AOTGenericReferences only works for generics where all type parameters are AOT-native
(compiled into the IL2CPP binary). A hot-update type as a generic parameter will always
fail. Refactor to parallel arrays.
