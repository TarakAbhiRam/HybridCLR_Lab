# Hot-Update Demo — Full Roadmap & Prompt Context

> **How to use this file**: Paste this + `/.github/agents/hybridclr-game-dev.agent.md`
> into any model as context before generating code for any of the features below.
> The agent file contains all HybridCLR rules, GameShell call order, manifest schema,
> and full component-bindings / wiring patterns.

---

## Project Overview

**Unity 2022.3 + HybridCLR IL2CPP** — macOS standalone host app that loads mini-games
as hot-update DLLs + AssetBundles at runtime from `http://localhost:8000/`.

The host binary **never changes** between demo beats. Everything is swapped via two fields
in `Server/manifest.json`: `entry_class` and `url`. `assembly_name` is always the asmdef name
(e.g. `"ballbounce"`, `"clicker"`) regardless of which version is active.

All MonoBehaviours are added at runtime via `component_bindings` — never attached in the Unity editor.

### Completed demo arc

| Beat | DLL | Story |
|---|---|---|
| 1 | `ballbounce_faulty.dll` | Ball freezes at 5s — simulates a broken prod release |
| 2 | `ballbounce_v1.dll` | Stable physics restored — "hot patch, no store submission" |
| 3 | `ballbounce_v2.dll` | Improved controller, new feel — "feature rollout without rebuild" |

---

## Feature 1 — Clicker 3D Revamp ⏳ Next

**Demo story**: *"We can completely overhaul a game's visuals and feel — not just patch bugs — purely through a DLL swap."*

### What changes

| | Clicker v1 (current) | Clicker v2 (target) |
|---|---|---|
| Visual | Flat 2D screen-space panel | 3D physics objects filling the screen |
| Click action | Score++ only | Score++ **and** spawns a physics object |
| Objects | None | Sphere / Cube / Capsule cycling, random colors |
| Floor | None | Plane primitive created in code; pile accumulates |
| Extra button | None | CLEAR — destroys pile, score stays |

### New files (both in `Assets/Scripts/Games/Clicker/`)

**`ClickerV2Game.cs`**
```
namespace Clicker
sealed class ClickerV2Game : IGame

Initialize():
  root = GameRuntimeBridge.CurrentGameRoot  (throw if null)
  controller = root.GetComponentsInChildren(typeof(ClickerV2Controller), true)[0]
               as ClickerV2Controller
  controller.SetupFromRoot(root)

StartGame():
  isActive = true
  controller.StartSession()

UpdateGame():
  if (!isActive) return   // all logic via button callbacks

EndGame():
  isActive = false
  controller.EndSession()
```

**`ClickerV2Controller.cs`**
```
namespace Clicker
sealed class ClickerV2Controller : MonoBehaviour

Fields:
  GameObject[]           spawnedObjects  // [300] fixed — no List<T>
  int                    spawnCount
  int                    score
  bool                   running
  GameObject             rootRef
  Canvas                 canvas
  UnityEngine.UI.Text    scoreText
  UnityEngine.UI.Button  clickButton
  UnityEngine.UI.Button  clearButton
  GameObject             floorPlane

SetupFromRoot(root):
  Build Canvas (ScreenSpaceOverlay, sortingOrder=500)
    Score label — top-center
    CLICK button — center, blue
    CLEAR button — bottom-center, smaller, grey
  Create floor: CreatePrimitive(Plane), parent to root, localPos=(0,-0.5,0),
                localScale=(3,1,3), grey material, no Rigidbody

StartSession():
  running=true; score=0; spawnedObjects=new GameObject[300]; spawnCount=0
  UpdateScoreText(); canvas.SetActive(true)

EndSession():
  running=false; DestroyAllSpawned()
  RemoveAllListeners(); Destroy(canvas.go); Destroy(floorPlane)

SpawnObject():
  shape = spawnCount%3 → 0=Sphere 1=Cube 2=Capsule
  go = CreatePrimitive(shape), parent to rootRef
  localPosition = (Random(-1.2,1.2), 5+Random(0,2), Random(-0.5,0.5))
  Rigidbody: gravity=true, mass=1, interpolation=Interpolate
  PhysicMaterial: bounciness=0.55, bounceCombine=Maximum, frictionCombine=Minimum
  color = palette[spawnCount%6]
  rb.AddForce(Vector3(Random(-2,2),0,0), ForceMode.Impulse)
  spawnedObjects[spawnCount++] = go

Color palette (index%6):
  0=(1.00,0.27,0.27) 1=(0.27,0.78,0.40) 2=(0.25,0.60,1.00)
  3=(1.00,0.82,0.18) 4=(0.85,0.27,1.00) 5=(1.00,0.55,0.15)
```

### Manifest changes

```json
"entry_class": "Clicker.ClickerV2Game",
"url": "games/Clicker/clicker_v2.dll",
"component_bindings": [
  { "game_object": "ClickerRoot", "type": "Clicker.ClickerV2Controller" }
]
```
`assembly_name` stays `"clicker"`. Roll back: `entry_class → "Clicker.ClickerGame"`, `url → "games/Clicker/clicker.dll"`, remove `component_bindings`.

### Build steps
1. Add `ClickerV2Game.cs` + `ClickerV2Controller.cs` to `Assets/Scripts/Games/Clicker/`
2. HybridCLR → Generate → All
3. Build macOS target
4. `cp ScriptAssemblies/clicker.dll Server/games/Clicker/clicker_v2.dll`
5. Update manifest, restart server, relaunch app

### HybridCLR rules applied
- RULE 1: `ClickerV2Controller` in `component_bindings`, never attached in editor
- RULE 2: `GameObject[]` fixed array, no `List<HotUpdateType>`
- RULE 4: `GetComponentsInChildren(typeof(...))` + manual cast
- RULE 7: `EventSystem.current == null` guard before creating one

---

## Feature 2 — Shared Library Cross-Game Update 🔜

**Demo story**: *"One DLL update changes behaviour across multiple games simultaneously — shared logic lives outside any single game."*

### What it proves

Hot-updating a shared `HotUpdate.asmdef` DLL cascades into both BallBounce and Clicker
(or any game that depends on it). The host binary and game-specific DLLs are untouched.

### Architecture

```
HotUpdate.asmdef  ← shared hot-update assembly
  SharedPhysicsUtils.cs   — e.g. gravity scale, bounce constants
  SharedScoreFormatter.cs — e.g. score display format

ballbounce.asmdef depends on HotUpdate
clicker.asmdef   depends on HotUpdate
```

Both game asmdefs add `"HotUpdate"` to their `references` array. The shared DLL is listed
in the manifest `metadata_dlls` (loaded first, before game DLL):

```json
"metadata_dlls": [
  { "assembly_name": "HotUpdate", "url": "shared/hotupdate.dll" }
]
```

AssemblyManager loads `HotUpdate` first; then the game DLL finds it already in AppDomain.

### Demo flow
1. Both games reference a shared constant (e.g. `SharedConfig.GravityScale = 1.0f`)
2. Hot-update `HotUpdate.dll` → `GravityScale = 2.5f`
3. Both games immediately feel heavier — one DLL change, two games affected

### Key constraints
- Shared DLL must be loaded **before** game DLLs — order matters in `AssemblyManager`
- `HotUpdate.asmdef` must be listed in `HybridCLR → Settings → Hot Update Assemblies`
- AOT generic stubs in `AOTGenericReferences.cs` may need to be regenerated if shared DLL
  introduces new generic instantiations used from AOT paths

### Files to create
- `Assets/Scripts/HotUpdate/SharedConfig.cs` — simple static class, shared constants
- `Assets/Scripts/HotUpdate/HotUpdate.asmdef` — no editor platform, references Main
- Update `ballbounce.asmdef` + `clicker.asmdef` references to add `"HotUpdate"`
- `Server/shared/hotupdate.dll` — built from HotUpdate.asmdef
- Manifest: add `metadata_dlls` entry to games that use it

---

## Feature 3 — Permissions Demo (macOS Camera) 🔜

**Demo story**: *"Hot-update can request platform permissions and activate hardware at runtime — capabilities that didn't exist in the original shipped binary."*

### Demo flow
| Version | What happens |
|---|---|
| v1 (basic) | Launches a plain screen with a label: `"Camera: not requested"`. Debug log only. |
| v2 (camera) | On start, requests macOS camera permission. If granted, activates `WebCamTexture`, displays live feed on a `RawImage`. Label updates to `"Camera: active"`. |

### Architecture notes

- `WebCamTexture` is an AOT Unity type — safe to use from hot-update DLL
- macOS camera permission is requested via `Application.RequestUserAuthorization(UserAuthorization.WebCam)`
- This is a **coroutine** — but Unity coroutines from hot-update code must be started on
  an AOT MonoBehaviour. Use a thin AOT wrapper (e.g. a `CoroutineRunner` component on the
  host) or call `StartCoroutine` from the `ClickerV2Controller` MonoBehaviour itself
- **Important**: C# `yield return` inside a `try/catch` block is **not allowed** in Unity.
  Put the yield outside any catch (see user memory: csharp-coroutine-gotchas)
- macOS entitlements: `Info.plist` needs `NSCameraUsageDescription`. This must be in the
  **host build** — it cannot be hot-updated. Set it once during the initial host build.
  `ProjectSettings → Player → macOS → Camera Usage Description`

### Files to create (new game or new version of existing game)
- `Assets/Scripts/Games/CameraDemo/CameraDemoGame.cs` — IGame entry
- `Assets/Scripts/Games/CameraDemo/CameraDemoController.cs` — MonoBehaviour, handles WebCamTexture
- `Assets/Scripts/Games/CameraDemo/camerademo.asmdef`
- Prefab: `CameraDemoRoot` — RawImage for camera feed, Text label
- `Server/games/CameraDemo/camerademo_v1.dll` — basic label only
- `Server/games/CameraDemo/camerademo_v2.dll` — camera feed

### HybridCLR constraints
- RULE 1: `CameraDemoController` in `component_bindings`
- RULE 2: No generic containers with hot-update type params
- Coroutine yielding: do not yield inside try/catch — split into separate method sections
- `AsyncOperation` from `RequestUserAuthorization` is AOT-safe

---

## Feature 4 — Server Management Dashboard 🔜 (Owner: free time)

**Demo story**: *"Changing which version runs takes one click on a web dashboard — no JSON editing mid-presentation."*

### What it is

A static `admin.html` page served by the same Python server. Shows each game with a
version dropdown. "Deploy" button writes a new `manifest.json` and returns success.

### Minimal implementation (~1 day)

**Python side** — add two routes to a tiny Flask/http.server extension:
```
GET  /admin/state      → returns current manifest.json
POST /admin/deploy     → body: { game_id, entry_class, url, assembly_name }
                         writes manifest.json, returns 200
```

**HTML/JS side** — `Server/admin.html`:
- On load: fetch `/admin/state`, render per-game dropdowns
- Dropdowns populated from known versions (hardcoded per game — no DB needed for prototype)
- "Deploy" button: POST to `/admin/deploy`, show success toast

### Version registry (hardcoded in admin.html for prototype)

```js
const VERSIONS = {
  ballbounce: [
    { label: "v1 (stable)",  entry: "BallBounce.BallBounceGame",        url: "games/BallBounce/ballbounce_v1.dll" },
    { label: "faulty",       entry: "BallBounce.BallBounceFaultyGame",   url: "games/BallBounce/ballbounce_faulty.dll" },
    { label: "v2",           entry: "BallBounceV2.BallBounceV2Game",     url: "games/BallBounce/ballbounce_v2.dll" }
  ],
  clicker: [
    { label: "v1 (flat UI)", entry: "Clicker.ClickerGame",              url: "games/Clicker/clicker.dll" },
    { label: "v2 (3D)",      entry: "Clicker.ClickerV2Game",            url: "games/Clicker/clicker_v2.dll" }
  ]
}
```

`assembly_name` is always the game id (= asmdef name) — dashboard never changes it.

### Upgrade path (post-prototype)
- Replace hardcoded `VERSIONS` with a `versions_registry.json` on the server
- Add drag-and-drop DLL upload → server saves to `Server/games/<id>/` and registers automatically
- Ollama integration: describe a change in natural language → AI writes a patch note label

---

## Current Active Files Summary

```
Assets/Scripts/Games/BallBounce/
  BallBounceV2Game.cs        ← ACTIVE (v2 compiles here)
  BallBounceV2Controller.cs  ← ACTIVE
  BallBouncePrefabResolver.cs
  BallBounceContract.cs
  ballbounce.asmdef

Assets/Scripts/Games/Clicker/
  ClickerGame.cs             ← ACTIVE (v1)
  ClickerPrefabResolver.cs
  ClickerContract.cs
  clicker.asmdef
  (ClickerV2Game.cs + ClickerV2Controller.cs to be added for Feature 1)

Assets/Scripts/Games/Legacy/Ballbounce/
  v1/                        BallBounceGame.cs + Controller  (#if false)
  ballbounce_faulty/         BallBounceFaultyGame.cs + Controller  (#if false)

Server/games/BallBounce/
  ballbounce_v1.dll          ✅ exists
  ballbounce_faulty.dll      ✅ exists
  ballbounce_v2.dll          ❌ needs build after current code compiles

Server/games/Clicker/
  clicker.dll                ✅ exists (v1)
  clicker_v2.dll             ❌ needs build (Feature 1)
```

---

## Manifest Quick-Reference

### Switch BallBounce version (2 fields only)

| Version | `entry_class` | `url` |
|---|---|---|
| v1 | `BallBounce.BallBounceGame` | `games/BallBounce/ballbounce_v1.dll` |
| faulty | `BallBounce.BallBounceFaultyGame` | `games/BallBounce/ballbounce_faulty.dll` |
| v2 | `BallBounceV2.BallBounceV2Game` | `games/BallBounce/ballbounce_v2.dll` |

`assembly_name` is always `"ballbounce"`.

### Switch Clicker version

| Version | `entry_class` | `url` |
|---|---|---|
| v1 | `Clicker.ClickerGame` | `games/Clicker/clicker.dll` |
| v2 | `Clicker.ClickerV2Game` | `games/Clicker/clicker_v2.dll` |

`assembly_name` is always `"clicker"`. v2 also needs `component_bindings` (see Feature 1 above).
