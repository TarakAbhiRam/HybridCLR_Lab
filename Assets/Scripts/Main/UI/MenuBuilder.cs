using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuBuilder : MonoBehaviour
{
    [SerializeField] private ManifestLoader manifestLoader;
    [SerializeField] private Transform buttonContainer;
    [SerializeField] private Button buttonPrefab;
    [SerializeField] private Button refreshButton;
    [SerializeField] private Text statusText;
    [SerializeField] private bool autoFetchManifest = true;
    [SerializeField] private bool buildOnStart = true;
    [SerializeField] private bool autoCreateStatusText = true;
    [SerializeField] private string refreshButtonText = "Refresh";
    [SerializeField] private string loadingMessage = "Loading games from server...";
    [SerializeField] private Color statusInfoColor = new Color(0.95f, 0.95f, 0.95f, 1f);
    [SerializeField] private Color statusSuccessColor = new Color(0.55f, 0.95f, 0.60f, 1f);
    [SerializeField] private Color statusErrorColor = new Color(1f, 0.62f, 0.62f, 1f);

    private readonly List<GameObject> spawnedButtons = new List<GameObject>();
    private GameShell _currentShell;

    public void SetManifestLoader(ManifestLoader loader)
    {
        manifestLoader = loader;
    }

    public void SetButtonContainer(Transform container)
    {
        buttonContainer = container;
    }

    public void SetAutoFetchManifest(bool enabled)
    {
        autoFetchManifest = enabled;
    }

    private void Start()
    {
        Debug.Log("[MenuBuilder] Start. Preparing dynamic menu.");

        EnsureRefreshButton();
        EnsureStatusText();

        if (manifestLoader == null)
        {
            manifestLoader = FindObjectOfType<ManifestLoader>();
        }

        if (manifestLoader != null)
        {
            manifestLoader.OnManifestLoaded += HandleManifestLoaded;
            manifestLoader.OnManifestFailed += HandleManifestFailed;

            Debug.Log($"[MenuBuilder] Using ManifestLoader '{manifestLoader.name}' with server URL '{manifestLoader.ServerURL}'.");

            if (autoFetchManifest && (GameRegistry.Instance.CurrentManifest == null || GameRegistry.Instance.CurrentManifest.games == null))
            {
                Debug.Log("[MenuBuilder] autoFetchManifest is enabled. Requesting manifest from server.");
                SetStatusInfo(loadingMessage);
                manifestLoader.FetchManifest();
            }
        }
        else
        {
            Debug.LogWarning("[MenuBuilder] ManifestLoader not found in scene. No server request will occur; menu can only use existing GameRegistry manifest data.");
            SetStatusError("Manifest loader missing in scene. Add ManifestLoader to ManifestSystem.");
        }

        if (buildOnStart && GameRegistry.Instance.CurrentManifest != null)
        {
            BuildMenu();
        }
    }

    private void OnDestroy()
    {
        if (refreshButton != null)
            refreshButton.onClick.RemoveListener(RefreshManifestAndMenu);

        if (manifestLoader != null)
        {
            manifestLoader.OnManifestLoaded -= HandleManifestLoaded;
            manifestLoader.OnManifestFailed -= HandleManifestFailed;
        }

        if (_currentShell != null)
            _currentShell.OnGameEnded -= ShowMenu;
    }

    public void BuildMenu()
    {
        ClearButtons();
        
        var manifest = GameRegistry.Instance.CurrentManifest;
        if (manifest == null || manifest.games == null || manifest.games.Count == 0)
        {
            Debug.LogWarning("[MenuBuilder] No games found in manifest. Nothing to build.");
            SetStatusError("No games available in manifest. Check server data and tap Refresh.");
            return;
        }

        if (buttonContainer == null)
        {
            buttonContainer = transform;
        }

        ClearButtons();

        foreach (var game in manifest.games)
        {
            var button = CreateButton(game);
            var selectedGame = game;
            button.onClick.AddListener(() => OnGameSelected(selectedGame));
            spawnedButtons.Add(button.gameObject);
        }

        Debug.Log($"[MenuBuilder] Built menu with {spawnedButtons.Count} game buttons.");
        SetStatusSuccess($"Loaded {spawnedButtons.Count} game(s). Ready to play.");
    }

    public void RefreshManifestAndMenu()
    {
        if (manifestLoader == null)
        {
            manifestLoader = FindObjectOfType<ManifestLoader>();
        }

        if (manifestLoader == null)
        {
            Debug.LogWarning("[MenuBuilder] Refresh requested but ManifestLoader is missing.");
            SetStatusError("Cannot refresh: ManifestLoader is missing in scene.");
            return;
        }

        Debug.Log("[MenuBuilder] Refresh requested. Fetching latest manifest.");
        SetStatusInfo("Refreshing game list from server...");
        manifestLoader.FetchManifest();
    }

    private void EnsureRefreshButton()
    {
        if (refreshButton == null)
        {
            var existing = GameObject.Find("RefreshButton");
            if (existing != null)
            {
                refreshButton = existing.GetComponent<Button>();
                if (refreshButton != null)
                {
                    Debug.Log("[MenuBuilder] Reusing existing RefreshButton from scene.");
                }
            }
        }

        if (refreshButton == null)
        {
            Debug.LogWarning("[MenuBuilder] No static refresh button assigned/found. Assign Refresh Button in inspector or add a scene object named 'RefreshButton'.");
            return;
        }

        refreshButton.onClick.RemoveListener(RefreshManifestAndMenu);
        refreshButton.onClick.AddListener(RefreshManifestAndMenu);
        SetButtonLabel(refreshButton, refreshButtonText);
    }

    private void HandleManifestLoaded(ManifestData manifest)
    {
        Debug.Log("[MenuBuilder] Manifest loaded event received. Rebuilding menu.");
        BuildMenu();

        if (manifest != null)
        {
            var count = manifest.games == null ? 0 : manifest.games.Count;
            var version = string.IsNullOrWhiteSpace(manifest.version) ? "n/a" : manifest.version;
            SetStatusSuccess($"Connected. Version {version}, games {count}.");
        }
    }

    private void HandleManifestFailed(string error)
    {
        Debug.LogError($"[MenuBuilder] Manifest load failed: {error}");
        SetStatusError(BuildFriendlyErrorMessage(error));
    }

    private Button CreateButton(GameManifest game)
    {
        Button button;
        if (buttonPrefab != null)
        {
            button = Instantiate(buttonPrefab, buttonContainer);
        }
        else
        {
            button = CreateButtonProgrammatically(game.name);
            button.transform.SetParent(buttonContainer, false);
        }

        var text = button.GetComponentInChildren<Text>();
        if (text != null)
        {
            text.text = game.name;
        }

        var image = button.GetComponent<Image>();
        if (image != null && TryParseHtmlColor(game.icon_color, out var parsedColor))
        {
            image.color = parsedColor;
        }

        return button;
    }

    private Button CreateButtonProgrammatically(string buttonName)
    {
        var buttonGO = new GameObject($"GameButton_{buttonName}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        var image = buttonGO.GetComponent<Image>();
        image.color = new Color(0.2f, 0.5f, 0.8f, 1f);

        var button = buttonGO.GetComponent<Button>();

        var textGO = new GameObject("Label", typeof(RectTransform), typeof(Text));
        textGO.transform.SetParent(buttonGO.transform, false);

        var text = textGO.GetComponent<Text>();
        text.alignment = TextAnchor.MiddleCenter;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.color = Color.white;
        text.text = buttonName;

        var textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        var rect = buttonGO.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(360f, 64f);

        var layoutElement = buttonGO.GetComponent<LayoutElement>();
        layoutElement.minHeight = 64f;

        return button;
    }

    private void OnGameSelected(GameManifest game)
    {
        GameRegistry.Instance.SelectedGame = game;

        // Proto2: use GameShell.SelectAndLoadGame if a shell exists in the scene
        var shell = FindObjectOfType<GameShell>();
        if (shell != null)
        {
            // Subscribe to OnGameEnded once (guard against double-subscription)
            if (_currentShell != shell)
            {
                if (_currentShell != null)
                    _currentShell.OnGameEnded -= ShowMenu;
                _currentShell = shell;
                _currentShell.OnGameEnded += ShowMenu;
            }

            Debug.Log($"[MenuBuilder] Proto2: delegating to GameShell.SelectAndLoadGame for '{game.name}'.");
            shell.SelectAndLoadGame(game);
            return;
        }

        // Proto1 fallback: create a new scene with GameShell
        Debug.Log($"[MenuBuilder] Proto1 fallback: creating fresh game scene for '{game.name}'.");
        var menuScene = gameObject.scene;
        var sceneName = "Game_" + game.id;
        var newScene = SceneManager.CreateScene(sceneName);
        SceneManager.SetActiveScene(newScene);

        var shellGO = new GameObject("GameShell");
        SceneManager.MoveGameObjectToScene(shellGO, newScene);
        shellGO.AddComponent<ContentLoader>();
        var newShell = shellGO.AddComponent<GameShell>();
        GameRuntimeBridge.SetCurrentGameShell(newShell);

        var camGO = new GameObject("Main Camera");
        SceneManager.MoveGameObjectToScene(camGO, newScene);
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.transform.position = new Vector3(0f, 5f, -10f);
        cam.transform.rotation = Quaternion.Euler(15f, 0f, 0f);

        var lightGO = new GameObject("Directional Light");
        SceneManager.MoveGameObjectToScene(lightGO, newScene);
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1f;
        lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        SceneManager.UnloadSceneAsync(menuScene);
    }

    private void ShowMenu()
    {
        SetStatusInfo("Ready. Select a game.");
        foreach (var go in spawnedButtons)
        {
            if (go != null)
                go.SetActive(true);
        }
        Debug.Log("[MenuBuilder] Menu re-shown after game exit.");
    }

    private void ClearButtons()
    {
        foreach (var go in spawnedButtons)
        {
            if (go != null)
            {
                Destroy(go);
            }
        }

        spawnedButtons.Clear();
    }

    private bool TryParseHtmlColor(string htmlColor, out Color color)
    {
        if (string.IsNullOrWhiteSpace(htmlColor))
        {
            color = default;
            return false;
        }

        return ColorUtility.TryParseHtmlString(htmlColor, out color);
    }

    private void SetButtonLabel(Button button, string label)
    {
        var text = button.GetComponentInChildren<Text>();
        if (text != null)
        {
            text.text = label;
        }
    }

    private void EnsureStatusText()
    {
        if (statusText == null)
        {
            var existing = GameObject.Find("MenuStatusText");
            if (existing != null)
            {
                statusText = existing.GetComponent<Text>();
            }
        }

        if (statusText == null && autoCreateStatusText)
        {
            statusText = CreateStatusTextProgrammatically();
            Debug.Log("[MenuBuilder] Auto-created MenuStatusText.");
        }

        if (statusText == null)
        {
            Debug.LogWarning("[MenuBuilder] Status text is missing. Assign a Text component as MenuStatusText for user-visible status.");
            return;
        }

        SetStatusInfo("Ready.");
    }

    private Text CreateStatusTextProgrammatically()
    {
        var parentCanvas = FindObjectOfType<Canvas>();
        Transform parent = parentCanvas != null ? parentCanvas.transform : transform;

        var textGO = new GameObject("MenuStatusText", typeof(RectTransform), typeof(Text));
        textGO.transform.SetParent(parent, false);

        var rect = textGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(20f, -84f);
        rect.offsetMax = new Vector2(-220f, -20f);

        var text = textGO.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 24;
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.color = statusInfoColor;
        text.text = "Ready.";

        return text;
    }

    private void SetStatusInfo(string message)
    {
        SetStatus(message, statusInfoColor);
    }

    private void SetStatusSuccess(string message)
    {
        SetStatus(message, statusSuccessColor);
    }

    private void SetStatusError(string message)
    {
        SetStatus(message, statusErrorColor);
    }

    private void SetStatus(string message, Color color)
    {
        if (statusText == null)
        {
            return;
        }

        statusText.text = message;
        statusText.color = color;
    }

    private string BuildFriendlyErrorMessage(string rawError)
    {
        if (string.IsNullOrWhiteSpace(rawError))
        {
            return "Manifest request failed. Please try Refresh.";
        }

        if (ContainsIgnoreCase(rawError, "Cannot connect to destination host") ||
            ContainsIgnoreCase(rawError, "Connection refused") ||
            ContainsIgnoreCase(rawError, "responseCode=0"))
        {
            return "Server is unreachable. Start the server and tap Refresh.";
        }

        if (ContainsIgnoreCase(rawError, "responseCode=404"))
        {
            return "Server responded 404 for manifest. Check manifest path and server root.";
        }

        if (ContainsIgnoreCase(rawError, "empty"))
        {
            return "Manifest was empty. Verify server is returning valid JSON.";
        }

        if (ContainsIgnoreCase(rawError, "parse"))
        {
            return "Manifest JSON is invalid. Fix manifest format and tap Refresh.";
        }

        return "Could not load server manifest. Check server status and tap Refresh.";
    }

    private bool ContainsIgnoreCase(string source, string value)
    {
        return source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
