using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(ContentLoader))]
public class GameShell : MonoBehaviour
{
    [SerializeField] private ContentLoader contentLoader;
    [SerializeField] private string menuSceneName = "MenuScene";
    [SerializeField] private bool showRuntimeStatusOverlay = true;
    [SerializeField] private Button exitButton;
    [SerializeField] private GameObject menuRoot;
    [SerializeField] private GameObject gameRoot;
    [SerializeField] private bool autoBootstrapOnStart;

    public event Action OnGameEnded;

    private IGame currentGame;
    private GameManifest _currentManifest;
    private Assembly loadedAssembly;
    private AssetBundle loadedAssetBundle;
    private readonly List<GameObject> spawnedBundleObjects = new List<GameObject>();
    private float lastProgressLog = -1f;
    private string runtimeStatus = "Idle";

    // Saved host RenderSettings — restored when any game exits
    private bool    _savedFog;
    private Color   _savedFogColor;
    private FogMode _savedFogMode;
    private float   _savedFogDensity;
    private float   _savedFogStart;
    private float   _savedFogEnd;

    private void Awake()
    {
        EnsureContentLoader();
    }

    public void Start()
    {
        // Force-remove any potential local cache directories on each launch.
        var possibleCachePaths = new[]
        {
            Path.Combine(Application.persistentDataPath, "DownloadedDLLs"),
            Path.Combine(Application.temporaryCachePath, "DownloadedDLLs"),
            Application.temporaryCachePath
        };

        foreach (var path in possibleCachePaths)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                    Debug.Log($"[GameShell] Nuked cache: {path}");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameShell] Failed to nuke cache path '{path}': {ex.Message}");
            }
        }

        GameRuntimeBridge.SetCurrentGameShell(this);
        
        // Wire up exit button if assigned
        if (exitButton != null)
        {
            exitButton.onClick.AddListener(ReturnToMenu);
        }
        else
        {
            // Try to find it in the scene
            var foundButton = FindObjectOfType<Button>();
            if (foundButton != null && foundButton.name.ToLowerInvariant().Contains("exit"))
            {
                exitButton = foundButton;
                exitButton.onClick.AddListener(ReturnToMenu);
            }
        }
        
        SetRuntimeStatus("GameShell ready. Waiting for game selection.");
        Debug.Log("[GameShell] Start called. autoBootstrapOnStart=false. Awaiting SelectAndLoadGame().");

        if (autoBootstrapOnStart)
        {
            SetRuntimeStatus("GameShell started. Preparing selected game...");
            Debug.Log($"[GameShell] Start called in scene '{SceneManager.GetActiveScene().name}'. Auto-bootstrapping selected game.");
            StartCoroutine(BootstrapSelectedGame());
        }
    }

    public void Update()
    {
        // Check for Escape key
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ReturnToMenu();
            return;
        }

        if (currentGame == null)
        {
            return;
        }

        bool isActive;
        try
        {
            isActive = currentGame.IsGameActive();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameShell] IsGameActive threw exception: {ex}");
            return;
        }

        if (!isActive)
        {
            return;
        }

        try
        {
            currentGame.UpdateGame();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameShell] UpdateGame threw exception: {ex}");
        }
    }

    public void ReturnToMenu()
    {
        Debug.Log("[GameShell] ReturnToMenu called.");
        EndCurrentGame();
        GameRegistry.Instance.SelectedGame = null;

        if (menuRoot != null)
        {
            SetMenuVisible(true);
            OnGameEnded?.Invoke();
            return;
        }

        // Proto1 fallback: scene swap
        Debug.Log($"[GameShell] menuRoot not set. Loading '{menuSceneName}' additively and unloading game scene.");
        var currentScene = gameObject.scene;
        var loadOp = SceneManager.LoadSceneAsync(menuSceneName, LoadSceneMode.Additive);
        loadOp.completed += _ =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(menuSceneName));
            SceneManager.UnloadSceneAsync(currentScene);
        };
    }

    public void SelectAndLoadGame(GameManifest game)
    {
        if (game == null)
        {
            Debug.LogError("[GameShell] SelectAndLoadGame called with null game.");
            return;
        }
        GameRegistry.Instance.SelectedGame = game;
        SetMenuVisible(false);
        SetRuntimeStatus($"Loading {game.name}...");
        Debug.Log($"[GameShell] SelectAndLoadGame: '{game.name}' ({game.id}).");
        StartCoroutine(BootstrapSelectedGame());
    }

    private void SetMenuVisible(bool visible)
    {
        if (menuRoot != null) menuRoot.SetActive(visible);
        if (gameRoot != null) gameRoot.SetActive(!visible);
    }

    private IEnumerator BootstrapSelectedGame()
    {
        var selectedGame = GameRegistry.Instance.SelectedGame;
        if (selectedGame == null)
        {
            Debug.LogError("[GameShell] No SelectedGame in GameRegistry. Did user select from menu?");
            SetRuntimeStatus("No selected game. Return to menu and select a game.");
            yield break;
        }

        Debug.Log($"[GameShell] Selected game: {selectedGame.name} ({selectedGame.id})");
        SetRuntimeStatus($"Loading content for {selectedGame.name}...");

        var effectiveGame = selectedGame;

        EnsureContentLoader();

        var done = false;
        var failed = false;
        var error = string.Empty;

        void OnComplete()
        {
            done = true;
            SetRuntimeStatus("Content downloaded. Starting game...");
            Debug.Log("[GameShell] ContentLoader completed successfully.");
        }

        void OnFailed(string msg)
        {
            failed = true;
            error = msg;
            done = true;
            SetRuntimeStatus($"Content load failed: {msg}");
            Debug.LogError($"[GameShell] ContentLoader failed: {msg}");
        }

        Debug.Log("[GameShell] Subscribing to ContentLoader events and starting content load.");
        contentLoader.OnProgress += HandleProgress;
        contentLoader.OnLoadComplete += OnComplete;
        contentLoader.OnLoadFailed += OnFailed;

        yield return StartCoroutine(contentLoader.LoadGameContent(effectiveGame));

        while (!done)
        {
            yield return null;
        }

        Debug.Log("[GameShell] Content load coroutine returned. Unsubscribing ContentLoader events.");
        contentLoader.OnProgress -= HandleProgress;
        contentLoader.OnLoadComplete -= OnComplete;
        contentLoader.OnLoadFailed -= OnFailed;

        if (failed)
        {
            Debug.LogError($"[GameShell] Cannot continue because content failed to load: {error}");
            yield break;
        }

        LoadAndRunGame(effectiveGame);
    }

    private void LoadAndRunGame(GameManifest selectedGame)
    {
        _currentManifest = selectedGame;
        try
        {
            // ── Proto2: multi-DLL via AssemblyManager ────────────────────────
            if (selectedGame.dlls != null && selectedGame.dlls.Count > 0)
            {
                if (!AssemblyManager.ValidateDependencyChain(selectedGame.dlls))
                {
                    SetRuntimeStatus("Dependency chain validation failed. Check console.");
                    return;
                }

                var bytesMap = GameRuntimeBridge.DllBytesMap;
                if (bytesMap == null)
                {
                    Debug.LogError("[GameShell] DllBytesMap is null after content load.");
                    SetRuntimeStatus("DllBytesMap missing.");
                    return;
                }

                AssemblyManager.LoadAssembliesOrdered(selectedGame.dlls, bytesMap);

                // loadedAssembly is set as a side-effect inside FindTypeInAllAssemblies
                loadedAssembly = null;
                var entryClass = selectedGame.entry_class;
                var gameType = FindTypeInAllAssemblies(entryClass);

                if (!TryLoadAssetBundle(selectedGame))
                    return;

                if (gameType == null)
                {
                    Debug.LogError($"[GameShell] Could not find entry class '{entryClass}' in any loaded assembly.");
                    SetRuntimeStatus($"Entry class not found: {entryClass}");
                    return;
                }

                if (!typeof(IGame).IsAssignableFrom(gameType))
                {
                    Debug.LogError($"[GameShell] Entry type '{gameType.FullName}' does not implement IGame.");
                    SetRuntimeStatus("Entry class does not implement IGame.");
                    return;
                }

                currentGame = (IGame)Activator.CreateInstance(gameType);
                Debug.Log($"[GameShell] Proto2: created game instance '{currentGame.GetGameName()}'.");

                var context = new GameRuntimeContext
                {
                    GameRoot = GameRuntimeBridge.CurrentGameRoot,
                    GameAssembly = loadedAssembly,
                    GameBundle = loadedAssetBundle,
                    GameManifest = selectedGame,
                    GameId = selectedGame.id,
                    GameVersion = selectedGame.version
                };
                GameRuntimeBridge.SetCurrentGameContext(context);
                StartCoroutine(InitializeAndStartGameRoutine());
                return;
            }

            // ── Proto1 fallback: single DLL ──────────────────────────────────
            var dllFileName = $"{selectedGame.id}.dll";
            var bytes = GameRuntimeBridge.CurrentDllBytes;
            if (bytes == null || bytes.Length == 0)
            {
                Debug.LogError($"[GameShell] DLL bytes not found in memory: {dllFileName}");
                SetRuntimeStatus($"DLL bytes missing in memory: {dllFileName}");
                return;
            }

            Debug.Log($"[GameShell] Proto1: loading '{dllFileName}' ({bytes.Length} bytes). " +
                      $"MD5={FileHashValidator.ComputeMD5(bytes)}");
            SetRuntimeStatus($"Loaded DLL: {dllFileName} ({bytes.Length} bytes)");
#if UNITY_EDITOR
            // Reuse the pre-compiled assembly — same reason as AssemblyManager.
            var editorProto1Asm = System.Array.Find(
                AppDomain.CurrentDomain.GetAssemblies(),
                a => string.Equals(a.GetName().Name, selectedGame.id,
                                   StringComparison.OrdinalIgnoreCase));
            loadedAssembly = editorProto1Asm ?? Assembly.Load(bytes);
            Debug.Log(editorProto1Asm != null
                ? $"[GameShell] Editor: reused pre-compiled '{loadedAssembly.GetName().Name}'"
                : $"[GameShell] Assembly loaded: {loadedAssembly.FullName}");
#else
            loadedAssembly = Assembly.Load(bytes);
            Debug.Log($"[GameShell] Assembly loaded: {loadedAssembly.FullName}");
#endif

            if (!TryLoadAssetBundle(selectedGame))
                return;

            var proto1EntryClass = selectedGame.entry_class;
            Debug.Log($"[GameShell] Looking up entry class: '{proto1EntryClass}'");
            var proto1GameType = loadedAssembly.GetType(proto1EntryClass) ?? FindTypeByName(proto1EntryClass);

            if (proto1GameType == null)
            {
                Debug.LogError($"[GameShell] Could not find entry class '{proto1EntryClass}' in loaded assembly.");
                SetRuntimeStatus($"Entry class not found: {proto1EntryClass}");
                return;
            }

            if (!typeof(IGame).IsAssignableFrom(proto1GameType))
            {
                Debug.LogError($"[GameShell] Entry type '{proto1GameType.FullName}' does not implement IGame.");
                SetRuntimeStatus("Entry class does not implement IGame.");
                return;
            }

            currentGame = (IGame)Activator.CreateInstance(proto1GameType);
            Debug.Log($"[GameShell] Proto1: created game instance '{currentGame.GetGameName()}'.");

            var proto1Context = new GameRuntimeContext
            {
                GameRoot = GameRuntimeBridge.CurrentGameRoot,
                GameAssembly = loadedAssembly,
                GameBundle = loadedAssetBundle,
                GameManifest = selectedGame,
                GameId = selectedGame.id,
                GameVersion = selectedGame.version
            };
            GameRuntimeBridge.SetCurrentGameContext(proto1Context);
            StartCoroutine(InitializeAndStartGameRoutine());
        }
        catch (Exception ex)
        {
            SetRuntimeStatus("Game startup failed. Check console logs.");
            Debug.LogError($"[GameShell] Reflection/game startup failed: {ex}");
        }
    }

    private Type FindTypeInAllAssemblies(string entryClass)
    {
        if (string.IsNullOrWhiteSpace(entryClass))
            return null;

        foreach (var kvp in AssemblyManager.LoadedAssemblies)
        {
            var asm = kvp.Value;
            if (asm == null) continue;
            try
            {
                var t = asm.GetType(entryClass);
                if (t != null) { loadedAssembly = asm; return t; }
                foreach (var type in asm.GetTypes())
                {
                    if (type.Name == entryClass || type.FullName == entryClass)
                    { loadedAssembly = asm; return type; }
                }
            }
            catch (ReflectionTypeLoadException ex)
            {
                Debug.LogWarning($"[GameShell] ReflectionTypeLoadException scanning '{kvp.Key}': {ex.Message}");
            }
        }
        return null;
    }

    private Type FindTypeByName(string className)
    {
        if (loadedAssembly == null || string.IsNullOrWhiteSpace(className))
        {
            return null;
        }

        try
        {
            foreach (var type in loadedAssembly.GetTypes())
            {
                if (type.Name == className || type.FullName == className)
                {
                    return type;
                }
            }

            return null;
        }
        catch (ReflectionTypeLoadException ex)
        {
            Debug.LogError($"[GameShell] ReflectionTypeLoadException while scanning assembly types: {ex}");
            if (ex.LoaderExceptions != null)
            {
                foreach (var loaderEx in ex.LoaderExceptions)
                {
                    Debug.LogError($"[GameShell] Loader exception: {loaderEx}");
                }
            }
        }

        return null;
    }

    private bool TryLoadAssetBundle(GameManifest selectedGame)
    {
        if (selectedGame == null)
        {
            Debug.LogError("[GameShell] Selected game is null. Cannot load AssetBundle.");
            SetRuntimeStatus("Selected game is null.");
            return false;
        }

        // Games that build everything at runtime don't need a bundle.
        // Create an empty root and let the IGame controller populate the scene.
        if (!selectedGame.asset_bundle_required)
        {
            var emptyRoot = new GameObject(selectedGame.root_prefab ?? selectedGame.id ?? "GameRoot");
            var parent = gameRoot != null ? gameRoot.transform : null;
            if (parent != null) emptyRoot.transform.SetParent(parent, false);
            spawnedBundleObjects.Add(emptyRoot);
            if (GameRuntimeBridge.CurrentGameRoot == null)
                GameRuntimeBridge.SetCurrentGameRoot(emptyRoot);
            Debug.Log($"[GameShell] asset_bundle_required=false — created empty root '{emptyRoot.name}'.");
            SetRuntimeStatus($"Empty root created: {emptyRoot.name}");
            return true;
        }

        // Determine prefab name — Proto2 first, then root_prefab, then legacy prefab_name
        var prefabName = string.Empty;
        if (selectedGame.asset_bundles != null && selectedGame.asset_bundles.Count > 0 &&
            !string.IsNullOrWhiteSpace(selectedGame.asset_bundles[0].root_prefab))
        {
            prefabName = selectedGame.asset_bundles[0].root_prefab;
        }
        else if (!string.IsNullOrWhiteSpace(selectedGame.root_prefab))
        {
            prefabName = selectedGame.root_prefab;
        }
        else if (!string.IsNullOrWhiteSpace(selectedGame.prefab_name))
        {
            prefabName = selectedGame.prefab_name;
        }

        if (string.IsNullOrWhiteSpace(prefabName))
        {
            Debug.LogError("[GameShell] No prefab name found in manifest (root_prefab / prefab_name).");
            SetRuntimeStatus("prefab name missing in manifest.");
            return false;
        }

        var bundleBytes = GameRuntimeBridge.CurrentBundleBytes;
        if (bundleBytes == null || bundleBytes.Length == 0)
        {
            Debug.LogError("[GameShell] AssetBundle bytes not found in memory.");
            SetRuntimeStatus("AssetBundle bytes missing in memory.");
            return false;
        }

        loadedAssetBundle = AssetBundleManager.LoadFromMemory(bundleBytes);
        if (loadedAssetBundle == null)
        {
            SetRuntimeStatus("Bundle load failed from memory bytes.");
            return false;
        }

        GameRuntimeBridge.SetCurrentAssetBundle(loadedAssetBundle);

        var assetNames = loadedAssetBundle.GetAllAssetNames();
        Debug.Log($"[GameShell] AssetBundle loaded. Asset count={assetNames.Length}. Resolving prefab '{prefabName}'.");
        for (var i = 0; i < assetNames.Length; i++)
            Debug.Log($"[GameShell] Bundle asset[{i}]: {assetNames[i]}");

        var resolver = CreatePrefabResolver();
        GameObject rootPrefab = null;
        if (resolver != null)
        {
            try { rootPrefab = resolver.ResolveRootPrefab(loadedAssetBundle, selectedGame); }
            catch (Exception ex) { Debug.LogError($"[GameShell] Prefab resolver threw: {ex}"); }
        }

        if (rootPrefab == null)
            rootPrefab = AssetBundleManager.FindRootPrefab(loadedAssetBundle, prefabName);

        if (rootPrefab == null)
        {
            Debug.LogError($"[GameShell] Could not resolve root prefab '{prefabName}' from AssetBundle.");
            SetRuntimeStatus($"Root prefab not found: {prefabName}");
            return false;
        }

        InstantiateBundleObject(rootPrefab);
        SetRuntimeStatus($"Bundle prefab instantiated: {rootPrefab.name}");
        return true;
    }

    private IGamePrefabResolver CreatePrefabResolver()
    {
        var assembliesToSearch = new List<Assembly>();
        foreach (var kvp in AssemblyManager.LoadedAssemblies)
            if (kvp.Value != null) assembliesToSearch.Add(kvp.Value);
        if (loadedAssembly != null && !assembliesToSearch.Contains(loadedAssembly))
            assembliesToSearch.Add(loadedAssembly);

        foreach (var asm in assembliesToSearch)
        {
            try
            {
                foreach (var type in asm.GetTypes())
                {
                    if (type == null || type.IsAbstract || type.IsInterface) continue;
                    if (!typeof(IGamePrefabResolver).IsAssignableFrom(type)) continue;
                    var resolver = Activator.CreateInstance(type) as IGamePrefabResolver;
                    if (resolver != null)
                    {
                        Debug.Log($"[GameShell] Using prefab resolver: {type.FullName}");
                        return resolver;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameShell] Exception scanning assembly for prefab resolver: {ex}");
            }
        }
        return null;
    }

    private void InstantiateBundleObject(GameObject prefab)
    {
        try
        {
            var parent = gameRoot != null ? gameRoot.transform : null;
            var instance = Instantiate(prefab, parent);
            instance.name = prefab.name;
            instance.SetActive(true);
            spawnedBundleObjects.Add(instance);

            if (GameRuntimeBridge.CurrentGameRoot == null)
            {
                GameRuntimeBridge.SetCurrentGameRoot(instance);
            }

            // Destroy EventSystems and AudioListeners baked into bundle prefabs.
            // The single-EventSystem warning fires during Instantiate() above (Awake runs immediately);
            // destroying here stops the persistent EventSystem.Update() repeat warning.
            var bundleEventSystems = instance.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true);
            foreach (var es in bundleEventSystems)
                if (es != null) { Destroy(es.gameObject); }
            var bundleAudioListeners = instance.GetComponentsInChildren<AudioListener>(true);
            foreach (var al in bundleAudioListeners)
                if (al != null) { Destroy(al); }

            Debug.Log($"[GameShell] Instantiated bundle prefab '{prefab.name}' under '{(parent != null ? parent.name : "scene root")}'.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameShell] Failed to instantiate bundle prefab '{prefab.name}': {ex}");
        }
    }

    private void HandleProgress(float progress)
    {
        if (Mathf.Abs(progress - lastProgressLog) >= 0.1f || progress >= 1f)
        {
            lastProgressLog = progress;
            Debug.Log($"[GameShell] Content load progress: {progress:P0}");
        }
    }

    public void EndCurrentGame()
    {
        RestoreRenderSettings();

        if (currentGame == null)
        {
            CleanupBundleObjects();
            SetRuntimeStatus("Game stopped.");
            return;
        }

        try
        {
            currentGame.EndGame();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameShell] EndGame threw exception: {ex}");
        }

        currentGame = null;
        CleanupBundleObjects();
        SetRuntimeStatus("Returned to menu.");
    }

    /// <summary>
    /// Reads component_bindings from the manifest and adds any declared MonoBehaviours
    /// to their named GameObjects in the prefab hierarchy. Also applies primitive field
    /// overrides (float, int, bool, string, Vector3) via reflection.
    /// Game DLLs then only need to wire cross-component references in Initialize().
    /// </summary>
    private void ApplyComponentBindings(GameManifest manifest)
    {
        if (manifest?.component_bindings == null || manifest.component_bindings.Count == 0)
            return;

        var root = GameRuntimeBridge.CurrentGameRoot;
        if (root == null) return;

        // Build name → GameObject lookup for the whole hierarchy
        var transforms = root.GetComponentsInChildren<Transform>(true);
        var goMap = new Dictionary<string, GameObject>();
        foreach (var t in transforms)
            if (!goMap.ContainsKey(t.gameObject.name))
                goMap[t.gameObject.name] = t.gameObject;
        if (!goMap.ContainsKey(root.name))
            goMap[root.name] = root;

        foreach (var binding in manifest.component_bindings)
        {
            if (string.IsNullOrWhiteSpace(binding.game_object) || string.IsNullOrWhiteSpace(binding.type))
                continue;

            if (!goMap.TryGetValue(binding.game_object, out var go))
            {
                Debug.LogWarning($"[GameShell] ComponentBinding: '{binding.game_object}' not found in hierarchy.");
                continue;
            }

            var componentType = ResolveType(binding.type);
            if (componentType == null)
            {
                Debug.LogWarning($"[GameShell] ComponentBinding: type '{binding.type}' could not be resolved.");
                continue;
            }

            var component = go.GetComponent(componentType);
            if (component == null)
            {
                component = go.AddComponent(componentType);
                Debug.Log($"[GameShell] ComponentBinding: added '{binding.type}' to '{binding.game_object}'.");
            }

            if (component != null && binding.fields != null)
                foreach (var field in binding.fields)
                    ApplyFieldOverride(component, componentType, field);
        }
    }

    private void ApplyFieldOverride(Component component, Type componentType, FieldOverride fo)
    {
        if (string.IsNullOrWhiteSpace(fo.name) || string.IsNullOrWhiteSpace(fo.value)) return;
        try
        {
            var fi = componentType.GetField(fo.name,
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (fi == null)
            {
                Debug.LogWarning($"[GameShell] FieldOverride: field '{fo.name}' not found on '{componentType.Name}'.");
                return;
            }
            var ft = fi.FieldType;
            object parsed;
            if      (ft == typeof(float))   parsed = float.Parse(fo.value, System.Globalization.CultureInfo.InvariantCulture);
            else if (ft == typeof(int))     parsed = int.Parse(fo.value);
            else if (ft == typeof(bool))    parsed = bool.Parse(fo.value);
            else if (ft == typeof(string))  parsed = fo.value;
            else if (ft == typeof(Vector3))
            {
                var p = fo.value.Split(',');
                parsed = new Vector3(
                    float.Parse(p[0].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(p[1].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(p[2].Trim(), System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
                Debug.LogWarning($"[GameShell] FieldOverride: unsupported type '{ft.Name}' for field '{fo.name}'.");
                return;
            }
            fi.SetValue(component, parsed);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[GameShell] FieldOverride: failed to set '{fo.name}' on '{componentType.Name}': {ex.Message}");
        }
    }

    private Type ResolveType(string typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName)) return null;
        var t = Type.GetType(typeName);
        if (t != null) return t;
        foreach (var kvp in AssemblyManager.LoadedAssemblies)
        {
            if (kvp.Value == null) continue;
            t = kvp.Value.GetType(typeName);
            if (t != null) return t;
        }
        foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            t = asm.GetType(typeName);
            if (t != null) return t;
        }
        return null;
    }

    private void ApplyGameSceneConfig()
    {
        var root = GameRuntimeBridge.CurrentGameRoot;

        // Priority 1: GameSceneConfig component baked into the prefab
        var config = root != null ? root.GetComponentInChildren<GameSceneConfig>(true) : null;
        if (config != null)
        {
            _savedFog        = RenderSettings.fog;
            _savedFogColor   = RenderSettings.fogColor;
            _savedFogMode    = RenderSettings.fogMode;
            _savedFogDensity = RenderSettings.fogDensity;
            _savedFogStart   = RenderSettings.fogStartDistance;
            _savedFogEnd     = RenderSettings.fogEndDistance;

            RenderSettings.fog              = config.fogEnabled;
            RenderSettings.fogColor         = config.fogColor;
            RenderSettings.fogMode          = config.fogMode;
            RenderSettings.fogDensity       = config.fogDensity;
            RenderSettings.fogStartDistance = config.fogStartDistance;
            RenderSettings.fogEndDistance   = config.fogEndDistance;
            Debug.Log($"[GameShell] Applied GameSceneConfig (component) fog={config.fogEnabled}");
            return;
        }

        // Priority 2: scene_config block in manifest.json
        var sc = _currentManifest?.scene_config;
        if (sc == null) return;

        _savedFog        = RenderSettings.fog;
        _savedFogColor   = RenderSettings.fogColor;
        _savedFogMode    = RenderSettings.fogMode;
        _savedFogDensity = RenderSettings.fogDensity;
        _savedFogStart   = RenderSettings.fogStartDistance;
        _savedFogEnd     = RenderSettings.fogEndDistance;

        RenderSettings.fog              = sc.fog_enabled;
        RenderSettings.fogDensity       = sc.fog_density;
        RenderSettings.fogStartDistance = sc.fog_start_distance;
        RenderSettings.fogEndDistance   = sc.fog_end_distance;

        if (!string.IsNullOrEmpty(sc.fog_color))
        {
            var p = sc.fog_color.Split(',');
            if (p.Length >= 3)
                RenderSettings.fogColor = new Color(
                    float.Parse(p[0].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(p[1].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(p[2].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                    p.Length >= 4 ? float.Parse(p[3].Trim(), System.Globalization.CultureInfo.InvariantCulture) : 1f);
        }

        if (!string.IsNullOrEmpty(sc.fog_mode))
        {
            switch (sc.fog_mode)
            {
                case "Linear":              RenderSettings.fogMode = FogMode.Linear;              break;
                case "Exponential":         RenderSettings.fogMode = FogMode.Exponential;         break;
                case "ExponentialSquared":  RenderSettings.fogMode = FogMode.ExponentialSquared;  break;
            }
        }

        Debug.Log($"[GameShell] Applied manifest scene_config fog={sc.fog_enabled} mode={sc.fog_mode} end={sc.fog_end_distance}");
    }

    private void RestoreRenderSettings()
    {
        RenderSettings.fog              = _savedFog;
        RenderSettings.fogColor         = _savedFogColor;
        RenderSettings.fogMode          = _savedFogMode;
        RenderSettings.fogDensity       = _savedFogDensity;
        RenderSettings.fogStartDistance = _savedFogStart;
        RenderSettings.fogEndDistance   = _savedFogEnd;
    }

    private void CleanupBundleObjects()
    {
        for (var i = 0; i < spawnedBundleObjects.Count; i++)
        {
            var go = spawnedBundleObjects[i];
            if (go != null)
            {
                Destroy(go);
            }
        }

        spawnedBundleObjects.Clear();
        GameRuntimeBridge.Clear();

        if (loadedAssetBundle != null)
        {
            loadedAssetBundle.Unload(false);
            loadedAssetBundle = null;
            Debug.Log("[GameShell] Unloaded AssetBundle for current game session.");
        }
    }

    private void OnDestroy()
    {
        Debug.Log("[GameShell] OnDestroy called. Ending current game if active.");
        EndCurrentGame();
    }

    private void EnsureContentLoader()
    {
        if (contentLoader == null)
        {
            contentLoader = GetComponent<ContentLoader>();
        }

        if (contentLoader == null)
        {
            contentLoader = gameObject.AddComponent<ContentLoader>();
            Debug.Log("[GameShell] ContentLoader was missing; added dynamically.");
        }
    }

    private void SetRuntimeStatus(string message)
    {
        runtimeStatus = message;
        Debug.Log($"[GameShell][Status] {message}");
    }

    private void OnGUI()
    {
        if (!showRuntimeStatusOverlay || string.IsNullOrWhiteSpace(runtimeStatus))
        {
            return;
        }

        var downloadUrl = GameRuntimeBridge.CurrentDllDownloadUrl;
        var hasDownloadUrl = !string.IsNullOrWhiteSpace(downloadUrl);
        var boxHeight = hasDownloadUrl ? 140f : 72f;

        var runtimeStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 24,
            wordWrap = false
        };

        var urlStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            wordWrap = true
        };

        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.Box(new Rect(16f, 16f, 1500f, boxHeight), GUIContent.none);
        GUI.color = Color.white;
        GUI.Label(new Rect(28f, 28f, 1460f, 32f), "Runtime: " + runtimeStatus, runtimeStyle);

        if (hasDownloadUrl)
        {
            GUI.Label(new Rect(28f, 68f, 1460f, 64f), "DLL URL: " + downloadUrl, urlStyle);
        }
    }

    private IEnumerator InitializeAndStartGameRoutine()
    {
        if (currentGame == null)
        {
            yield break;
        }

        const int maxAttempts = 2;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var attemptFailed = false;
            try
            {
                SetRuntimeStatus($"Initializing game (attempt {attempt}/{maxAttempts})...");
                ApplyComponentBindings(_currentManifest);
                currentGame.Initialize();

                SetRuntimeStatus($"Starting game (attempt {attempt}/{maxAttempts})...");
                currentGame.StartGame();

                ApplyGameSceneConfig();

                var spawnedText = spawnedBundleObjects.Count > 0 ? $", bundle prefabs spawned: {spawnedBundleObjects.Count}" : ", no bundle prefab spawned";
                SetRuntimeStatus($"Game started: {currentGame.GetGameName()}{spawnedText}");
                Debug.Log("[GameShell] Game initialized and started successfully.");
                yield break;
            }
            catch (Exception ex)
            {
                attemptFailed = true;
                Debug.LogError($"[GameShell] Initialize/StartGame attempt {attempt} failed: {ex}");

                if (attempt >= maxAttempts)
                {
                    SetRuntimeStatus("Game startup failed. Check console logs.");
                }
            }

            if (!attemptFailed)
            {
                yield break;
            }

            if (attempt < maxAttempts)
            {
                SetRuntimeStatus("Game not ready yet, retrying next frame...");
                yield return null;
            }
        }
    }

}
