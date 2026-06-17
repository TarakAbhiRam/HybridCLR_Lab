using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public class SceneSetup : EditorWindow
{
    [MenuItem("Tools/Setup Scene")]
    public static void SetupScene()
    {
        // ── Cleanup existing objects ────────────────────────────────
        var existingCanvas = GameObject.Find("Canvas");
        if (existingCanvas != null) Object.DestroyImmediate(existingCanvas);

        var existingShell = GameObject.Find("GameShell");
        if (existingShell != null) Object.DestroyImmediate(existingShell);

        var existingEventSystem = GameObject.Find("EventSystem");
        if (existingEventSystem != null) Object.DestroyImmediate(existingEventSystem);

        // ── Canvas ──────────────────────────────────────────────────
        GameObject canvasGO = new GameObject("Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGO.AddComponent<GraphicRaycaster>();

        // ── 1. LogPanel (bottom half) ───────────────────────────────
        GameObject logPanelGO = CreatePanel("LogPanel", canvasGO.transform);
        RectTransform logPanelRect = logPanelGO.GetComponent<RectTransform>();
        logPanelRect.anchorMin = new Vector2(0, 0);
        logPanelRect.anchorMax = new Vector2(1, 0.5f);
        logPanelRect.offsetMin = Vector2.zero;
        logPanelRect.offsetMax = Vector2.zero;

        // Make LogPanel background semi-transparent dark
        Image logPanelImage = logPanelGO.GetComponent<Image>();
        logPanelImage.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);

        ScrollRect scrollRect = logPanelGO.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;

        // Viewport
        GameObject viewportGO = new GameObject("Viewport");
        viewportGO.transform.SetParent(logPanelGO.transform, false);
        RectTransform viewportRect = viewportGO.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;
        viewportGO.AddComponent<RectMask2D>();

        // Content
        GameObject contentGO = new GameObject("Content");
        contentGO.transform.SetParent(viewportGO.transform, false);
        RectTransform contentRect = contentGO.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        ContentSizeFitter fitter = contentGO.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // LogText
        GameObject logTextGO = new GameObject("LogText");
        logTextGO.transform.SetParent(contentGO.transform, false);
        TextMeshProUGUI logText = logTextGO.AddComponent<TextMeshProUGUI>();
        logText.fontSize = 18;
        logText.overflowMode = TextOverflowModes.Overflow;
        logText.alignment = TextAlignmentOptions.TopLeft;
        logText.text = "";
        RectTransform logTextRect = logTextGO.GetComponent<RectTransform>();
        logTextRect.anchorMin = Vector2.zero;
        logTextRect.anchorMax = Vector2.one;
        logTextRect.offsetMin = new Vector2(10, 0);
        logTextRect.offsetMax = new Vector2(-10, 0);

        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;

        // ── 2. CameraDisplay (top left, 400x300) ───────────────────
        GameObject cameraDisplayGO = new GameObject("CameraDisplay");
        cameraDisplayGO.transform.SetParent(canvasGO.transform, false);
        RawImage cameraDisplay = cameraDisplayGO.AddComponent<RawImage>();
        cameraDisplay.color = new Color(1f, 1f, 1f, 1f); // pure white, no tint
        RectTransform camRect = cameraDisplayGO.GetComponent<RectTransform>();
        camRect.anchorMin = new Vector2(0, 1);
        camRect.anchorMax = new Vector2(0, 1);
        camRect.pivot = new Vector2(0.5f, 0.5f);
        camRect.anchoredPosition = new Vector2(340, -250);
        camRect.sizeDelta = new Vector2(640, 480);

        // ── 3. VersionLabel (top right) ─────────────────────────────
        GameObject versionLabelGO = new GameObject("VersionLabel");
        versionLabelGO.transform.SetParent(canvasGO.transform, false);
        TextMeshProUGUI versionLabel = versionLabelGO.AddComponent<TextMeshProUGUI>();
        versionLabel.text = "Loading...";
        versionLabel.fontSize = 24;
        versionLabel.alignment = TextAlignmentOptions.TopRight;
        RectTransform verRect = versionLabelGO.GetComponent<RectTransform>();
        verRect.anchorMin = new Vector2(1, 1);
        verRect.anchorMax = new Vector2(1, 1);
        verRect.pivot = new Vector2(1, 1);
        verRect.anchoredPosition = new Vector2(-20, -20);
        verRect.sizeDelta = new Vector2(400, 40);

        // ── 4. UpdatePanel (center, initially inactive) ─────────────
        GameObject updatePanelGO = CreatePanel("UpdatePanel", canvasGO.transform);
        RectTransform updateRect = updatePanelGO.GetComponent<RectTransform>();
        updateRect.anchorMin = new Vector2(0.2f, 0.3f);
        updateRect.anchorMax = new Vector2(0.8f, 0.7f);
        updateRect.offsetMin = Vector2.zero;
        updateRect.offsetMax = Vector2.zero;

        Image updatePanelImage = updatePanelGO.GetComponent<Image>();
        updatePanelImage.color = new Color(0.15f, 0.15f, 0.15f, 0.95f);

        GameObject updateStatusTextGO = new GameObject("UpdateStatusText");
        updateStatusTextGO.transform.SetParent(updatePanelGO.transform, false);
        TextMeshProUGUI updateStatusText = updateStatusTextGO.AddComponent<TextMeshProUGUI>();
        updateStatusText.text = "";
        updateStatusText.fontSize = 28;
        updateStatusText.alignment = TextAlignmentOptions.Center;
        RectTransform ustRect = updateStatusTextGO.GetComponent<RectTransform>();
        ustRect.anchorMin = Vector2.zero;
        ustRect.anchorMax = Vector2.one;
        ustRect.offsetMin = new Vector2(20, 20);
        ustRect.offsetMax = new Vector2(-20, -20);

        updatePanelGO.SetActive(false);

        // ── 5. CheckUpdateButton (bottom right) ────────────────────
        GameObject checkUpdateBtnGO = new GameObject("CheckUpdateButton");
        checkUpdateBtnGO.transform.SetParent(canvasGO.transform, false);
        Image btnImage = checkUpdateBtnGO.AddComponent<Image>();
        btnImage.color = new Color(0.2f, 0.6f, 1f, 1f);
        Button checkUpdateBtn = checkUpdateBtnGO.AddComponent<Button>();
        checkUpdateBtn.targetGraphic = btnImage;
        RectTransform btnRect = checkUpdateBtnGO.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(1, 0);
        btnRect.anchorMax = new Vector2(1, 0);
        btnRect.pivot = new Vector2(1, 0);
        btnRect.anchoredPosition = new Vector2(-20, 20);
        btnRect.sizeDelta = new Vector2(250, 50);

        GameObject btnTextGO = new GameObject("Text");
        btnTextGO.transform.SetParent(checkUpdateBtnGO.transform, false);
        TextMeshProUGUI btnText = btnTextGO.AddComponent<TextMeshProUGUI>();
        btnText.text = "Check for Update";
        btnText.fontSize = 22;
        btnText.alignment = TextAlignmentOptions.Center;
        btnText.color = Color.white;
        RectTransform btnTextRect = btnTextGO.GetComponent<RectTransform>();
        btnTextRect.anchorMin = Vector2.zero;
        btnTextRect.anchorMax = Vector2.one;
        btnTextRect.offsetMin = Vector2.zero;
        btnTextRect.offsetMax = Vector2.zero;

        // ── GameShell GameObject ────────────────────────────────────
        GameObject gameShellGO = new GameObject("GameShell");

        GameShell gameShell = gameShellGO.AddComponent<GameShell>();
        DownloadManager downloadManager = gameShellGO.AddComponent<DownloadManager>();
        ScreenLogger screenLogger = gameShellGO.AddComponent<ScreenLogger>();

        // Wire SerializeFields via SerializedObject
        // GameShell
        SerializedObject soShell = new SerializedObject(gameShell);
        soShell.FindProperty("cameraDisplay").objectReferenceValue = cameraDisplay;
        soShell.FindProperty("versionLabel").objectReferenceValue = versionLabel;
        soShell.FindProperty("downloadManager").objectReferenceValue = downloadManager;
        soShell.FindProperty("updatePanel").objectReferenceValue = updatePanelGO;
        soShell.FindProperty("updateStatusText").objectReferenceValue = updateStatusText;
        soShell.FindProperty("checkUpdateButton").objectReferenceValue = checkUpdateBtn;
        soShell.ApplyModifiedProperties();

        // ScreenLogger
        SerializedObject soLogger = new SerializedObject(screenLogger);
        soLogger.FindProperty("logText").objectReferenceValue = logText;
        soLogger.FindProperty("scrollRect").objectReferenceValue = scrollRect;
        soLogger.ApplyModifiedProperties();

        // ── EventSystem (required for UI) ───────────────────────────
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // ── Create StreamingAssets folder ───────────────────────────
        if (!AssetDatabase.IsValidFolder("Assets/StreamingAssets"))
        {
            AssetDatabase.CreateFolder("Assets", "StreamingAssets");
        }

        Debug.Log("<color=green>[SceneSetup] Scene setup complete! Save the scene.</color>");
        EditorUtility.DisplayDialog("Scene Setup", "Scene setup complete!\n\nRemember to save the scene (Ctrl+S / Cmd+S).", "OK");
    }

    private static GameObject CreatePanel(string name, Transform parent)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        panel.AddComponent<CanvasRenderer>();
        Image image = panel.AddComponent<Image>();
        image.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return panel;
    }
}
