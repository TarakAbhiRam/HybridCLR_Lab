using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Watches per-game version strings in the manifest. When any game's version
/// changes between fetches, shows a bottom-right toast with a "Restart" button.
///
/// Self-installs via RuntimeInitializeOnLoadMethod — no scene wiring needed.
/// Detection fires on ManifestLoader.OnManifestLoaded (every fetch) and on
/// OnApplicationFocus(true) which triggers one silent fetch.
/// </summary>
[DisallowMultipleComponent]
public class UpdateChecker : MonoBehaviour
{
    // ── Auto-bootstrap: creates itself so you never have to touch the scene ───
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        if (FindObjectOfType<UpdateChecker>() != null) return;
        var go = new GameObject("[UpdateChecker]");
        DontDestroyOnLoad(go);
        go.AddComponent<UpdateChecker>();
        Debug.Log("[UpdateChecker] Auto-bootstrapped.");
    }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [SerializeField] private float toastHeight  = 72f;
    [SerializeField] private float slideSeconds = 0.25f;

    // ── State ─────────────────────────────────────────────────────────────────
    private ManifestLoader _loader;

    // game.id → version string tracked across fetches
    private readonly Dictionary<string, string> _known = new Dictionary<string, string>();

    // Prevents the same change-set from re-toasting after dismiss
    private string _dismissedChangeKey;

    private GameObject _toastRoot;
    private Text       _toastLabel;
    private Coroutine  _slide;

    // ── Lifecycle ─────────────────────────────────────────────────────────────
    private void Start()
    {
        _loader = FindObjectOfType<ManifestLoader>();
        if (_loader == null)
        {
            Debug.LogWarning("[UpdateChecker] ManifestLoader not found — inactive.");
            return;
        }

        _loader.OnManifestLoaded += OnManifestLoaded;
        Debug.Log("[UpdateChecker] Subscribed to ManifestLoader.OnManifestLoaded.");

        // Seed from already-loaded manifest so startup fetch doesn't fake-toast.
        var existing = GameRegistry.Instance?.CurrentManifest;
        if (existing != null)
        {
            SeedVersions(existing);
            Debug.Log($"[UpdateChecker] Seeded {_known.Count} game versions from existing manifest.");
        }
    }

    private void OnDestroy()
    {
        if (_loader != null) _loader.OnManifestLoaded -= OnManifestLoaded;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && _loader != null && _known.Count > 0)
        {
            Debug.Log("[UpdateChecker] App regained focus — checking for updates.");
            _loader.FetchManifest();
        }
    }

    // ── Version detection ─────────────────────────────────────────────────────
    private void OnManifestLoaded(ManifestData incoming)
    {
        if (incoming?.games == null) return;

        // First manifest ever — seed silently, no toast.
        if (_known.Count == 0)
        {
            SeedVersions(incoming);
            Debug.Log($"[UpdateChecker] First manifest received — seeded {_known.Count} games.");
            return;
        }

        var changed = new List<string>();
        foreach (var game in incoming.games)
        {
            var newVer = GameVer(game);
            if (_known.TryGetValue(game.id, out var oldVer))
            {
                if (!string.Equals(oldVer, newVer, StringComparison.Ordinal))
                {
                    Debug.Log($"[UpdateChecker] {game.name}: {oldVer} → {newVer}");
                    changed.Add(game.name);
                    _known[game.id] = newVer;
                }
            }
            else
            {
                _known[game.id] = newVer;
                changed.Add(game.name + " (new)");
            }
        }

        if (changed.Count == 0)
        {
            Debug.Log("[UpdateChecker] Manifest fetched — no changes.");
            return;
        }

        var changeKey = string.Join("|", changed);
        if (string.Equals(_dismissedChangeKey, changeKey, StringComparison.Ordinal))
        {
            Debug.Log($"[UpdateChecker] Change '{changeKey}' already dismissed.");
            return;
        }

        var label = changed.Count == 1
            ? $"\u2b06  {changed[0]} updated — Restart to apply"
            : $"\u2b06  {changed.Count} games updated — Restart to apply";

        Debug.Log($"[UpdateChecker] Showing toast: {label}");
        ShowOrUpdateToast(label, changeKey);
    }

    private static string GameVer(GameManifest g)
    {
        // default_version is what admin "Activate" writes — check it first.
        // g.version is a static label ("1.0.0") that never changes.
        if (!string.IsNullOrEmpty(g.default_version)) return g.default_version;
        if (!string.IsNullOrEmpty(g.version))         return g.version;
        return "0";
    }

    private void SeedVersions(ManifestData m)
    {
        _known.Clear();
        foreach (var g in m.games) _known[g.id] = GameVer(g);
    }

    // ── Toast ─────────────────────────────────────────────────────────────────
    private string _currentChangeKey;

    private void ShowOrUpdateToast(string message, string changeKey)
    {
        _currentChangeKey = changeKey;
        if (_toastRoot != null && _toastRoot.activeSelf)
        {
            if (_toastLabel != null) _toastLabel.text = message;
            return;
        }
        BuildToast(message);
    }

    private void BuildToast(string message)
    {
        if (_toastRoot != null) Destroy(_toastRoot);

        // Canvas — screen-space overlay, always on top.
        var cgo = new GameObject("UpdateToastCanvas");
        DontDestroyOnLoad(cgo);
        var cv = cgo.AddComponent<Canvas>();
        cv.renderMode   = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 999;
        cgo.AddComponent<CanvasScaler>();
        cgo.AddComponent<GraphicRaycaster>();

        // Panel.
        var panel = new GameObject("ToastPanel");
        panel.transform.SetParent(cgo.transform, false);
        panel.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.10f, 0.95f);
        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
        rt.sizeDelta        = new Vector2(400f, toastHeight);
        rt.anchoredPosition = new Vector2(-12f, -toastHeight);

        // Label.
        var lgo = new GameObject("ToastLabel");
        lgo.transform.SetParent(panel.transform, false);
        _toastLabel = lgo.AddComponent<Text>();
        _toastLabel.font      = GetFont();
        _toastLabel.fontSize  = 16;
        _toastLabel.color     = Color.white;
        _toastLabel.alignment = TextAnchor.MiddleLeft;
        _toastLabel.text      = message;
        var lrt = lgo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(14f,  0f);
        lrt.offsetMax = new Vector2(-100f, 0f);

        // Restart button (orange).
        var restartBtn = Btn(panel.transform, "Restart",
                             new Color(1f, 0.45f, 0.20f, 1f),
                             new Vector2(-48f, 0f), new Vector2(72f, 44f));
        restartBtn.onClick.AddListener(OnRestartClicked);

        // Dismiss button.
        var dismissBtn = Btn(panel.transform, "✕",
                             new Color(0.35f, 0.35f, 0.37f, 1f),
                             new Vector2(-8f, 0f), new Vector2(38f, 44f));
        dismissBtn.onClick.AddListener(OnDismissClicked);

        _toastRoot = cgo;
        if (_slide != null) StopCoroutine(_slide);
        _slide = StartCoroutine(SlideIn(rt));
    }

    private IEnumerator SlideIn(RectTransform rt)
    {
        float elapsed = 0f;
        while (elapsed < slideSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / slideSeconds);
            rt.anchoredPosition = new Vector2(-12f, Mathf.Lerp(-toastHeight, 12f, t));
            yield return null;
        }
        rt.anchoredPosition = new Vector2(-12f, 12f);
    }

    private static Button Btn(Transform parent, string label, Color color,
                               Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Btn_" + label);
        go.transform.SetParent(parent, false);
        go.AddComponent<Image>().color = color;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var tgo = new GameObject("Label");
        tgo.transform.SetParent(go.transform, false);
        var txt = tgo.AddComponent<Text>();
        txt.text      = label;
        txt.font      = GetFont();
        txt.fontSize  = 14;
        txt.color     = Color.white;
        txt.alignment = TextAnchor.MiddleCenter;
        var trt = tgo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;

        return go.AddComponent<Button>();
    }

    private static Font GetFont()
    {
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 14);
        return f;
    }

    private void HideToast()
    {
        if (_toastRoot != null) { Destroy(_toastRoot); _toastRoot = null; }
        _slide = null;
    }

    // ── Handlers ──────────────────────────────────────────────────────────────
    private void OnRestartClicked()
    {
        Debug.Log("[UpdateChecker] Restart clicked.");
        HideToast();
        DoRestart();
    }

    private void OnDismissClicked()
    {
        Debug.Log($"[UpdateChecker] Dismissed change '{_currentChangeKey}'.");
        _dismissedChangeKey = _currentChangeKey;
        HideToast();
    }

    private static void DoRestart()
    {
#if UNITY_EDITOR
        Debug.Log("[UpdateChecker] Stopping play mode (Editor restart).");
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_STANDALONE_OSX
        // dataPath = MyApp.app/Contents → one GetParent = MyApp.app
        var bundle = System.IO.Directory.GetParent(Application.dataPath)?.FullName;
        if (!string.IsNullOrEmpty(bundle) && System.IO.Directory.Exists(bundle))
        {
            Debug.Log($"[UpdateChecker] Relaunching: {bundle}");
            System.Diagnostics.Process.Start("open", $"\"{bundle}\"");
        }
        else
        {
            Debug.LogWarning($"[UpdateChecker] Cannot find .app bundle (dataPath={Application.dataPath})");
        }
        // Exit code 0 = clean quit. Application.Quit() can exit with non-zero
        // on macOS, which triggers the "quit unexpectedly" crash reporter dialog.
        System.Environment.Exit(0);
#else
        System.Environment.Exit(0);
#endif
    }

    // ── ContextMenu (right-click in Inspector during play mode to test) ───────
    [ContextMenu("Test: Show Toast")]
    private void TestShowToast()
    {
        ShowOrUpdateToast("\u2b06  Ball Bounce updated — Restart to apply", "test");
    }

    [ContextMenu("Test: Force Manifest Fetch")]
    private void TestFetch()
    {
        if (_loader != null) _loader.FetchManifest();
        else Debug.LogWarning("[UpdateChecker] No ManifestLoader.");
    }
}
