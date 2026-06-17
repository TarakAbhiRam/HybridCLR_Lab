# Portable Game Development for HybridCLR Host Applications

This guide documents every constraint, bug pattern, and required practice for
building Unity mini-games that load as hot-update DLLs inside a HybridCLR host app.
Each section describes the root cause, the failure symptom, and the exact fix with code.

---

## 1. Project Setup

### 1.1 Create a separate Unity project

The game lives in its own Unity project. It targets the same Unity version as the host.
It does NOT get built into a standalone app — it produces:
- A hot-update DLL (from HybridCLR)
- An AssetBundle (from the Unity editor)

### 1.2 Install HybridCLR in the game project

Same steps as the host: install `com.code-philosophy.hybridclr`, run the installer.

### 1.3 Create a hot-update assembly definition

1. In `Assets/Scripts/Games/MyGame/`, create an Assembly Definition file named `mygame`.
2. Open `HybridCLR → Settings → Hot Update Assemblies` and add `mygame`.
3. The `mygame.dll` produced by this project is the hot-update DLL delivered to the server.

### 1.4 Reference the host's IGame interface

The game project must compile against the same `IGame` interface the host expects.
Copy `IGame.cs` (and `GameRuntimeBridge.cs`) from the host project into the game project
under a non-hot-update assembly (e.g., the default `Assembly-CSharp` or a shared AOT asmdef).
The game DLL will link against this at runtime — the host provides the actual implementation.

```csharp
// IGame.cs — must match host exactly
public interface IGame
{
    string GetGameName();
    void Initialize();
    void StartGame();
    void UpdateGame();
    void EndGame();
    bool IsGameActive();
}
```

---

## 2. Implementing IGame

Create one class per game that implements `IGame`. This is the entry point declared
in the manifest's `entry_class` field.

```csharp
// mygame assembly (hot-update DLL)
namespace MyGame
{
    public sealed class MyGameGame : IGame
    {
        private MyGameController controller;
        private bool isActive;

        public string GetGameName() => "My Game";

        public void Initialize()
        {
            // GameRuntimeBridge.CurrentGameRoot is the instantiated prefab root.
            var root = GameRuntimeBridge.CurrentGameRoot;
            if (root == null)
                throw new InvalidOperationException("Root prefab not instantiated.");

            // Get or create the controller (host may have already added it via bindings).
            controller = root.GetComponentInChildren(typeof(MyGameController), true)
                         as MyGameController;
            if (controller == null)
                controller = root.AddComponent(typeof(MyGameController)) as MyGameController;

            controller.InitializeFromRoot(root);
        }

        public void StartGame()
        {
            isActive = true;
            controller?.SetRunning(true);
        }

        public void UpdateGame()
        {
            if (!isActive) return;
            controller?.Tick();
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

---

## 3. CRITICAL: Missing Scripts in IL2CPP Builds

### Root cause
Unity stores MonoBehaviour references in prefabs and AssetBundles using a script GUID.
At runtime in an IL2CPP build, Unity resolves that GUID using a type table baked into the
binary at compile time. Hot-update DLL types are not in that table.

**Result**: Every hot-update MonoBehaviour directly attached in the Unity editor will log
`The referenced script (MyGame.MyScript) on this Behaviour is missing!` and will NEVER
run any Unity messages (Awake, Start, Update, OnCollisionEnter, etc.).

This is not a bug — it is a fundamental IL2CPP constraint. It affects 100% of hot-update
MonoBehaviours that are serialized in prefabs.

### Symptom
```
The referenced script (MyGame.PlayerController) on this Behaviour is missing!
The referenced script on this Behaviour (Game Object 'Player') is missing!
```
The game appears to load (no crash) but scripts do nothing.

### Solution: declare in manifest, wire in Initialize()

**Step 1** — Add `component_bindings` to the game's manifest entry for every
hot-update MonoBehaviour the prefab uses:

```json
"component_bindings": [
  {
    "game_object": "Player",
    "type": "MyGame.PlayerController",
    "fields": [
      { "name": "speed", "value": "10" },
      { "name": "jumpForce", "value": "500" }
    ]
  },
  { "game_object": "GameManager", "type": "MyGame.GameManager" },
  { "game_object": "HUD",         "type": "MyGame.HUDController" }
]
```

The host's `GameShell.ApplyComponentBindings()` runs this before `Initialize()` is called.
It adds each component via `go.AddComponent(resolvedType)` and sets primitive fields.

**Step 2** — In `Initialize()`, wire only cross-component references (fields that
point to other components or GameObjects):

```csharp
// In MyGameController.InitializeFromRoot():
private void WireComponents()
{
    var transforms = root.GetComponentsInChildren<Transform>(true);

    Transform playerTransform = null;
    foreach (var t in transforms)
        if (t.gameObject.name == "Player") { playerTransform = t; break; }

    if (playerTransform == null) return;

    // Wire Rigidbody reference on PlayerController
    var pc = playerTransform.GetComponent(typeof(PlayerController)) as PlayerController;
    if (pc != null)
        pc.rb = playerTransform.GetComponent<Rigidbody>();

    // Wire player reference on camera
    foreach (var t in transforms)
    {
        if (t.gameObject.name == "MainCamera")
        {
            var cam = t.GetComponent(typeof(CameraFollow)) as CameraFollow;
            if (cam != null) cam.target = playerTransform;
        }
    }
}
```

### What goes in manifest fields vs WireComponents

| Field type | Where to declare |
|---|---|
| float, int, bool, string | `component_bindings.fields` in manifest |
| Vector3 (as "x,y,z") | `component_bindings.fields` in manifest |
| Reference to another Component | `WireComponents()` in Initialize() |
| Reference to a GameObject | `WireComponents()` in Initialize() |

### Never do this
```csharp
// BAD — This is the pattern the MISSING SCRIPT replaces.
// Don't put hot-update MonoBehaviours on prefab GameObjects in the editor
// and expect them to work in IL2CPP builds.
// Remove them from the prefab and declare via component_bindings instead.
```

---

## 4. CRITICAL: Generic Type Restrictions in IL2CPP

### Root cause
IL2CPP generates code for generic types at **compile time** (AOT). When a generic
container is used with a hot-update DLL type as the type parameter, no code was
generated — the method simply doesn't exist in the binary.

### Symptom
```
MissingMethodException: Dictionary`2<UnityEngine.Transform, MyGame.TransformState>::set_Item
```
The app crashes on the first use of the generic method.

### Types that cause MissingMethodException
- `Dictionary<AnyType, HotUpdateType>`
- `Dictionary<HotUpdateType, AnyType>`
- `List<HotUpdateType>`
- `ValueTuple<HotUpdateType, AnyType>`
- Any generic with a hot-update DLL type as a parameter, called from AOT-compiled code

### Types that are safe as generic parameters
Anything compiled into the IL2CPP binary: all `UnityEngine.*` types, all `System.*`
primitives, and any type defined in the host's AOT assemblies.

```
Safe:  Transform, Rigidbody, Vector3, Quaternion, Color, float, int, bool, string
Unsafe: Any class/struct defined in your hot-update DLL
```

### Fix: replace generic containers with parallel arrays

```csharp
// BAD
private Dictionary<Transform, TransformState> savedState;
// TransformState is defined in the hot-update DLL → MissingMethodException

// GOOD — use parallel arrays of AOT-native types only
private Transform[]  trackedTransforms;
private Vector3[]    initialPositions;
private Quaternion[] initialRotations;
private Vector3[]    initialScales;
private bool[]       initialActives;

private void CaptureState()
{
    trackedTransforms = root.GetComponentsInChildren<Transform>(true);
    int n = trackedTransforms.Length;
    initialPositions = new Vector3[n];
    initialRotations = new Quaternion[n];
    initialScales    = new Vector3[n];
    initialActives   = new bool[n];
    for (int i = 0; i < n; i++)
    {
        initialPositions[i] = trackedTransforms[i].localPosition;
        initialRotations[i] = trackedTransforms[i].localRotation;
        initialScales[i]    = trackedTransforms[i].localScale;
        initialActives[i]   = trackedTransforms[i].gameObject.activeSelf;
    }
}
```

### Fix: C# tuple deconstruction syntax

```csharp
// BAD — compiles to ValueTuple which needs AOT codegen
(rb.velocity, rb.angularVelocity) = (savedVelocity, savedAngularVelocity);

// GOOD
rb.velocity        = savedVelocity;
rb.angularVelocity = savedAngularVelocity;
```

### Fix: GetComponentsInChildren with hot-update types

```csharp
// BAD — generic call where T is a hot-update type
var controllers = GetComponentsInChildren<MyHotUpdateController>(true);

// GOOD — non-generic overload, then cast
foreach (var c in root.GetComponentsInChildren(typeof(MyHotUpdateController), true))
{
    var ctrl = c as MyHotUpdateController;
    if (ctrl != null) ctrl.enabled = value;
}
```

### When you need ValueTuple with AOT types

If you have a valid use case for `ValueTuple<Vector3, Vector3>` etc. (both params are
AOT-native), add a stub to the host's `AOTGenericReferences.cs` and rebuild the host:

```csharp
// In AOTGenericReferences.RefMethods():
System.ValueTuple<UnityEngine.Vector3, UnityEngine.Vector3> _ =
    new System.ValueTuple<UnityEngine.Vector3, UnityEngine.Vector3>(default, default);
```

---

## 5. World Coordinate Offsets

### Root cause
The host instantiates the game's root prefab under a parent `gameRoot` container
with an arbitrary position in world space. Any hardcoded absolute world coordinate
in game logic is wrong.

### Symptom
A fall-off-floor check like `if (rb.position.y < -1f)` never triggers because the
entire game world is at Y=50 (or whatever the host's gameRoot is at). The player
falls forever without the game restarting.

### Fix: always use relative coordinates

```csharp
// BAD
if (rb.position.y < -1f) { EndGame(); }

// GOOD — record initial position at Start, check relative offset
private float initialY;

private void Start()
{
    initialY = rb != null ? rb.position.y : transform.position.y;
}

private void FixedUpdate()
{
    // Trigger when player has fallen 5 units below their starting position
    if (rb.position.y < initialY - 5f) { EndGame(); }
}
```

**General rule**: never hardcode world-space positions, rotations, or Y-thresholds.
Always compute relative to the object's position at initialization time.

---

## 6. Scene Settings (Fog, Lighting, Skybox)

### Root cause
`RenderSettings` (fog, ambient light, skybox) is global scene state. It is NOT stored
in prefabs or AssetBundles. When the game prefab loads into the host, the host's
render settings are active — your game's original scene lighting is gone.

### Fix A: manifest scene_config (no bundle rebuild needed)

Add to the manifest entry:
```json
"scene_config": {
  "fog_enabled": true,
  "fog_color": "0.678,0.702,0.745,1.0",
  "fog_mode": "Linear",
  "fog_start_distance": 0.0,
  "fog_end_distance": 300.0,
  "fog_density": 0.02
}
```
Find the values in your original scene file:
```bash
grep -A 6 "m_Fog:" Assets/Scenes/YourScene.unity
```

### Fix B: GameSceneConfig component (cleaner, requires bundle rebuild once)

1. In the game project, add the `GameSceneConfig.cs` from the host's Main assembly to
   the game project (reference only — do NOT include it in the hot-update asmdef).
2. Attach `GameSceneConfig` to the root prefab `MyGameRoot` in the editor.
3. Set fog values in the inspector.
4. Rebuild the AssetBundle.

The host's `GameShell` detects and applies it automatically. Fix B takes priority over Fix A.

---

## 7. Cross-Component References Lost on Instantiation

Serialized object references between components (e.g., `CameraFollow.target = Player`)
are stored as GUIDs in the prefab. For hot-update DLL types, these are also unresolvable
in IL2CPP for the same GUID reason as §3.

Even for AOT-native types (`Transform`, `Rigidbody`), the referenced object's GUID
cannot be resolved if the component holding the reference is itself a hot-update type.

### Fix: wire all references in InitializeFromRoot()

```csharp
public void InitializeFromRoot(GameObject gameRoot)
{
    root = gameRoot;
    WireComponents();
    CaptureInitialState();
}

private void WireComponents()
{
    var transforms = root.GetComponentsInChildren<Transform>(true);

    Transform playerT = null;
    foreach (var t in transforms)
        if (t.gameObject.name == "Player") { playerT = t; break; }

    if (playerT == null) return;

    // Rigidbody ref
    var pc = playerT.GetComponent(typeof(PlayerController)) as PlayerController;
    if (pc != null) pc.rb = playerT.GetComponent<Rigidbody>();

    // Cross-component ref
    var ch = playerT.GetComponent(typeof(CollisionHandler)) as CollisionHandler;
    if (ch != null) ch.playerController = pc;

    // Camera target
    foreach (var t in transforms)
        if (t.gameObject.name == "MainCamera")
        {
            var cf = t.GetComponent(typeof(CameraFollow)) as CameraFollow;
            if (cf != null) cf.target = playerT;
        }

    // UI panel GameObject ref
    Transform gameManagerT = null;
    foreach (var t in transforms)
        if (t.gameObject.name == "GameManager") { gameManagerT = t; break; }
    if (gameManagerT != null)
    {
        var gm = gameManagerT.GetComponent(typeof(GameManager)) as GameManager;
        if (gm != null)
            foreach (var t in transforms)
                if (t.gameObject.name == "GameOverPanel")
                { gm.gameOverPanel = t.gameObject; break; }
    }
}
```

---

## 8. EventSystem and AudioListener Conflicts

### Root cause
If the game prefab includes an `EventSystem` or an `AudioListener`, it conflicts
with the host app's existing instances.

### Symptom
```
There can be only one active Event System.
```
UI input may break in the host after the game loads.

### Fix
Remove the `EventSystem` GameObject and any `AudioListener` components from the
game's root prefab before building the AssetBundle. The host provides both.

---

## 9. Tags Must Exist in the Host

### Root cause
`CompareTag("Obstacle")` and `gameObject.tag = "Obstacle"` resolve tags from the
host binary's tag registry, not from the game project's. A tag registered only in
the game project does not exist at runtime.

### Symptom
```
UnityException: Tag: Obstacle is not defined.
```

### Fix
Add every tag the game uses to the **host project's** `Edit → Project Settings → Tags and Layers`,
then rebuild the host. Alternatively, edit `ProjectSettings/TagManager.asset` directly:

```yaml
tags:
- Obstacle
- Collectible
```

---

## 10. Game State Reset Pattern

When the game ends (collision, fall-off, timer) and needs to restart, the correct
pattern is to restore all transforms to their initial captured state and re-enable
movement. Do not reload the scene or re-instantiate the prefab.

```csharp
// Capture initial state after WireComponents() in InitializeFromRoot()
private void CaptureInitialState()
{
    trackedTransforms = root.GetComponentsInChildren<Transform>(true);
    int n = trackedTransforms.Length;
    initialPositions = new Vector3[n];
    initialRotations = new Quaternion[n];
    // ... fill arrays
    trackedBodies = root.GetComponentsInChildren<Rigidbody>(true);
    // ... fill velocity arrays
}

private void RestoreInitialState()
{
    for (int i = 0; i < trackedTransforms.Length; i++)
    {
        if (trackedTransforms[i] == null) continue;
        trackedTransforms[i].localPosition = initialPositions[i];
        trackedTransforms[i].localRotation = initialRotations[i];
        trackedTransforms[i].gameObject.SetActive(initialActives[i]);
    }
    for (int i = 0; i < trackedBodies.Length; i++)
    {
        if (trackedBodies[i] == null) continue;
        trackedBodies[i].velocity        = initialVelocities[i];
        trackedBodies[i].angularVelocity = initialAngularVelocities[i];
        trackedBodies[i].Sleep();
    }
}

public void ResetRun()
{
    RestoreInitialState();
    SetRunning(true);
}
```

---

## 11. Building and Deploying

### Build the DLL

```
HybridCLR → Generate → All
File → Build Settings → Build  (select target platform)
```

The hot-update DLL is output to:
```
HybridCLRData/HotUpdateDlls/StandaloneOSX/mygame.dll
```

Copy it to the server:
```bash
cp HybridCLRData/HotUpdateDlls/StandaloneOSX/mygame.dll \
   /path/to/ProtoApp/Server/games/MyGame/mygame.dll
```

### Build the AssetBundle

Create an editor script:
```csharp
[MenuItem("Tools/MyGame/Build Bundle")]
public static void Build()
{
    var prefabPath = "Assets/Scripts/Games/MyGame/MyGameRoot.prefab";
    var importer = AssetImporter.GetAtPath(prefabPath);
    importer.assetBundleName = "mygame_content";

    var outputDir = "/path/to/ProtoApp/Server/games/MyGame/bundles/StandaloneOSX";
    Directory.CreateDirectory(outputDir);
    BuildPipeline.BuildAssetBundles(outputDir,
        BuildAssetBundleOptions.None,
        BuildTarget.StandaloneOSX);
}
```

### When to rebuild what

| Change | Requires |
|---|---|
| Game logic, MonoBehaviour code | DLL rebuild + deploy |
| Prefab structure, added/removed GameObjects | Bundle rebuild + deploy |
| New inspector field values for AOT components | Bundle rebuild + deploy |
| Fog/scene settings | Manifest edit only (if using scene_config) |
| New tag used in game | Host rebuild (add tag to TagManager) + DLL rebuild |
| New generic type with AOT-native params | Host rebuild (AOTGenericReferences) |
| New generic type with hot-update params | Refactor to parallel arrays — not fixable |

---

## 12. Complete Example: Coin Collector

A top-down arena game. The player (sphere) rolls around with WASD and collects 5 coins
placed around a flat platform. Collect all 5 to win. Roll off the edge and the round resets.

This example deliberately covers every constraint in this guide:

| Constraint | Where it appears |
|---|---|
| Missing scripts — use component_bindings | All 5 MonoBehaviours declared in manifest |
| Generic type restriction — parallel arrays | CoinCollectorController state capture |
| World coordinate offset — relative Y | CoinCollectorPlayer fall detection |
| Cross-component wiring | WireComponents() wires Rigidbody, manager refs, UI |
| Tag must exist in host | `Coin` tag on Coin_0 … Coin_4 prefab objects |
| No EventSystem in prefab | Canvas placed without EventSystem |
| Restore state on reset | CaptureInitialState / RestoreInitialState |

---

### Prefab hierarchy

Build this in the **game project** and assign assetBundleName `coincollector_content`.

```
CoinCollectorRoot              (empty — this is the root_prefab)
├── Player                     (Sphere mesh, Rigidbody, SphereCollider)
├── Coin_0                     (Sphere mesh, SphereCollider isTrigger=true, tag="Coin")
├── Coin_1                     (same)
├── Coin_2                     (same)
├── Coin_3                     (same)
├── Coin_4                     (same)
├── Floor                      (Plane mesh, MeshCollider)
├── GameManager                (empty GameObject)
├── WinPanel                   (inactive UI Panel — child of Canvas)
└── Canvas                     (Screen Space Overlay, NO EventSystem, NO AudioListener)
    └── Text (Legacy)          (shows "Coins: 0 / 5")
```

Do NOT attach any hot-update MonoBehaviours in the editor. They will all be missing scripts
in the build. The manifest component_bindings adds them at runtime.

---

### Manifest entry

```json
{
  "id": "coincollector",
  "name": "Coin Collector",
  "entry_class": "CoinCollector.CoinCollectorGame",
  "root_prefab": "CoinCollectorRoot",
  "dlls": [{
    "id": "coincollector_dll",
    "assembly_name": "coincollector",
    "url": "games/CoinCollector/coincollector.dll",
    "load_once": true
  }],
  "asset_bundles": [{
    "url": "games/CoinCollector/bundles/StandaloneOSX/coincollector_content",
    "root_prefab": "CoinCollectorRoot"
  }],
  "component_bindings": [
    {
      "game_object": "Player",
      "type": "CoinCollector.CoinCollectorPlayer",
      "fields": [{ "name": "speed", "value": "8" }]
    },
    { "game_object": "GameManager", "type": "CoinCollector.CoinCollectorManager" },
    { "game_object": "Coin_0",      "type": "CoinCollector.CoinBehaviour" },
    { "game_object": "Coin_1",      "type": "CoinCollector.CoinBehaviour" },
    { "game_object": "Coin_2",      "type": "CoinCollector.CoinBehaviour" },
    { "game_object": "Coin_3",      "type": "CoinCollector.CoinBehaviour" },
    { "game_object": "Coin_4",      "type": "CoinCollector.CoinBehaviour" },
    { "game_object": "Text (Legacy)", "type": "CoinCollector.CoinScoreDisplay" }
  ]
}
```

---

### 1. CoinCollectorGame.cs — IGame entry point

```csharp
// Assembly: coincollector (hot-update asmdef)
namespace CoinCollector
{
    public sealed class CoinCollectorGame : IGame
    {
        private CoinCollectorController controller;
        private bool isActive;

        public string GetGameName() => "Coin Collector";

        public void Initialize()
        {
            var root = GameRuntimeBridge.CurrentGameRoot;

            // CoinCollectorController is an AOT-safe MonoBehaviour we add ourselves.
            // It is NOT in component_bindings because it has no fields to configure
            // and we want Initialize() to own its lifecycle.
            controller = root.GetComponentInChildren(typeof(CoinCollectorController), true)
                         as CoinCollectorController;
            if (controller == null)
                controller = root.AddComponent(typeof(CoinCollectorController))
                             as CoinCollectorController;

            controller.InitializeFromRoot(root);
        }

        public void StartGame()  { isActive = true;  controller?.SetRunning(true);  }
        public void EndGame()    { isActive = false; controller?.SetRunning(false); }
        public void UpdateGame() { }                 // physics-driven, no per-frame work needed
        public bool IsGameActive() => isActive;
    }
}
```

---

### 2. CoinCollectorController.cs — master controller

Owns state capture, reset, and component wiring. Uses parallel arrays — no generics
with hot-update types.

```csharp
namespace CoinCollector
{
    public sealed class CoinCollectorController : MonoBehaviour
    {
        // ── parallel arrays for full scene reset (AOT-native types only) ──────────
        private Transform[]  trackedTransforms;
        private Vector3[]    initialLocalPositions;
        private Quaternion[] initialLocalRotations;
        private bool[]       initialActives;
        private Rigidbody[]  trackedBodies;
        private Vector3[]    initialVelocities;
        private Vector3[]    initialAngularVelocities;

        private GameObject root;
        private bool       running;

        // ── called by CoinCollectorGame.Initialize() ──────────────────────────────
        public void InitializeFromRoot(GameObject gameRoot)
        {
            root = gameRoot;
            WireComponents();      // cross-refs only — AddComponent already done by host
            CaptureInitialState(); // snapshot every transform + rigidbody
        }

        // ── wire cross-component object references ────────────────────────────────
        // component_bindings adds each script; WireComponents sets their object fields.
        private void WireComponents()
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);

            Transform playerT      = null;
            Transform gameManagerT = null;
            Transform textT        = null;
            GameObject winPanel    = null;

            foreach (var t in transforms)
            {
                switch (t.gameObject.name)
                {
                    case "Player":       playerT      = t; break;
                    case "GameManager":  gameManagerT = t; break;
                    case "Text (Legacy)": textT       = t; break;
                    case "WinPanel":     winPanel     = t.gameObject; break;
                }
            }

            // Wire Rigidbody on player script
            if (playerT != null)
            {
                var player = playerT.GetComponent(typeof(CoinCollectorPlayer))
                             as CoinCollectorPlayer;
                if (player != null)
                    player.rb = playerT.GetComponent<Rigidbody>();
            }

            // Wire manager references
            CoinCollectorManager manager = null;
            if (gameManagerT != null)
            {
                manager = gameManagerT.GetComponent(typeof(CoinCollectorManager))
                          as CoinCollectorManager;
                if (manager != null)
                {
                    manager.controller = this;
                    manager.winPanel   = winPanel;
                }
            }

            // Wire manager ref into every CoinBehaviour
            if (manager != null)
            {
                foreach (var t in transforms)
                {
                    var coin = t.GetComponent(typeof(CoinBehaviour)) as CoinBehaviour;
                    if (coin != null) coin.manager = manager;
                }
            }

            // Wire score display
            if (textT != null)
            {
                var display = textT.GetComponent(typeof(CoinScoreDisplay))
                              as CoinScoreDisplay;
                if (display != null)
                    display.scoreText = textT.GetComponent<UnityEngine.UI.Text>();
            }
        }

        // ── snapshot ──────────────────────────────────────────────────────────────
        private void CaptureInitialState()
        {
            trackedTransforms = root.GetComponentsInChildren<Transform>(true);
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

            trackedBodies          = root.GetComponentsInChildren<Rigidbody>(true);
            int rb = trackedBodies.Length;
            initialVelocities        = new Vector3[rb];
            initialAngularVelocities = new Vector3[rb];
            // bodies start at rest — arrays are already zero-initialised
        }

        // ── restore and restart ───────────────────────────────────────────────────
        public void ResetGame()
        {
            for (int i = 0; i < trackedTransforms.Length; i++)
            {
                if (trackedTransforms[i] == null) continue;
                trackedTransforms[i].localPosition = initialLocalPositions[i];
                trackedTransforms[i].localRotation = initialLocalRotations[i];
                trackedTransforms[i].gameObject.SetActive(initialActives[i]);
            }
            for (int i = 0; i < trackedBodies.Length; i++)
            {
                if (trackedBodies[i] == null) continue;
                trackedBodies[i].velocity        = initialVelocities[i];        // Vector3.zero
                trackedBodies[i].angularVelocity = initialAngularVelocities[i]; // Vector3.zero
                trackedBodies[i].Sleep();
            }

            // Reset manager coin count
            var gm = root.GetComponentInChildren(typeof(CoinCollectorManager), true)
                     as CoinCollectorManager;
            gm?.ResetCoins();

            SetRunning(true);
        }

        public void SetRunning(bool value)
        {
            running = value;
            // Freeze/unfreeze player rigidbody
            foreach (var rb2 in trackedBodies)
            {
                if (rb2 == null) continue;
                rb2.isKinematic = !value;
            }
        }
    }
}
```

---

### 3. CoinCollectorPlayer.cs — WASD movement + fall detection

Demonstrates §5 (relative Y) and §3 (Rigidbody wired, not serialized).

```csharp
namespace CoinCollector
{
    public sealed class CoinCollectorPlayer : MonoBehaviour
    {
        public float   speed = 8f;
        public Rigidbody rb;          // set by WireComponents(), NOT in the prefab

        private float initialY;       // world Y at spawn — used for fall detection (§5)

        private void Start()
        {
            // Record world-space Y so fall detection works regardless of where
            // the host placed the gameRoot container in world space.
            initialY = rb != null ? rb.position.y : transform.position.y;
        }

        private void FixedUpdate()
        {
            if (rb == null) return;

            float h = Input.GetAxis("Horizontal");
            float v = Input.GetAxis("Vertical");
            rb.AddForce(new Vector3(h, 0f, v) * speed, ForceMode.VelocityChange);

            // Relative fall check — absolute "y < -1" would break in a hosted scene
            if (rb.position.y < initialY - 4f)
            {
                var mgr = FindObjectOfType(typeof(CoinCollectorManager))
                          as CoinCollectorManager;
                mgr?.TriggerFallReset();
            }
        }
    }
}
```

---

### 4. CoinBehaviour.cs — coin collection trigger

`OnTriggerEnter` fires correctly on runtime-added MonoBehaviours. The `manager`
reference is set by `WireComponents()` — not FindObjectOfType — to avoid a search
every frame.

```csharp
namespace CoinCollector
{
    public sealed class CoinBehaviour : MonoBehaviour
    {
        public CoinCollectorManager manager;  // wired by WireComponents()

        private void OnTriggerEnter(Collider other)
        {
            // Tag "Coin" must be registered in the HOST project's TagManager
            if (!gameObject.CompareTag("Coin")) return;
            if (!other.gameObject.CompareTag("Player")) return;

            gameObject.SetActive(false);
            manager?.OnCoinCollected();
        }
    }
}
```

> Tags `Coin` and `Player` must both be added to the host project's
> `Edit → Project Settings → Tags and Layers` before building the host binary.

---

### 5. CoinCollectorManager.cs — win condition

```csharp
namespace CoinCollector
{
    public sealed class CoinCollectorManager : MonoBehaviour
    {
        public CoinCollectorController controller;  // wired by WireComponents()
        public GameObject              winPanel;    // wired by WireComponents()

        private int coinsCollected;
        private int totalCoins = 5;

        public void ResetCoins()
        {
            coinsCollected = 0;
            if (winPanel != null) winPanel.SetActive(false);
        }

        public void OnCoinCollected()
        {
            coinsCollected++;
            if (coinsCollected >= totalCoins)
                StartCoroutine(WinSequence());
        }

        public void TriggerFallReset()
        {
            StartCoroutine(DelayedReset(0.5f));
        }

        private System.Collections.IEnumerator WinSequence()
        {
            if (winPanel != null) winPanel.SetActive(true);
            yield return new UnityEngine.WaitForSeconds(2f);
            controller?.ResetGame();
        }

        private System.Collections.IEnumerator DelayedReset(float delay)
        {
            yield return new UnityEngine.WaitForSeconds(delay);
            controller?.ResetGame();
        }
    }
}
```

---

### 6. CoinScoreDisplay.cs — HUD text

```csharp
namespace CoinCollector
{
    public sealed class CoinScoreDisplay : MonoBehaviour
    {
        public UnityEngine.UI.Text scoreText;  // wired by WireComponents()

        private CoinCollectorManager manager;

        private void Start()
        {
            // Find manager after WireComponents has run
            manager = FindObjectOfType(typeof(CoinCollectorManager))
                      as CoinCollectorManager;
        }

        private void Update()
        {
            if (scoreText == null || manager == null) return;
            scoreText.text = "Coins: " + manager.coinsCollected + " / " + manager.totalCoins;
        }
    }
}
```

Make `coinsCollected` and `totalCoins` on `CoinCollectorManager` `public` (or `internal`)
so `CoinScoreDisplay` can read them.

---

### Building and deploying

```bash
# From the game project — build DLL
# HybridCLR → Generate → All
# File → Build Settings → Build

cp HybridCLRData/HotUpdateDlls/StandaloneOSX/coincollector.dll \
   /path/to/ProtoApp/Server/games/CoinCollector/coincollector.dll

# Build AssetBundle (editor script)
BuildPipeline.BuildAssetBundles(
    "/path/to/ProtoApp/Server/games/CoinCollector/bundles/StandaloneOSX",
    BuildAssetBundleOptions.None,
    BuildTarget.StandaloneOSX);
```

Server layout after deploy:
```
Server/
  manifest.json
  games/
    CoinCollector/
      coincollector.dll
      bundles/
        StandaloneOSX/
          coincollector_content
```

---

## 13. Quick Reference Checklist

Before deploying a new game, verify each item:

- [ ] All hot-update MonoBehaviours declared in `component_bindings` in manifest
- [ ] Primitive field values set in `fields` array (speeds, forces, offsets)
- [ ] Cross-component references wired in `WireComponents()` / `InitializeFromRoot()`
- [ ] No `Dictionary<T, HotUpdateType>` or `List<HotUpdateType>` in the codebase
- [ ] No C# tuple deconstruction `(a, b) = (x, y)` — use separate assignments
- [ ] No `GetComponentsInChildren<HotUpdateType>()` — use `typeof()` overload
- [ ] Fall/boundary checks use relative coordinates (record `initialY` in Start)
- [ ] `EventSystem` and `AudioListener` removed from the root prefab
- [ ] All tags used by the game added to the HOST project's TagManager
- [ ] `scene_config` added to manifest (or `GameSceneConfig` on prefab) for fog/lighting
- [ ] `GameOverPanel` / end-screen GameObjects wired in `WireComponents()`
- [ ] DLL deployed to `Server/games/MyGame/mygame.dll`
- [ ] AssetBundle deployed to `Server/games/MyGame/bundles/StandaloneOSX/mygame_content`
- [ ] Server running: `cd Server && python3 -m http.server 8000`

---

## 14. FAQ

**Q: Game loads, no errors, but the player doesn't move and scripts don't run.**
All hot-update MonoBehaviours on the prefab are missing at runtime. Check the log:
`The referenced script (MyGame.PlayerController) on this Behaviour is missing!`
Every MonoBehaviour from your hot-update DLL that was attached in the Unity editor
will be a ghost. Fix: declare them all in `component_bindings` in the manifest so
`GameShell` attaches them at runtime via `AddComponent`.

---

**Q: Scripts run now but camera doesn't follow the player / score doesn't update /
end screen never appears.**
These are cross-component object references (`cameraScript.player`, `hud.scoreText`,
`gameManager.endPanel`). They can't be set through `component_bindings`. Wire every
cross-reference by name in `WireComponents()` inside `InitializeFromRoot()`.

---

**Q: `MissingMethodException` on first use of a Dictionary or List.**
The container type parameter is a class from your hot-update DLL. IL2CPP has no compiled
code for that generic combination. Replace with parallel arrays — one `Transform[]` for
the keys, one `Vector3[]` for the values, etc. (§4).

---

**Q: Player falls through the floor and the game never resets.**
The fall detection uses a hardcoded world Y threshold (`y < -1f`) that no longer applies
because the host placed the game at a different Y position. Record `initialY` in `Start()`,
then check `rb.position.y < initialY - 5f` (§5).

---

**Q: The game runs but has no fog even though the original scene had fog.**
`RenderSettings.fog` is scene state, not prefab state. Add a `scene_config` block to the
manifest entry, or attach a `GameSceneConfig` component to the root prefab (§6).
Get the original values with: `grep -A 10 "m_Fog:" Assets/Scenes/YourScene.unity`

---

**Q: `UnityException: Tag: SomeTag is not defined` at runtime.**
The tag is registered in the game project but not in the host binary. Add it to the
HOST project's `Edit → Project Settings → Tags and Layers` and rebuild the host. (§9)

---

**Q: C# tuple assignment compiles fine but crashes with `MissingMethodException`
at runtime.**
Tuple syntax `(a, b) = (x, y)` compiles to `System.ValueTuple<T1,T2>` which needs AOT
code generation. Replace with two explicit assignments:
```csharp
a = x;
b = y;
```
(§4)

---

**Q: `GetComponentsInChildren<MyScript>()` throws `MissingMethodException`.**
The generic overload needs AOT codegen for your hot-update type. Use the non-generic
overload instead:
```csharp
foreach (var c in root.GetComponentsInChildren(typeof(MyScript), true))
    (c as MyScript)?.DoSomething();
```

---

**Q: I changed a public field value in the Unity inspector (prefab), but after
loading via hot-update the value is back to the code default.**
Because the MonoBehaviour is added at runtime via `AddComponent`, it starts with code
defaults — the inspector values stored in the prefab are never applied. Put the
correct values in `component_bindings.fields` in the manifest instead.

---

**Q: There can be only one active Event System / multiple AudioListeners warning.**
The game prefab contains an `EventSystem` and/or a Camera with `AudioListener`.
Remove them from the prefab. The host provides both. Rebuild the AssetBundle after.

---

**Q: Player/camera/UI was working in a Play Mode test inside the game project
but breaks in the built host app.**
In the editor you can get away with serialized GUID references and AOT shortcuts.
The IL2CPP build enforces all of the above constraints. Always test by building the
DLL + bundle and loading them in a built (not editor) host app before calling it done.

---

**Q: The game resets but the player starts at the wrong position after restart.**
`CaptureInitialState()` must be called AFTER `WireComponents()` in `InitializeFromRoot()`.
If you capture before wiring, some components (and their transforms) may not be in the
hierarchy yet. Also make sure you are restoring `localPosition` / `localRotation`, not
world-space values.

---

**Q: I updated game code. Do I need to rebuild the host?**
Only if your change requires:
- A new tag in TagManager
- A new AOT generic stub in `AOTGenericReferences.cs`
- A new type in the host's AOT assemblies

For pure game logic changes, rebuild the DLL and redeploy — no host rebuild needed.
