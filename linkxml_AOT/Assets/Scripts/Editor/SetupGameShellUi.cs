using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class SetupGameShellUi
{
    [MenuItem("Tools/HybridCLR/Setup GameShell UI")]
    public static void Setup()
    {
        GameShell gameShell = UnityEngine.Object.FindFirstObjectByType<GameShell>();
        if (gameShell == null)
        {
            GameObject shellObject = new GameObject("GameShell");
            gameShell = shellObject.AddComponent<GameShell>();
        }

        Canvas canvas = GetOrCreateCanvas();
        GetOrCreateEventSystem();

        TextMeshProUGUI statusText = GetOrCreateStatusText(canvas.transform);
        TextMeshProUGUI logText = GetOrCreateLogText(canvas.transform);

        SerializedObject serializedShell = new SerializedObject(gameShell);
        serializedShell.FindProperty("statusText").objectReferenceValue = statusText;
        serializedShell.FindProperty("logText").objectReferenceValue = logText;
        serializedShell.ApplyModifiedProperties();

        EditorUtility.SetDirty(gameShell);
        EditorSceneManager.MarkSceneDirty(gameShell.gameObject.scene);

        Debug.Log("[SetupGameShellUi] UI setup complete. statusText and logText are assigned.");
    }

    private static Canvas GetOrCreateCanvas()
    {
        Canvas existingCanvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        if (existingCanvas != null)
        {
            return existingCanvas;
        }

        GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        return canvas;
    }

    private static void GetOrCreateEventSystem()
    {
        EventSystem existingEventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
        if (existingEventSystem != null)
        {
            return;
        }

        _ = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private static TextMeshProUGUI GetOrCreateStatusText(Transform parent)
    {
        Transform existing = parent.Find("StatusText");
        if (existing != null && existing.TryGetComponent(out TextMeshProUGUI existingText))
        {
            return existingText;
        }

        TextMeshProUGUI text = CreateText(parent, "StatusText");
        text.text = "Loading...";
        text.fontSize = 36f;
        text.alignment = TextAlignmentOptions.TopLeft;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.offsetMin = new Vector2(20f, -90f);
        rect.offsetMax = new Vector2(-20f, -20f);

        return text;
    }

    private static TextMeshProUGUI GetOrCreateLogText(Transform parent)
    {
        Transform existing = parent.Find("LogText");
        if (existing != null && existing.TryGetComponent(out TextMeshProUGUI existingText))
        {
            return existingText;
        }

        TextMeshProUGUI text = CreateText(parent, "LogText");
        text.text = string.Empty;
        text.fontSize = 24f;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.enableWordWrapping = true;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.offsetMin = new Vector2(20f, 20f);
        rect.offsetMax = new Vector2(-20f, -110f);

        return text;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        return textObject.GetComponent<TextMeshProUGUI>();
    }
}
