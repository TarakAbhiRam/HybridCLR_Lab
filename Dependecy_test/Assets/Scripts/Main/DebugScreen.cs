using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-1000)]
public class DebugScreen : MonoBehaviour
{
    private const int MaxLines = 25;

    private static readonly Queue<string> lines = new Queue<string>();

    private static DebugScreen instance;
    private static bool suppressCallback;

    private string log = string.Empty;
    private TextMeshProUGUI debugText;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
        Log("[DebugScreen] Overlay ready");
    }

    public static void Log(string message)
    {
        EnsureInstance();
        AddLine(message);

        try
        {
            suppressCallback = true;
            Debug.Log(message);
        }
        finally
        {
            suppressCallback = false;
        }
    }

    private static void EnsureInstance()
    {
        if (instance != null)
        {
            return;
        }

        GameObject debugScreenObject = new GameObject("DebugScreen");
        DontDestroyOnLoad(debugScreenObject);
        instance = debugScreenObject.AddComponent<DebugScreen>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        CreateUi();
        RefreshText();
    }

    private void OnEnable()
    {
        Application.logMessageReceived += HandleUnityLog;
    }

    private void OnDisable()
    {
        Application.logMessageReceived -= HandleUnityLog;
    }

    private void HandleUnityLog(string condition, string stackTrace, LogType type)
    {
        if (suppressCallback)
        {
            return;
        }

        string message = type == LogType.Log ? condition : $"[{type}] {condition}";
        AddLine(message);
    }

    private static void AddLine(string message)
    {
        string timestampedMessage = $"[{DateTime.Now:HH:mm:ss}] {message}";
        lines.Enqueue(timestampedMessage);

        while (lines.Count > MaxLines)
        {
            lines.Dequeue();
        }

        if (instance != null)
        {
            instance.RefreshText();
        }
    }

    private void RefreshText()
    {
        log = string.Join("\n", lines);
        if (debugText != null)
        {
            debugText.text = log;
        }
    }

    private void CreateUi()
    {
        GameObject canvasObject = new GameObject("DebugCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panelObject = new GameObject("DebugPanel", typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(canvasObject.transform, false);

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.72f);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 0f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        GameObject textObject = new GameObject("DebugText", typeof(RectTransform));
        textObject.transform.SetParent(panelObject.transform, false);

        debugText = textObject.AddComponent<TextMeshProUGUI>();
        debugText.fontSize = 26;
        debugText.color = Color.white;
        debugText.enableWordWrapping = true;
        debugText.overflowMode = TextOverflowModes.Overflow;
        debugText.alignment = TextAlignmentOptions.TopLeft;

        if (TMP_Settings.defaultFontAsset != null)
        {
            debugText.font = TMP_Settings.defaultFontAsset;
        }

        RectTransform textRect = debugText.rectTransform;
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(12f, 12f);
        textRect.offsetMax = new Vector2(-12f, -12f);
    }
}