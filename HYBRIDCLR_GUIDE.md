# HybridCLR Hot-Update Host — Complete Reference

Unity 2022.3 LTS + HybridCLR. A macOS standalone host app that loads mini-games as
hot-update DLLs + AssetBundles at runtime from a local HTTP server. **The host binary
never changes between releases.** Games are swapped by editing two fields in `manifest.json`.

---

## 1 · Project Setup (Reproducing From Scratch)

**Requirements:** Unity 2022.3 LTS · HybridCLR (`com.code-philosophy.hybridclr`) · Python 3

### 1.1 Install HybridCLR
1. `Window → Package Manager → Add package by name` → `com.code-philosophy.hybridclr`
2. `HybridCLR → Installer → Install`
3. `HybridCLR → Settings` — leave *Hot Update Assemblies* empty on the host; enable *Use Global IL2CPP*

### 1.2 Player Settings
`Edit → Project Settings → Player`:
- Scripting Backend: **IL2CPP**
- Api Compatibility Level: **.NET Standard 2.1**
- Allow 'unsafe' Code: **enabled**
- Architecture (macOS): **x86_64**

### 1.3 Required Tags
Every tag any guest game uses (`Obstacle`, `Coin`, `Player`, etc.) must exist in the
**host project's** `Edit → Project Settings → Tags and Layers` **before the host is built**.
Tags are resolved from the host binary — game projects' tags are ignored at runtime.

### 1.4 Folder Structure
```
Assets/Scripts/
  Main/
    Core/        IGame.cs  IGameContract.cs  IGamePrefabResolver.cs  GameSceneConfig.cs
    Loading/     GameShell.cs  ContentLoader.cs
    State/       GameRuntimeBridge.cs  GameRuntimeContext.cs  GameRegistry.cs
    Manifest/    ManifestLoader.cs  ManifestData.cs
  Games/
    BallBounce/  ballbounce.asmdef  BallBounceV2Game.cs  BallBounceV2Controller.cs …
    Clicker/     clicker.asmdef  ClickerV2Game.cs  ClickerV2Controller.cs …
    ColorBurst/  …
    GravityFlip/ …
    Legacy/      (inactive versions archived with #if false)
Server/
  manifest.json  start_server.sh  admin.py
  games/  BallBounce/  Clicker/  ColorBurst/  GravityFlip/  GameCommons/
HybridCLRData/
  HotUpdateDlls/StandaloneOSX/   ← built DLLs land here
```

---

## 2 · Architecture

```
ManifestLoader
    ↓  fetches manifest.json  (cache-busted, sets GameRegistry.CurrentManifest)
MenuBuilder
    ↓  builds game buttons, user selects a game
GameShell  ← orchestrator
    ├─ ContentLoader        HTTP download of all DLL bytes + bundle bytes
    │                       uses AssemblyManager.IsAssemblyLoaded() to skip cached DLLs
    │                       appends ?t={ticks} cache-buster to every URL
    ├─ AssemblyManager      Assembly.Load(dllBytes) — validates depends_on order first
    ├─ AssetBundleManager   load bundle from memory, find + instantiate root prefab
    │                       (skipped when asset_bundle_required=false)
    │                       → GameRuntimeBridge.CurrentGameRoot = prefab
    ├─ ApplyComponentBindings()   AddComponent(resolvedType) + field overrides via reflection
    ├─ IGame.Initialize()         game wires cross-refs (WireComponents)
    ├─ IGame.StartGame()
    │
    │  every frame:
    └─ IGame.UpdateGame()   (only when IsGameActive() == true)

    on Escape / game-over:
    IGame.EndGame()
    CleanupBundleObjects()
    RestoreRenderSettings()

UpdateChecker  (auto-bootstraps via [RuntimeInitializeOnLoadMethod], DontDestroyOnLoad)
    ├─ subscribes to ManifestLoader.OnManifestLoaded
    ├─ OnApplicationFocus(true) → one silent FetchManifest()
    └─ on version change → toast (bottom-right, sortingOrder 999) → Restart button
```

### Key files and roles

| File | Role |
|---|---|
| `Main/Loading/GameShell.cs` | Full game lifecycle orchestrator: download → load → instantiate → bind → run |
| `Main/Loading/ContentLoader.cs` | HTTP download of DLL + bundle bytes; skips `load_once` DLLs already in `AssemblyManager` |
| `Main/Loading/AssemblyManager.cs` | `Assembly.Load()`, `ValidateDependencyChain()`, `IsAssemblyLoaded()`, `GetLoadedAssembly()` |
| `Main/Loading/AssetBundleManager.cs` | `LoadFromMemory()`, `FindRootPrefab()` (exact name + fallback path match) |
| `Main/State/GameRuntimeBridge.cs` | Static channel: `CurrentGameRoot`, `DllBytesMap`, `CurrentGameContext`, `CurrentGameShell` |
| `Main/State/GameRuntimeContext.cs` | Per-game context value object: `GameRoot`, `GameAssembly`, `GameBundle`, `GameManifest`, `GameId`, `GameVersion` |
| `Main/State/GameRegistry.cs` | Singleton: `CurrentManifest`, `SelectedGame`, `ServerURL`, `BaseUrl`, `GetGameById()` |
| `Main/Manifest/ManifestLoader.cs` | Fetches `manifest.json?t={ticks}`; fires `OnManifestLoaded` / `OnManifestFailed` |
| `Main/Manifest/ManifestData.cs` | All `[Serializable]` data classes: `ManifestData`, `GameManifest`, `ComponentBinding`, `FieldOverride`, `ManifestSceneConfig`, `GameVersionEntry` |
| `Main/UI/MenuBuilder.cs` | Builds game buttons; `RefreshManifestAndMenu()` for manual refresh |
| `Main/UpdateChecker.cs` | Auto-bootstrapped update detector; toast notification + app restart |
| `Main/Core/IGame.cs` | Interface every guest game implements |
| `Main/Core/IGameContract.cs` | Optional metadata interface (`GameId`, `EntryClass`, `RootPrefabName`) |
| `Main/Core/IGamePrefabResolver.cs` | Optional hook: `ResolveRootPrefab(bundle, manifest)` — called before default bundle search |
| `Main/Core/GameSceneConfig.cs` | MonoBehaviour on prefab for per-game fog/render settings (Priority 1 over `manifest.scene_config`) |
| `Main/Cache/DLLCache.cs` | In-memory DLL byte cache: `Store`, `TryGet`, `Invalidate`, `Clear` |
| `Main/Cache/VersionCache.cs` | Version string cache: `Set`, `Get`, `HasChanged` |
| `Main/Cache/AssetBundleCache.cs` | In-memory bundle cache |
| `Main/Utils/UrlResolver.cs` | `Resolve(rawUrl, baseUrl)` + `AppendCacheBuster(url)` |
| `Main/Utils/FileHashValidator.cs` | `ComputeMD5(byte[])` — integrity checking |
| `HybridCLRGenerate/AOTGenericReferences.cs` | AOT stubs — regenerate with `HybridCLR → Generate → All` after every host rebuild |
| `ProjectSettings/TagManager.asset` | All guest game tags must be registered here before host build |

### IGame interface
```csharp
public interface IGame
{
    string GetGameName();
    void Initialize();    // called after ApplyComponentBindings() — wire cross-refs, no gameplay
    void StartGame();     // enable physics/input
    void UpdateGame();    // called every frame by GameShell.Update()
    void EndGame();       // disable, reset state
    bool IsGameActive();
}
```

### ComponentBinding field override types
`component_bindings[].fields[].value` is parsed as:
- `float` / `int` — plain number string: `"10"`, `"500"`
- `bool` — `"true"` / `"false"`
- `string` — any other string
- `Vector3` — three numbers: `"0,2,-5"`

Object references cannot be set via field overrides — wire them in `Initialize()` / `WireComponents()`.

---

## 3 · The 8 Non-Negotiable Rules

### Rule 1 — Hot-update MonoBehaviours on prefabs are missing at runtime
**Why:** IL2CPP bakes a GUID→type table at compile time. Hot-update DLL types aren't in it.
Scripts attached in the Unity editor become silent ghosts — no Awake, Start, Update, physics messages.

**Symptom:** `The referenced script (MyGame.SomeScript) on this Behaviour is missing!`

**Fix:** Remove all hot-update MonoBehaviours from the prefab in the editor.
Declare them in `component_bindings` in the manifest. `GameShell.ApplyComponentBindings()`
calls `go.AddComponent(resolvedType)` at runtime — scripts added this way work correctly.

---

### Rule 2 — Generic types parameterised with hot-update types crash
**Why:** IL2CPP generates generic code at AOT compile time. `Dictionary<T, HotUpdateType>` has no generated code.

**Symptom:** `MissingMethodException: Dictionary`2<Transform, MyGame.State>::set_Item`

**Fix:** Replace with parallel arrays of AOT-native types only.
```csharp
// BAD
Dictionary<Transform, TransformState> saved; // TransformState is hot-update

// GOOD
Transform[]  trackedTransforms;
Vector3[]    initialPositions;
Quaternion[] initialRotations;
bool[]       initialActives;
```

---

### Rule 3 — C# tuple deconstruction crashes
**Why:** Compiles to `ValueTuple` which needs AOT codegen.

```csharp
// BAD
(rb.velocity, rb.angularVelocity) = (v1, v2);

// GOOD
rb.velocity        = v1;
rb.angularVelocity = v2;
```

---

### Rule 4 — `GetComponentsInChildren<HotUpdateType>()` crashes
```csharp
// BAD
var scripts = GetComponentsInChildren<MyHotScript>(true);

// GOOD
foreach (var c in root.GetComponentsInChildren(typeof(MyHotScript), true))
{
    var s = c as MyHotScript;
    if (s != null) s.DoThing();
}
```

---

### Rule 5 — World coordinates break when hosted
**Why:** The host places the game prefab under a container with its own world position.
Hardcoded `y < -1f` checks will never fire.

```csharp
// BAD
if (rb.position.y < -1f) TriggerFall();

// GOOD
private float initialY;
void Start() { initialY = rb.position.y; }
void FixedUpdate() { if (rb.position.y < initialY - 5f) TriggerFall(); }
```

---

### Rule 6 — Tags must exist in the host project
Add every tag to `Edit → Project Settings → Tags and Layers` in the **host** project, then rebuild the host.

**Symptom:** `UnityException: Tag: Obstacle is not defined.`

---

### Rule 7 — Remove EventSystem and AudioListener from game prefabs
The host provides both. Having them in the game prefab creates duplicates.

**Symptom:** `There can be only one active Event System.`

---

## 4 · Manifest & Server

### Full manifest game entry
```json
{
  "manifest_version": "2",
  "base_url": "http://localhost:8000/",
  "version": "2.0",
  "games": [
    {
      "id": "mygame",
      "name": "My Game",
      "description": "Short description.",
      "icon_color": "#FF6B35",
      "version": "1.0.0",
      "entry_class": "MyGame.MyGameGame",
      "root_prefab": "MyGameRoot",
      "asset_bundle_required": true,
      "default_version": "v1",
      "versions": [
        {
          "id": "v1",
          "entry_class": "MyGame.MyGameGame",
          "dlls": [{ "id": "mygame_dll", "assembly_name": "mygame", "url": "games/MyGame/mygame.dll" }]
        },
        {
          "id": "v2",
          "entry_class": "MyGame.MyGameV2Game",
          "dlls": [{ "id": "mygame_dll", "assembly_name": "mygame", "url": "games/MyGame/mygame_v2.dll" }]
        }
      ],
      "dlls": [{
        "id": "mygame_dll",
        "assembly_name": "mygame",
        "url": "games/MyGame/mygame.dll",
        "load_once": true,
        "is_shared": false,
        "depends_on": ""
      }],
      "asset_bundles": [{
        "id": "mygame_assets",
        "url": "games/MyGame/bundles/StandaloneOSX/mygame_content",
        "root_prefab": "MyGameRoot",
        "version": "1.0.0"
      }],
      "metadata_dlls": [],
      "component_bindings": [
        {
          "game_object": "Player",
          "type": "MyGame.PlayerController",
          "fields": [
            { "name": "speed", "value": "10" },
            { "name": "jumpForce", "value": "500" },
            { "name": "cameraOffset", "value": "0,2,-5" }
          ]
        },
        { "game_object": "GameManager", "type": "MyGame.GameManager" }
      ]
    }
  ]
}
```

### Field rules

| Field | Rule |
|---|---|
| `id` | Unique, lowercase, no spaces |
| `entry_class` | Fully qualified: `"Namespace.ClassName"` |
| `asset_bundle_required` | `false` for code-only games that build scene at runtime (no prefab/bundle needed) |
| `default_version` | The `id` from `versions[]` that is currently active — updated by admin Activate |
| `versions[]` | Each entry has `id`, `entry_class`, `dlls[]`; top-level `entry_class` + `dlls[].url` always mirror the active version |
| `dlls[].assembly_name` | Must match `.asmdef` `"name"` exactly — **never versioned** |
| `dlls[].url` | Relative to `Server/` — no leading slash |
| `dlls[].load_once` | `true` — skips re-download if already in `AssemblyManager` |
| `dlls[].is_shared` | `true` for shared libs (e.g. `GameCommons`) — loaded once, reused by all dependents |
| `dlls[].depends_on` | Assembly name(s) that must be loaded first; `AssemblyManager.ValidateDependencyChain()` enforces order |
| `metadata_dlls[]` | Optional non-critical DLLs loaded after main dlls; failure is non-fatal |
| `component_bindings[].fields` | Primitive fields only: float, int, bool, string, or Vector3 as `"x,y,z"`. Object refs go in `Initialize()` |
| `scene_config` | Per-game fog/render settings applied by GameShell on game start; overridden by `GameSceneConfig` component on prefab |

### Admin server (`:8001`)
`python3 Server/admin.py` starts the admin UI at `http://127.0.0.1:8001`.

| Action | How |
|---|---|
| See all games in manifest | Left panel — active version badge + dropdown |
| Switch active version | Dropdown → **Activate** — writes `default_version` + patches `entry_class`/`dlls[].url` atomically |
| Add a game from disk | Right panel **+ Add** — auto-builds manifest entry from folder/DLL names |
| Remove a game | Red **Remove** — moves to internal catalog (never deleted from disk) |
| View shared libraries | Top shared-libs section — shows which games depend on each shared DLL |

Auto-detection convention (admin derives these from filenames — follow it or manually edit):

| DLL filename | version id | derived entry_class | assembly_name |
|---|---|---|---|
| `mygame.dll` | `v1` | `MyGame.MyGameGame` | `mygame` |
| `mygame_v2.dll` | `v2` | `MyGame.MyGameV2Game` | `mygame` |
| `mygame_faulty.dll` | `faulty` | `MyGame.MyGameFaultyGame` | `mygame` |

Folder name under `Server/games/` = namespace. `assembly_name` never changes between versions.

### Server folder layout
```
Server/
  manifest.json
  games/
    MyGame/
      mygame.dll
      mygame_v2.dll
      bundles/StandaloneOSX/
        mygame_content          (no extension)
        mygame_content.manifest
    GameCommons/
      GameCommons.dll           (shared dependency)
```

### Start the server
```bash
# from project root
./Server/start_server.sh
# — or manually:
cd Server && python3 -m http.server 8000 &   # content server
cd Server && python3 admin.py               # admin UI

# Verify
curl http://127.0.0.1:8000/manifest.json
curl http://127.0.0.1:8001/api/manifest
```

---

## 5 · Integrating Any Game (Checklist)

### One-time setup in the game Unity project
- [ ] Install HybridCLR (`com.code-philosophy.hybridclr` + Installer)
- [ ] Create `Assets/Scripts/Games/MyGame/mygame.asmdef` — `"references": ["Main"]` only
- [ ] Add `mygame` to `HybridCLR → Settings → Hot Update Assemblies`
- [ ] Copy `IGame.cs` and `GameRuntimeBridge.cs` from the host into a **non-hot-update** assembly in the game project (so they're available to reference at compile time)

### Files to create
```
Assets/Scripts/Games/MyGame/
  MyGameGame.cs          — implements IGame (entry point)
  MyGameContract.cs      — implements IGameContract (id, entry_class, root_prefab name)
  MyGamePrefabResolver.cs — implements IGamePrefabResolver (optional, prefab loader)
  MyGameController.cs    — MonoBehaviour with your actual game logic
  MyGameRoot.prefab      — root prefab (NO hot-update scripts attached in editor)
Assets/Editor/
  MyGameBundleBuilder.cs — editor menu item for building the AssetBundle
```

See `Assets/Scripts/Games/BallBounce/` or `Clicker/` as working examples of every file.

### IGame entry point pattern
```csharp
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
            if (root == null) throw new InvalidOperationException("Root not set by host.");

            // host already ran ApplyComponentBindings() — just find the component
            controller = root.GetComponentsInChildren(typeof(MyGameController), true)[0]
                         as MyGameController;
            controller.InitializeFromRoot(root);
        }

        public void StartGame()  { isActive = true;  controller?.SetRunning(true);  }
        public void EndGame()    { isActive = false; controller?.SetRunning(false); }
        public void UpdateGame() { }   // use Unity's own Update() in the controller instead
        public bool IsGameActive() => isActive;
    }
}
```

### WireComponents pattern (inside the controller)
Cross-component object references can't be serialized from a hot-update DLL.
Wire them all in code after `ApplyComponentBindings()` has run:
```csharp
public void InitializeFromRoot(GameObject root)
{
    var transforms = root.GetComponentsInChildren<Transform>(true);
    foreach (var t in transforms)
    {
        if (t.gameObject.name == "Player")
        {
            var pc = t.GetComponent(typeof(PlayerController)) as PlayerController;
            if (pc != null) pc.rb = t.GetComponent<Rigidbody>();
        }
        if (t.gameObject.name == "MainCamera")
        {
            var cam = t.GetComponent(typeof(CameraFollow)) as CameraFollow;
            if (cam != null) cam.target = /* playerTransform */;
        }
    }
    CaptureInitialState();
}
```

### State reset pattern (no scene reload — ever)
```csharp
private Transform[]  trackedTransforms;
private Vector3[]    initialLocalPositions;
private Quaternion[] initialLocalRotations;
private bool[]       initialActives;
private Rigidbody[]  trackedBodies;

private void CaptureInitialState()
{
    trackedTransforms     = root.GetComponentsInChildren<Transform>(true);
    int n = trackedTransforms.Length;
    initialLocalPositions = new Vector3[n];
    initialLocalRotations = new Quaternion[n];
    initialActives        = new bool[n];
    for (int i = 0; i < n; i++)
    {
        initialLocalPositions[i] = trackedTransforms[i].localPosition;
        initialLocalRotations[i] = trackedTransforms[i].localRotation;
        initialActives[i]        = trackedTransforms[i].gameObject.activeSelf;
    }
    trackedBodies = root.GetComponentsInChildren<Rigidbody>(true);
}

public void ResetGame()
{
    for (int i = 0; i < trackedTransforms.Length; i++)
    {
        trackedTransforms[i].localPosition = initialLocalPositions[i];
        trackedTransforms[i].localRotation = initialLocalRotations[i];
        trackedTransforms[i].gameObject.SetActive(initialActives[i]);
    }
    foreach (var rb in trackedBodies) { rb.velocity = rb.angularVelocity = Vector3.zero; rb.Sleep(); }
}
```

### Build and deploy
```bash
# 1. Build the hot-update DLL
#    HybridCLR → Generate → All, then File → Build Settings → Build
#    Output: HybridCLRData/HotUpdateDlls/StandaloneOSX/mygame.dll
cp HybridCLRData/HotUpdateDlls/StandaloneOSX/mygame.dll \
   /path/to/ProtoApp/Server/games/MyGame/mygame.dll

# 2. Build the AssetBundle — use the editor menu item Tools/MyGame/Build Bundle
#    Output lands directly in Server/games/MyGame/bundles/StandaloneOSX/
```

> **Common mistake:** copying from `Library/ScriptAssemblies/mygame.dll` (editor DLL, NOT interpreted by HybridCLR). Always use `HybridCLRData/HotUpdateDlls/`.

### Pre-ship checklist
- [ ] `mygame.asmdef` references only `"Main"`
- [ ] All hot-update MonoBehaviours removed from prefab in editor — declared in `component_bindings`
- [ ] `Initialize()` throws a descriptive exception if root is null — no silent failures
- [ ] Root prefab name identical in `.cs` contract, AssetBundle, and manifest (case-sensitive)
- [ ] DLL came from `HybridCLRData/HotUpdateDlls/` not `Library/ScriptAssemblies/`
- [ ] AssetBundle built for `BuildTarget.StandaloneOSX` (or correct target)
- [ ] Both DLL and bundle exist at the exact paths in `manifest.json`
- [ ] If code-only (no prefab): set `asset_bundle_required: false` in manifest
- [ ] If depends on `GameCommons`: add `is_shared` entry first in `dlls[]` with `depends_on: ""`
- [ ] Local server is running before testing

### When to rebuild what

| Change | Requires |
|---|---|
| Game logic / MonoBehaviour code | DLL rebuild + deploy |
| Prefab structure (added/removed GameObjects) | Bundle rebuild + deploy |
| New tag | Host rebuild (add tag to TagManager) + DLL rebuild |
| New generic type with AOT-native params | Host rebuild (`AOTGenericReferences.cs`) |
| New generic type with hot-update params | Refactor to parallel arrays — not fixable |

---

## 6 · Lessons Learned (Real Bugs We Hit)

| Bug | Cause | Fix |
|---|---|---|
| Scripts loaded but did nothing | Hot-update MonoBehaviours attached in editor — missing script at runtime (Rule 1) | Move to `component_bindings` |
| `MissingMethodException: Dictionary…set_Item` | Generic with hot-update type param (Rule 2) | Parallel arrays |
| App crash on re-entry | `SceneManager.LoadScene()` called from hot-update DLL | In-place `ResetGame()` — never reload the scene |
| Class name collisions across games | Multiple assemblies in same AppDomain with unnamespaced `GameManager` | Wrap everything in `namespace YourGame {}` |
| Wrong DLL loaded — changes had no effect | Copied from `Library/ScriptAssemblies/` (editor DLL) instead of `HybridCLRData/HotUpdateDlls/` | Always use HybridCLRData path |
| Tuple assign crash | `(a, b) = (x, y)` compiles to `ValueTuple` — no AOT codegen (Rule 3) | Explicit assignments |
| Fall detection never triggers | Absolute `y < -1f` check — game is hosted at a different world Y (Rule 5) | Record `initialY` in `Start()` |
| `There can be only one active Event System` | EventSystem in game prefab duplicates host's (Rule 7) | Delete EventSystem from game prefab |
| Camera renders behind host UI | Camera.depth default (0) matches host camera | Set game camera `depth = 1` |

---

## 7 · GameCommons — Shared Library

`GameCommons.dll` is a shared hot-update assembly used by ColorBurst and GravityFlip.
It is declared `is_shared: true` in `dlls[]` and loaded before any dependent game DLL.

### ToonPalette
Static color constants shared across games:
```csharp
public static readonly Color Azure   = new Color(0.22f, 0.62f, 1.00f);
public static readonly Color Coral   = new Color(1.00f, 0.35f, 0.35f);
public static readonly Color Gold    = new Color(1.00f, 0.82f, 0.18f);
public static readonly Color Emerald = new Color(0.18f, 0.82f, 0.46f);
public static readonly Color Lilac   = new Color(0.72f, 0.45f, 1.00f);
public static readonly Color Orange  = new Color(1.00f, 0.55f, 0.12f);
public static readonly Color Dark    = new Color(0.08f, 0.08f, 0.10f);
```

### SharedScorePillar
A MonoBehaviour that builds a glowing 3D score pillar in the corner of the game arena.
Added to the game root at runtime — games call `SetScore(int)` and `Tick()` each frame.
- Geometry built in code: dark base cylinder, column, glowing orb sphere cap
- Point light inside orb cycles through the full HSV rainbow
- Score label rendered on a `ScreenSpaceOverlay` Canvas (`sortingOrder 100`)
- Placed at local position `(4.2, 0, 4.2)` (fixed corner)
- Games that have their own HUD disable the pillar's canvas and drive it manually

---

## 8 · Active Games

| Game | Namespace | Entry class | Bundle? | Shared dep |
|---|---|---|---|---|
| **Ball Bounce** | `BallBounce` | `BallBounceV2Game` | ✅ | — |
| **Runner Game** | `RunnerGame` | `RunnerGameGame` | ✅ | — |
| **Clicker** | `Clicker` | `ClickerV2Game` (active) / `ClickerGame` (v1) | ✅ | — |
| **Color Burst** | `ColorBurst` | `ColorBurstGame` | ❌ code-only | `GameCommons` |
| **Gravity Flip** | `GravityFlip` | `GravityFlipGame` | ❌ code-only | `GameCommons` |

### Ball Bounce
Physics ball that bounces on a floor. Player applies lateral + orbital forces with mouse/touch.
- **Versions on server:** `ballbounce_faulty.dll` (freeze bug), `ballbounce_v1.dll`, `ballbounce_v2.dll`
- Score increments on each bounce via collision proxy; streak multiplier tracked
- Ball color shifts from azure (idle) to yellow (charging)
- Config exposed via inspector/fields: `spawnHeight`, `bounciness`, `moveForce`, `orbitForceX/Z`

### Runner Game
Endless side-scrolling runner. Player runs forward automatically; left/right input to dodge obstacles.
- 6 component_bindings in manifest: `RunnerPlayerController`, `RunnerCollisionHandler`, `RunnerGameManager`, `RunnerEndTrigger`, `RunnerCameraFollow`, `RunnerScoreDisplay`
- Camera offset wired via field override: `"offset": "0,2,-5"`
- Scene config: soft linear fog (end distance 300) to create depth
- Switchable to any future version by dropping a new DLL + activating in admin

### Clicker (v2 active)
Click to spawn colorful physics objects that pile up in the arena.
- Rigidbody spheres fall from a spawn zone, palette cycles through 6 toon colors
- Score = total live objects (cap 400)
- Combo bonus every 10 clicks: 2×, 3×, 5× multiplier with UI flash
- **CLEAR** button destroys all spawned objects and resets score
- V1 (`ClickerGame`) was a 2D click-counter; V1 source still on server for version-switch demo

### Color Burst
Enclose the player in a 9×9×9 cube room. Click to fire colored spheres, score = spheres alive. 20s timer.
- Built entirely in code — no AssetBundle (`asset_bundle_required: false`)
- Room, lighting, UI all constructed at runtime in `ColorBurstController`
- Uses `GameCommons.ToonPalette` and `SharedScorePillar` (canvas disabled, driven manually)
- Combo bonus fires at random intervals (every 5–10 clicks)

### Gravity Flip
White platform with 5 colored balls. WASD flips gravity direction. Score = flips + wall hits. 20s timer.
- Built entirely in code — no AssetBundle (`asset_bundle_required: false`)
- `Physics.gravity` set to `(±14, ±14, 0)` on each key press
- Arena has 7 walls; ball collisions tracked via `OnCollisionEnter` callbacks
- State reset via parallel arrays (no `List<T>` of hot-update types — Rule 2)
- Uses `GameCommons.SharedScorePillar` (canvas disabled, driven manually)

---

## 9 · Multi-Version DLL Pattern

The host supports multiple versions per game. Only two manifest fields change between them:
`entry_class` and `url`. `assembly_name` **never changes**.

**Archived versions** live in `Assets/Scripts/Games/Legacy/<game>/<version>/` wrapped in `#if false`.
To reactivate: copy to active folder, strip `#if false`, build DLL, copy to `Server/games/`.

Admin UI at `:8001` switches versions live — no JSON editing needed.
The host app detects the change automatically when focus returns (via `UpdateChecker`)
and shows a Restart prompt.

---

## 10 · Roadmap

| Status | Feature | Description |
|---|---|---|
| ✅ | BallBounce faulty→v1→v2 arc | Freeze bug → hot patch → feature update — no host rebuild |
| ✅ | Clicker 3D revamp | Click spawns Rigidbody Sphere/Cube/Capsule with color + CLEAR button |
| ✅ | Shared `GameCommons.dll` | One shared DLL (`ToonPalette`, `SharedScorePillar`) used by ColorBurst and GravityFlip |
| ✅ | Admin dashboard | Python admin server at `:8001` — version switching, add/remove games, shared lib view |
| ✅ | Update notifications | Toast on version change, auto-detected on app focus, one-click restart |
