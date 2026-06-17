# Integrating Your Unity Game as a HybridCLR Mini-Game

This guide is written for an **AI agent** (or developer) working on a separate Unity game project who wants to ship that game as a hot-loaded mini-game inside this host application. Read everything before writing any code.

---

## 1  How the Host App Works

The host app dynamically loads mini-games at runtime without restarting or rebuilding. It does this with two things:

1. **HybridCLR** — interprets your game's C# DLL at runtime so it never needs to be compiled into the host build.
2. **AssetBundles** — your prefabs and assets are packaged separately and downloaded over HTTP.

At boot the host fetches `manifest.json` from `http://localhost:8000/`. That file lists every available game. When the player taps a game button the host:

1. Downloads each `.dll` listed in the game's `dlls[]` array and loads them via `Assembly.Load()`.
2. Downloads each AssetBundle listed in `asset_bundles[]` and loads the root prefab from it.
3. Reflectively instantiates your `entry_class` (which must implement `IGame`) and calls `Initialize()` → `StartGame()`.

Your job is to package your game so it satisfies that contract.

---

## 2  Interfaces You Must Implement

These interfaces live in the host's `Main` assembly. You reference them via your `.asmdef`; you do **not** copy or redefine them.

### `IGame` — game lifecycle
```csharp
public interface IGame
{
    string GetGameName();
    void Initialize();   // called once after prefab is instantiated
    void StartGame();    // begin gameplay
    void UpdateGame();   // called every frame by the host shell
    void EndGame();      // stop gameplay, prepare for teardown
    bool IsGameActive();
}
```

### `IGameContract` — identity metadata
```csharp
public interface IGameContract
{
    string GameId        { get; }  // must match manifest "id"
    string EntryClass    { get; }  // fully qualified: "YourNs.YourGame"
    string RootPrefabName{ get; }  // prefab name inside the AssetBundle
}
```

### `IGamePrefabResolver` — optional but recommended
```csharp
public interface IGamePrefabResolver
{
    GameObject ResolveRootPrefab(AssetBundle assetBundle, GameManifest manifest);
}
```
If you skip this the host falls back to a name-match search, which usually works.

### Reading the game root
Inside `Initialize()` get your root `GameObject` from the static bridge:
```csharp
var root = GameRuntimeBridge.CurrentGameRoot;
```
The host instantiates your prefab, stores it there, then calls `Initialize()`.

---

## 3  Step-by-Step Conversion

### 3.1  Create a Game Folder

Inside `Assets/Scripts/Games/` create a folder named after your game (PascalCase, no spaces), e.g. `MyGame/`.

### 3.2  Create the Assembly Definition

File: `Assets/Scripts/Games/MyGame/mygame.asmdef`

```json
{
    "name": "mygame",
    "rootNamespace": "MyGame",
    "references": [
        "Main"
    ],
    "includePlatforms": [
        "Editor",
        "macOSStandalone"
    ],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": false,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

> **Important:** `"references": ["Main"]` is what gives you access to `IGame`, `IGameContract`, `IGamePrefabResolver`, `GameRuntimeBridge`, and `GameManifest`. Do not add any other host assemblies.

> **Target platforms:** Add only the platforms the host build targets. If you add platforms not available in the project Unity will complain. `Editor` + `macOSStandalone` matches the current host build target. Ask what targets are needed if you are shipping to other platforms.

### 3.3  Implement `IGame`

File: `Assets/Scripts/Games/MyGame/MyGameGame.cs`

```csharp
using System;
using UnityEngine;

namespace MyGame
{
    public sealed class MyGameGame : IGame
    {
        private MyGameController controller;
        private bool isActive;

        public string GetGameName() => "My Game";

        public void Initialize()
        {
            var root = GameRuntimeBridge.CurrentGameRoot;
            if (root == null)
                throw new InvalidOperationException("Root prefab not set by host.");

            controller = root.GetComponentInChildren<MyGameController>(true);
            if (controller == null)
                controller = root.AddComponent<MyGameController>();
        }

        public void StartGame()
        {
            isActive = true;
            controller?.SetRunning(true);
        }

        public void UpdateGame()
        {
            if (!isActive || controller == null) return;
            controller.Tick();
        }

        public void EndGame()
        {
            isActive = false;
            controller?.SetRunning(false);
        }

        public bool IsGameActive() => isActive;
    }
}
```

### 3.4  Implement `IGameContract`

File: `Assets/Scripts/Games/MyGame/MyGameContract.cs`

```csharp
namespace MyGame
{
    public sealed class MyGameContract : IGameContract
    {
        public string GameId         => "mygame";        // matches manifest "id"
        public string EntryClass     => "MyGame.MyGameGame";
        public string RootPrefabName => "MyGameRoot";    // prefab name in AssetBundle
    }
}
```

### 3.5  Implement `IGamePrefabResolver`

File: `Assets/Scripts/Games/MyGame/MyGamePrefabResolver.cs`

```csharp
using System;
using UnityEngine;

namespace MyGame
{
    public sealed class MyGamePrefabResolver : IGamePrefabResolver
    {
        public GameObject ResolveRootPrefab(AssetBundle assetBundle, GameManifest manifest)
        {
            if (assetBundle == null) return null;

            var name = (manifest?.root_prefab) ?? "MyGameRoot";

            var direct = assetBundle.LoadAsset<GameObject>(name);
            if (direct != null) return direct;

            foreach (var assetName in assetBundle.GetAllAssetNames())
            {
                if (assetName.EndsWith("/" + name, StringComparison.OrdinalIgnoreCase) ||
                    assetName.EndsWith("/" + name + ".prefab", StringComparison.OrdinalIgnoreCase))
                    return assetBundle.LoadAsset<GameObject>(assetName);
            }

            return null;
        }
    }
}
```

### 3.6  Create the Root Prefab

1. Create a `GameObject` in a scene that contains all visual and logic components of your game.
2. Drag it into `Assets/Scripts/Games/MyGame/` (or any `Assets/` subfolder) to make it a prefab.
3. **Name it exactly `MyGameRoot`** (must match `RootPrefabName` in the contract and the manifest).
4. Any assets referenced by that prefab (materials, textures, meshes, audio) must be reachable from the **same AssetBundle** or be built-in Unity assets. External `Resources.Load` paths will not work across the DLL boundary.

### 3.7  (Optional) `MyGameController`

Your controller is a plain `MonoBehaviour` that the host attaches to the root prefab. Give it at minimum:

```csharp
using UnityEngine;

namespace MyGame
{
    public sealed class MyGameController : MonoBehaviour
    {
        private bool running;

        public void SetRunning(bool value) { running = value; }

        // Called every frame by MyGameGame.UpdateGame()
        public void Tick()
        {
            if (!running) return;
            // your game logic here
        }
    }
}
```

If your game uses Unity's own `Update()` loop instead of `Tick()`, that is also fine — just leave `UpdateGame()` empty.

---

## 4  Building the HybridCLR DLL

The host loads your code as a **raw DLL**, not compiled into the main executable. HybridCLR's generate pipeline produces this artifact.

### Prerequisites (in your project)
- HybridCLR package installed (`com.code-philosophy.hybridclr`).
- `HybridCLR/Generate/All` run at least once to produce the link.xml and AOT stubs.

### Build steps
1. Open **HybridCLR → Build → Build MacOS (or your target)** to get a full IL2CPP build.
   - Or for DLL-only: **HybridCLR → Generate → All** then manually build the assembly.
2. The hot-update DLL appears at:
   `HybridCLRData/HotUpdateDlls/<Platform>/mygame.dll`
3. Copy that file to the host's server folder:
   `Server/games/MyGame/mygame.dll`

> **DLL naming:** The filename must match the `assembly_name` field in the manifest `dlls[]` entry, which must match the `.asmdef` `"name"` field. They are all `mygame` in this example.

---

## 5  Building the AssetBundle

Add the following Editor script to your project (place it under any `Editor/` folder). It adds a **menu item** to build and output your bundle directly to the host's Server folder.

File: `Assets/Editor/MyGameBundleBuilder.cs`

```csharp
using System.IO;
using UnityEditor;
using UnityEngine;

public static class MyGameBundleBuilder
{
    private const string BundleName    = "mygame_content";
    private const string PrefabName    = "MyGameRoot";
    private const string ServerRelPath = "Server/games/MyGame/bundles/StandaloneOSX";

    // ── Quick shortcut ────────────────────────────────────────────────────────
    [MenuItem("Tools/MyGame/Build Bundle")]
    public static void BuildBundle()
    {
        var prefabPath = FindPrefabByExactName(PrefabName);
        if (prefabPath == null)
        {
            EditorUtility.DisplayDialog("MyGame Build",
                $"Could not find a prefab named '{PrefabName}'. Create it first.", "OK");
            return;
        }

        BuildBundleAtPath(prefabPath);
    }

    // ── Generic: select any prefab in Project window, then run this ───────────
    [MenuItem("Tools/AssetBundles/Build Selected Prefab Bundle (MyGame)")]
    public static void BuildSelectedPrefabBundle()
    {
        var selected = Selection.activeObject;
        if (selected == null) { NotifyNoSelection(); return; }

        var path = AssetDatabase.GetAssetPath(selected);
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase))
        { NotifyNoSelection(); return; }

        BuildBundleAtPath(path);
    }

    // ── Core build ────────────────────────────────────────────────────────────
    private static void BuildBundleAtPath(string prefabPath)
    {
        // Assign the AssetBundle label
        var importer = AssetImporter.GetAtPath(prefabPath);
        if (importer == null)
        {
            Debug.LogError($"[MyGameBundleBuilder] No importer for '{prefabPath}'.");
            return;
        }
        importer.assetBundleName = BundleName;
        AssetDatabase.SaveAssets();

        // Resolve output directory relative to the project root
        var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        var outputDir   = Path.GetFullPath(Path.Combine(projectRoot, ServerRelPath));
        Directory.CreateDirectory(outputDir);

        var build = new AssetBundleBuild
        {
            assetBundleName = BundleName,
            assetNames      = new[] { prefabPath }
        };

        var manifest = BuildPipeline.BuildAssetBundles(
            outputDir,
            new[] { build },
            BuildAssetBundleOptions.None,
            BuildTarget.StandaloneOSX   // change to match your target platform
        );

        AssetDatabase.Refresh();

        if (manifest == null)
        {
            EditorUtility.DisplayDialog("MyGame Build", "AssetBundle build FAILED. Check Console.", "OK");
            return;
        }

        var bundlePath = Path.Combine(outputDir, BundleName);
        Debug.Log($"[MyGameBundleBuilder] Bundle built: {bundlePath}");
        EditorUtility.DisplayDialog("MyGame Build", $"Bundle created at:\n{bundlePath}", "OK");
    }

    private static string FindPrefabByExactName(string name)
    {
        var guids = AssetDatabase.FindAssets("t:Prefab " + name);
        if (guids == null) return null;
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == name)
                return path;
        }
        return null;
    }

    private static void NotifyNoSelection()
    {
        EditorUtility.DisplayDialog("AssetBundle Builder",
            "Select a prefab in the Project window first.", "OK");
    }
}
```

**After running the menu item** (`Tools/MyGame/Build Bundle`) the bundle lands at:
```
Server/games/MyGame/bundles/StandaloneOSX/mygame_content
```
That is the path the manifest references.

> **Target platform note:** The constant `BuildTarget.StandaloneOSX` matches the current host configuration. If the host runs on Windows change it to `BuildTarget.StandaloneWindows64` and change `StandaloneOSX` in `ServerRelPath` to `StandaloneWindows64`. Ask which platform is needed.

---

## 6  Server Folder Layout

After the build steps the host's `Server/` directory should look like this for your game:

```
Server/
├── manifest.json            ← you will edit this
└── games/
    └── MyGame/
        ├── mygame.dll       ← HybridCLR hot-update DLL
        └── bundles/
            └── StandaloneOSX/
                ├── mygame_content           ← the AssetBundle (no extension)
                └── mygame_content.manifest  ← auto-generated by Unity, keep it
```

---

## 7  Manifest Entry

Open `Server/manifest.json` and add your game object inside the `"games"` array. Copy exactly this shape:

```json
{
  "id": "mygame",
  "name": "My Game",
  "description": "Short description shown in the menu.",
  "icon_color": "#FF6B35",
  "version": "1.0.0",
  "entry_class": "MyGame.MyGameGame",
  "root_prefab": "MyGameRoot",
  "dlls": [
    {
      "id": "mygame",
      "assembly_name": "mygame",
      "url": "games/MyGame/mygame.dll",
      "load_once": true,
      "is_shared": false,
      "depends_on": ""
    }
  ],
  "asset_bundles": [
    {
      "id": "mygame_assets",
      "url": "games/MyGame/bundles/StandaloneOSX/mygame_content",
      "root_prefab": "MyGameRoot",
      "version": "1.0.0"
    }
  ],
  "metadata_dlls": []
}
```

**Field rules:**

| Field | Rule |
|---|---|
| `id` | Unique, lowercase, no spaces. Matches `IGameContract.GameId`. |
| `entry_class` | Fully qualified class name: `"Namespace.ClassName"`. |
| `root_prefab` | Exact prefab name inside the AssetBundle. |
| `dlls[].assembly_name` | Must match the `.asmdef` `"name"` field exactly. |
| `dlls[].url` | Path **relative** to `Server/` (no leading slash). |
| `dlls[].load_once` | `true` — do not reload the assembly if the player revisits the game. |
| `asset_bundles[].url` | Path to the bundle file relative to `Server/`. No extension. |
| `depends_on` | Comma-separated list of `assembly_name` values this DLL needs loaded first. Leave empty if none. |

If your game has **multiple DLLs** (e.g. shared utility library + game DLL) list them in load order with `depends_on` set appropriately. The host's `AssemblyManager.ValidateDependencyChain()` checks this before loading.

---

## 8  Multi-DLL Games

If your game splits into a shared library and a game-specific DLL:

```json
"dlls": [
  {
    "id": "mygame_shared",
    "assembly_name": "mygame_shared",
    "url": "games/MyGame/mygame_shared.dll",
    "load_once": true,
    "is_shared": true,
    "depends_on": ""
  },
  {
    "id": "mygame",
    "assembly_name": "mygame",
    "url": "games/MyGame/mygame.dll",
    "load_once": true,
    "is_shared": false,
    "depends_on": "mygame_shared"
  }
]
```

The host loads them in array order and validates the chain before downloading anything. Mark the shared one `"is_shared": true` so future games can reuse it.

---

## 9  Convenience Checklist Before Shipping

Go through this before handing off the files:

- [ ] `mygame.asmdef` references `"Main"` and **only** `"Main"` from the host.
- [ ] `MyGameGame` implements all 5 methods of `IGame` (no empty stubs that could throw).
- [ ] `MyGameGame.Initialize()` guards against `null` root: throw a descriptive exception rather than silently failing.
- [ ] `MyGameController` does **not** call `Update()` in the normal Unity sense if the host is calling `UpdateGame()` every frame — pick one to avoid double-ticking.
- [ ] The root prefab name in the `.cs` contract, the AssetBundle, and the manifest entry are **all identical** (case-sensitive).
- [ ] The `mygame.dll` was built with HybridCLR and came from `HybridCLRData/HotUpdateDlls/`, not from `Library/ScriptAssemblies/` (that version is editor-only).
- [ ] The AssetBundle was built for the correct `BuildTarget` (currently `StandaloneOSX`).
- [ ] Both the DLL and bundle files exist at the exact relative paths declared in `manifest.json`.
- [ ] The local HTTP server is running (`cd Server && python3 -m http.server 8000` or `./start_server.sh`) before testing in the host app.

---

## 10  Running the Server Locally

The host expects a simple static HTTP server rooted at `Server/`. Start it with:

```bash
cd /path/to/Proto_app/Server
python3 -m http.server 8000
```

Or use the included helper: `./start_server.sh`

Default manifest URL: `http://localhost:8000/manifest.json`

This is configured on the `ManifestLoader` component in the host's menu scene. If you need a different host/port tell the host developer to update the `serverURL` field on `ManifestLoader` in the inspector, or it can be changed at runtime via `GameRegistry.Instance.ServerURL`.

---

## 11  Quick Reference — File Summary

| File | Purpose |
|---|---|
| `Assets/Scripts/Games/MyGame/mygame.asmdef` | Assembly definition — wires your code into the build |
| `Assets/Scripts/Games/MyGame/MyGameGame.cs` | Implements `IGame` — lifecycle entry point |
| `Assets/Scripts/Games/MyGame/MyGameContract.cs` | Implements `IGameContract` — identity metadata |
| `Assets/Scripts/Games/MyGame/MyGamePrefabResolver.cs` | Implements `IGamePrefabResolver` — optional prefab loader |
| `Assets/Scripts/Games/MyGame/MyGameController.cs` | MonoBehaviour — your actual game logic |
| `Assets/Scripts/Games/MyGame/MyGameRoot.prefab` | Root prefab — goes into the AssetBundle |
| `Assets/Editor/MyGameBundleBuilder.cs` | Editor menu item — builds and outputs AssetBundle |
| `Server/games/MyGame/mygame.dll` | HybridCLR hot-update DLL (built by you, copied here) |
| `Server/games/MyGame/bundles/StandaloneOSX/mygame_content` | AssetBundle (built by the Editor menu item) |
| `Server/manifest.json` | Add your game entry here |
