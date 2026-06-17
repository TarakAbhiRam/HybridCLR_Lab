# Brackey Tutorial Runner — HybridCLR Mini-Game Integration Guide

This guide is written specifically for an AI agent working on the **brackey_tutorial** Unity project (Unity 2022.3.62f1, endless-runner, `Level01.unity`). It tells you exactly what to change, create, and ship so the game runs as a hot-loaded mini-game inside the Proto_app host.

Read this entirely before touching any file.

---

## 1  What the Host Expects

The host (Proto_app) loads mini-games like this:

1. Fetches `Server/manifest.json` and finds your game entry.
2. Downloads your `.dll` and loads it via `Assembly.Load()` (HybridCLR interprets it at runtime).
3. Downloads your AssetBundle and instantiates the root prefab.
4. Stores the root `GameObject` in `GameRuntimeBridge.CurrentGameRoot`.
5. Calls `IGame.Initialize()` then `IGame.StartGame()`.
6. Calls `IGame.UpdateGame()` every frame (from `GameShell.Update()`).
7. Calls `IGame.EndGame()` when the player presses Escape or returns to the host menu.

**Critical constraint:** The host never reloads a scene for your game. All state resets must happen in-place inside your prefab. `SceneManager.LoadScene` will crash.

---

## 2  What Must Change in Your Existing Code

### 2.1  GameManager.cs — four required changes

**Change 1: Fix the typo.** `ConmpleteLevel` → `CompleteLevel` everywhere (also in EndTrigger.cs).

**Change 2: Replace `Restart()` with in-place `ResetGame()`.**
The current `Restart()` calls `SceneManager.LoadScene(...)`. Replace it with a method that:
- Moves the player `Transform` back to `playerStartPosition` (cache this in `Start()`).
- Zeroes `Rigidbody.velocity` and `angularVelocity`.
- Re-enables `RunnerPlayerController` and `RunnerCollisionHandler`.
- Calls `score.ResetScore()`.
- Hides completion UI.
- Sets `gameHasEnded = false`.

**Change 3: Add `public void ResetGame()`** called from `RunnerGame.Initialize()` on every re-entry.

**Change 4: Wrap everything in `namespace BrackeyRunner`.** Multiple hot-loaded assemblies share the same AppDomain. Two classes named `GameManager` will shadow each other.

### 2.2  Rename all scripts

| Original file       | New file                    | New class                  |
|---------------------|-----------------------------|----------------------------|
| playerscript.cs     | RunnerPlayerController.cs   | RunnerPlayerController     |
| collideScript.cs    | RunnerCollisionHandler.cs   | RunnerCollisionHandler     |
| GameManager.cs      | RunnerGameManager.cs        | RunnerGameManager          |
| FollowPlayer.cs     | RunnerFollowCamera.cs       | RunnerFollowCamera         |
| Score.cs            | RunnerScore.cs              | RunnerScore                |
| EndTrigger.cs       | RunnerEndTrigger.cs         | RunnerEndTrigger           |

Move (do not copy) your existing scripts so old unnamespaced class names are gone from the project.

### 2.3  Camera handling

`FollowPlayer` currently lives on the host scene's `Main Camera`. You cannot own that camera in the mini-game context. Fix: add a child `GameObject` named `GameCamera` inside `BrackeyRunnerRoot` with a `Camera` component + `RunnerFollowCamera` script. Set `Camera.depth = 1` so it renders on top of the host's camera (typically depth 0). Wire the `target` field to the Player transform.

### 2.4  FindObjectOfType calls

`collideScript` and `playerscript` call `FindObjectOfType<GameManager>()` at runtime. Replace all occurrences with `RunnerGameManager.Instance` (a static property set in `Awake()`).

---

## 3  Folder Structure to Create

```
Assets/Scripts/Games/BrackeyRunner/
    brackeyrunner.asmdef
    RunnerGame.cs
    RunnerContract.cs
    RunnerPrefabResolver.cs
    RunnerGameManager.cs
    RunnerPlayerController.cs
    RunnerCollisionHandler.cs
    RunnerFollowCamera.cs
    RunnerScore.cs
    RunnerEndTrigger.cs
    BrackeyRunnerRoot.prefab

Assets/Editor/
    BrackeyRunnerBundleBuilder.cs
```

---

## 4  New Scripts

### brackeyrunner.asmdef

```json
{
    "name": "brackeyrunner",
    "rootNamespace": "BrackeyRunner",
    "references": ["Main"],
    "includePlatforms": ["Editor", "macOSStandalone"],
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

`"references": ["Main"]` is the only host reference you need. It exposes `IGame`, `IGameContract`, `IGamePrefabResolver`, `GameRuntimeBridge`, and `GameManifest`.

### RunnerContract.cs

```csharp
namespace BrackeyRunner
{
    public sealed class RunnerContract : IGameContract
    {
        public string GameId         => "brackeyrunner";
        public string EntryClass     => "BrackeyRunner.RunnerGame";
        public string RootPrefabName => "BrackeyRunnerRoot";
    }
}
```

### RunnerGame.cs

```csharp
using System;
using UnityEngine;

namespace BrackeyRunner
{
    public sealed class RunnerGame : IGame
    {
        private RunnerGameManager gameManager;
        private RunnerPlayerController playerController;
        private bool isActive;

        public string GetGameName() => "Brackey Runner";

        public void Initialize()
        {
            var root = GameRuntimeBridge.CurrentGameRoot;
            if (root == null)
                throw new InvalidOperationException("[RunnerGame] Root prefab not set by host.");

            gameManager = root.GetComponentInChildren<RunnerGameManager>(true);
            if (gameManager == null)
                throw new InvalidOperationException("[RunnerGame] RunnerGameManager not found in prefab hierarchy.");

            playerController = root.GetComponentInChildren<RunnerPlayerController>(true);
            if (playerController == null)
                throw new InvalidOperationException("[RunnerGame] RunnerPlayerController not found in prefab hierarchy.");

            // Clean reset in case this is a re-entry from the host menu
            gameManager.ResetGame();
        }

        public void StartGame()
        {
            isActive = true;
            playerController.enabled = true;
            Debug.Log("[RunnerGame] StartGame called.");
        }

        // Host calls this every frame via GameShell.Update().
        // Physics and input run via the prefab's own MonoBehaviour FixedUpdate/Update.
        public void UpdateGame() { }

        public void EndGame()
        {
            isActive = false;
            playerController.enabled = false;
            gameManager.ResetGame();
            Debug.Log("[RunnerGame] EndGame called by host.");
        }

        public bool IsGameActive() => isActive;
    }
}
```

### RunnerPrefabResolver.cs

```csharp
using System;
using UnityEngine;

namespace BrackeyRunner
{
    public sealed class RunnerPrefabResolver : IGamePrefabResolver
    {
        public GameObject ResolveRootPrefab(AssetBundle assetBundle, GameManifest manifest)
        {
            if (assetBundle == null) return null;
            var name = manifest?.root_prefab ?? "BrackeyRunnerRoot";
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

### RunnerGameManager.cs

```csharp
using System.Collections;
using UnityEngine;

namespace BrackeyRunner
{
    public class RunnerGameManager : MonoBehaviour
    {
        public static RunnerGameManager Instance { get; private set; }

        [SerializeField] private float restartDelay = 1f;
        [SerializeField] private GameObject completeLevelUI;

        // Wire all of these in the prefab Inspector
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Rigidbody playerRigidbody;
        [SerializeField] private RunnerPlayerController playerController;
        [SerializeField] private RunnerCollisionHandler collisionHandler;
        [SerializeField] private RunnerScore score;

        private bool gameHasEnded;
        private Vector3 playerStartPosition;

        private void Awake() { Instance = this; }

        private void Start()
        {
            if (playerTransform != null) playerStartPosition = playerTransform.position;
            if (completeLevelUI != null) completeLevelUI.SetActive(false);
        }

        public void EndGame()
        {
            if (gameHasEnded) return;
            gameHasEnded = true;
            Debug.Log("[RunnerGameManager] Game over.");
            StartCoroutine(RestartAfterDelay());
        }

        private IEnumerator RestartAfterDelay()
        {
            yield return new WaitForSeconds(restartDelay);
            ResetGame();
        }

        // In-place reset — no scene reload
        public void ResetGame()
        {
            gameHasEnded = false;
            if (playerTransform != null) playerTransform.position = playerStartPosition;
            if (playerRigidbody != null)
            {
                playerRigidbody.velocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
            }
            if (playerController != null) playerController.enabled = true;
            if (collisionHandler != null) collisionHandler.enabled = true;
            if (score != null) score.ResetScore();
            if (completeLevelUI != null) completeLevelUI.SetActive(false);
            Debug.Log("[RunnerGameManager] Game reset in-place.");
        }

        // Fixed spelling from original ConmpleteLevel
        public void CompleteLevel()
        {
            Debug.Log("[RunnerGameManager] Level complete!");
            if (completeLevelUI != null) completeLevelUI.SetActive(true);
        }
    }
}
```

### RunnerPlayerController.cs

```csharp
using UnityEngine;

namespace BrackeyRunner
{
    [RequireComponent(typeof(Rigidbody))]
    public class RunnerPlayerController : MonoBehaviour
    {
        [SerializeField] private float forwardForce  = 700f;
        [SerializeField] private float sidewaysForce = 500f;
        [SerializeField] private float fallThreshold = -1f;

        private Rigidbody rb;

        private void Start()
        {
            rb = GetComponent<Rigidbody>();
            rb.AddForce(0, 0, forwardForce * Time.deltaTime);
        }

        private void FixedUpdate()
        {
            rb.AddForce(0, 0, forwardForce * Time.deltaTime);
            if (Input.GetKey(KeyCode.D))
                rb.AddForce(sidewaysForce * Time.deltaTime, 0, 0, ForceMode.VelocityChange);
            if (Input.GetKey(KeyCode.A))
                rb.AddForce(-sidewaysForce * Time.deltaTime, 0, 0, ForceMode.VelocityChange);
            if (transform.position.y < fallThreshold)
                RunnerGameManager.Instance?.EndGame();
        }
    }
}
```

### RunnerCollisionHandler.cs

```csharp
using UnityEngine;

namespace BrackeyRunner
{
    public class RunnerCollisionHandler : MonoBehaviour
    {
        private void OnCollisionEnter(Collision collision)
        {
            if (collision.gameObject.CompareTag("Obstacle"))
            {
                Debug.Log("[RunnerCollisionHandler] Hit obstacle.");
                enabled = false;
                GetComponent<RunnerPlayerController>().enabled = false;
                RunnerGameManager.Instance?.EndGame();
            }
        }
    }
}
```

### RunnerFollowCamera.cs

Attach to the `GameCamera` child inside `BrackeyRunnerRoot`. Do NOT attach to the host's Main Camera.

```csharp
using UnityEngine;

namespace BrackeyRunner
{
    public class RunnerFollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 3f, -6f);

        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = target.position + offset;
        }
    }
}
```

### RunnerScore.cs

```csharp
using UnityEngine;
using UnityEngine.UI;

namespace BrackeyRunner
{
    public class RunnerScore : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Text scoreText;
        [SerializeField] private float scoreOffset = 0f;

        private void Update()
        {
            if (player == null || scoreText == null) return;
            scoreText.text = Mathf.RoundToInt(player.position.z + scoreOffset).ToString();
        }

        public void ResetScore()
        {
            if (scoreText != null) scoreText.text = "0";
        }
    }
}
```

### RunnerEndTrigger.cs

```csharp
using UnityEngine;

namespace BrackeyRunner
{
    public class RunnerEndTrigger : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            RunnerGameManager.Instance?.CompleteLevel();
        }
    }
}
```

---

## 5  Building the Root Prefab

Your level currently lives as loose GameObjects in Level01.unity. Everything must go into a single prefab.

**Steps:**

1. Open `Level01.unity`.
2. Create an empty root GameObject named exactly **`BrackeyRunnerRoot`**.
3. Drag the following into `BrackeyRunnerRoot` as children:
   - Player (with `RunnerPlayerController` + `RunnerCollisionHandler` + `Rigidbody`)
   - All platform tile GameObjects
   - All Obstacle GameObjects — verify tag = `"Obstacle"` on each
   - END trigger GameObject (with `RunnerEndTrigger` + trigger collider)
   - A new empty GameObject for `RunnerGameManager`
   - A new child named **`GameCamera`** with a `Camera` component + `RunnerFollowCamera` script
   - The Canvas containing Score Text and LevelComplete panel
4. `GameCamera`: set `Camera.depth = 1`. Wire `RunnerFollowCamera.target` to the Player transform.
5. Canvas: Render Mode = `Screen Space - Overlay`.
6. Wire all serialized fields on `RunnerGameManager` in the Inspector: `playerTransform`, `playerRigidbody`, `playerController`, `collisionHandler`, `score`, `completeLevelUI`.
7. Drag `BrackeyRunnerRoot` from the hierarchy to `Assets/Scripts/Games/BrackeyRunner/` to create the prefab asset.
8. Delete `BrackeyRunnerRoot` from the scene — the prefab is now the source of truth.

---

## 6  Editor Script — Bundle Builder

File: `Assets/Editor/BrackeyRunnerBundleBuilder.cs`

```csharp
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BrackeyRunnerBundleBuilder
{
    private const string BundleName    = "brackeyrunner_content";
    private const string PrefabName    = "BrackeyRunnerRoot";
    private const string ServerRelPath = "Server/games/BrackeyRunner/bundles/StandaloneOSX";

    [MenuItem("Tools/BrackeyRunner/Build Bundle")]
    public static void BuildBundle()
    {
        var prefabPath = FindPrefabByExactName(PrefabName);
        if (prefabPath == null)
        {
            EditorUtility.DisplayDialog("BrackeyRunner Build",
                "Could not find prefab 'BrackeyRunnerRoot'. Create it first.", "OK");
            return;
        }

        var importer = AssetImporter.GetAtPath(prefabPath);
        if (importer == null)
        {
            Debug.LogError("[BrackeyRunnerBundleBuilder] No importer found for prefab path.");
            return;
        }
        importer.assetBundleName = BundleName;
        AssetDatabase.SaveAssets();

        var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        var outputDir   = Path.GetFullPath(Path.Combine(projectRoot, ServerRelPath));
        Directory.CreateDirectory(outputDir);

        var build = new AssetBundleBuild
        {
            assetBundleName = BundleName,
            assetNames      = new[] { prefabPath }
        };

        var manifest = BuildPipeline.BuildAssetBundles(
            outputDir, new[] { build },
            BuildAssetBundleOptions.None, BuildTarget.StandaloneOSX);

        AssetDatabase.Refresh();

        if (manifest == null)
        {
            EditorUtility.DisplayDialog("BrackeyRunner Build", "Bundle build FAILED. Check Console.", "OK");
            return;
        }

        EditorUtility.DisplayDialog("BrackeyRunner Build",
            "Bundle created at:\n" + Path.Combine(outputDir, BundleName), "OK");
    }

    private static string FindPrefabByExactName(string name)
    {
        var guids = AssetDatabase.FindAssets("t:Prefab " + name);
        if (guids == null) return null;
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == name) return path;
        }
        return null;
    }
}
```

Running **Tools → BrackeyRunner → Build Bundle** outputs `brackeyrunner_content` directly into `Server/games/BrackeyRunner/bundles/StandaloneOSX/` inside the Proto_app folder.

---

## 7  Build the HybridCLR DLL

1. In the brackey_tutorial project open **HybridCLR → Settings** and confirm `brackeyrunner` is in the **Hot Update Assemblies** list. Add it if missing.
2. Run **HybridCLR → Generate → All**.
3. **File → Build Settings → Build** (full IL2CPP build for macOS).
4. Copy the DLL:
   - From: `HybridCLRData/HotUpdateDlls/StandaloneOSX/brackeyrunner.dll`
   - To: `Server/games/BrackeyRunner/brackeyrunner.dll` inside the Proto_app folder.

Do NOT use `Library/ScriptAssemblies/brackeyrunner.dll` — that is editor-only.

---

## 8  Server Folder Layout

```
Server/
├── manifest.json
└── games/
    └── BrackeyRunner/
        ├── brackeyrunner.dll
        └── bundles/
            └── StandaloneOSX/
                ├── brackeyrunner_content
                └── brackeyrunner_content.manifest
```

---

## 9  manifest.json Entry

Add this object inside the `"games"` array in `Server/manifest.json` (Proto_app project):

```json
{
  "id": "brackeyrunner",
  "name": "Brackey Runner",
  "description": "3D endless runner. Dodge obstacles, reach the end.",
  "icon_color": "#E8A030",
  "version": "1.0.0",
  "entry_class": "BrackeyRunner.RunnerGame",
  "root_prefab": "BrackeyRunnerRoot",
  "dlls": [
    {
      "id": "brackeyrunner",
      "assembly_name": "brackeyrunner",
      "url": "games/BrackeyRunner/brackeyrunner.dll",
      "load_once": true,
      "is_shared": false,
      "depends_on": ""
    }
  ],
  "asset_bundles": [
    {
      "id": "brackeyrunner_assets",
      "url": "games/BrackeyRunner/bundles/StandaloneOSX/brackeyrunner_content",
      "root_prefab": "BrackeyRunnerRoot",
      "version": "1.0.0"
    }
  ],
  "metadata_dlls": []
}
```

---

## 10  Known Issues to Fix First

| Issue | Location | Fix |
|---|---|---|
| `ConmpleteLevel` typo | GameManager.cs, EndTrigger.cs | Rename to `CompleteLevel` everywhere |
| `SceneManager.LoadScene` in `Restart()` | GameManager.cs | Replace with `ResetGame()` (in-place) |
| `FindObjectOfType` at runtime | collideScript.cs, playerscript.cs | Use `RunnerGameManager.Instance` |
| Obstacle GameObjects may not all be tagged | Level01.unity | Verify tag = `"Obstacle"` on every obstacle |
| No namespace — AppDomain collision risk | All scripts | Wrap everything in `namespace BrackeyRunner` |
| Player tagged "Untagged" | Level01.unity | Leave as-is unless EndTrigger needs player filtering |

---

## 11  Pre-Ship Checklist

- [ ] All scripts inside `namespace BrackeyRunner`.
- [ ] `.asmdef` `"name"` = `"brackeyrunner"`, references only `"Main"`.
- [ ] `brackeyrunner` assembly in **HybridCLR → Settings → Hot Update Assemblies**.
- [ ] `RunnerGameManager.ResetGame()` covers: position, Rigidbody velocity, enabled states, score, UI, `gameHasEnded`.
- [ ] All serialized references on `RunnerGameManager` in the prefab Inspector are non-null.
- [ ] `BrackeyRunnerRoot` prefab contains: player, platforms, obstacles, `GameCamera` child (depth=1), UI Canvas.
- [ ] All obstacle GameObjects tagged `"Obstacle"`.
- [ ] DLL copied from `HybridCLRData/HotUpdateDlls/`, not `Library/ScriptAssemblies/`.
- [ ] Bundle built via **Tools → BrackeyRunner → Build Bundle**.
- [ ] Both files exist at the exact paths declared in `manifest.json`.
- [ ] `python3 -m http.server 8000` running from `Server/` before launching the host.

---

## 12  Runtime Flow After Integration

```
Host boots
  └─ ManifestLoader fetches manifest.json
       └─ MenuBuilder shows "Brackey Runner" button
            └─ Player taps button
                 └─ ContentLoader downloads brackeyrunner.dll + brackeyrunner_content bundle
                      └─ RunnerPrefabResolver loads BrackeyRunnerRoot prefab
                           └─ GameRuntimeBridge.CurrentGameRoot = instantiated prefab instance
                                └─ RunnerGame.Initialize()
                                     └─ caches RunnerGameManager + RunnerPlayerController
                                          └─ calls RunnerGameManager.ResetGame() (clean slate)
                                               └─ RunnerGame.StartGame() → isActive=true, player enabled
                                                    └─ GameShell.Update() drives UpdateGame() every frame

Player dies     → RunnerGameManager.EndGame() → waits restartDelay → ResetGame() (in-place, no scene reload)
Player finishes → RunnerEndTrigger → RunnerGameManager.CompleteLevel() → shows UI panel
Escape pressed  → GameShell.ReturnToMenu() → RunnerGame.EndGame() → host menu shown
```

---

## 13  File Summary

| File | Project |
|---|---|
| `Assets/Scripts/Games/BrackeyRunner/brackeyrunner.asmdef` | brackey_tutorial |
| `Assets/Scripts/Games/BrackeyRunner/RunnerGame.cs` | brackey_tutorial |
| `Assets/Scripts/Games/BrackeyRunner/RunnerContract.cs` | brackey_tutorial |
| `Assets/Scripts/Games/BrackeyRunner/RunnerPrefabResolver.cs` | brackey_tutorial |
| `Assets/Scripts/Games/BrackeyRunner/RunnerGameManager.cs` | brackey_tutorial |
| `Assets/Scripts/Games/BrackeyRunner/RunnerPlayerController.cs` | brackey_tutorial |
| `Assets/Scripts/Games/BrackeyRunner/RunnerCollisionHandler.cs` | brackey_tutorial |
| `Assets/Scripts/Games/BrackeyRunner/RunnerFollowCamera.cs` | brackey_tutorial |
| `Assets/Scripts/Games/BrackeyRunner/RunnerScore.cs` | brackey_tutorial |
| `Assets/Scripts/Games/BrackeyRunner/RunnerEndTrigger.cs` | brackey_tutorial |
| `Assets/Scripts/Games/BrackeyRunner/BrackeyRunnerRoot.prefab` | brackey_tutorial |
| `Assets/Editor/BrackeyRunnerBundleBuilder.cs` | brackey_tutorial |
| `Server/games/BrackeyRunner/brackeyrunner.dll` | Proto_app (copied from brackey build output) |
| `Server/games/BrackeyRunner/bundles/StandaloneOSX/brackeyrunner_content` | Proto_app (output of bundle builder) |
| `Server/manifest.json` (add entry from section 9) | Proto_app |
