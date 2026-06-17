using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class SetupTest5ASceneTools
{
    [MenuItem("Tools/Setup Test 5A Runner")]
    public static void SetupTest5ARunner()
    {
        GameObject legacyLoader = GameObject.Find("AssetBundleLoader");
        if (legacyLoader != null)
        {
            Object.DestroyImmediate(legacyLoader);
        }

        GameShell shell = Object.FindObjectOfType<GameShell>();
        if (shell == null)
        {
            GameObject shellObject = new GameObject("GameShell");
            shell = shellObject.AddComponent<GameShell>();
        }

        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            _ = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        Transform existing = canvas.transform.Find("RunTest5AButton");
        GameObject buttonObject = existing != null ? existing.gameObject : new GameObject("RunTest5AButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(canvas.transform, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0f, 0f);
        buttonRect.anchorMax = new Vector2(0f, 0f);
        buttonRect.pivot = new Vector2(0f, 0f);
        buttonRect.anchoredPosition = new Vector2(12f, 12f);
        buttonRect.sizeDelta = new Vector2(260f, 48f);

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.2f, 0.3f, 0.6f, 0.95f);

        Button button = buttonObject.GetComponent<Button>();
        button.onClick.RemoveAllListeners();
        UnityEventTools.AddPersistentListener(button.onClick, shell.RunTest5A);

        Transform textChild = buttonObject.transform.Find("Label");
        GameObject textObject = textChild != null ? textChild.gameObject : new GameObject("Label", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(buttonObject.transform, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text label = textObject.GetComponent<Text>();
        label.text = "Download Update";
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.fontSize = 16;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Selection.activeGameObject = shell.gameObject;
        EditorUtility.SetDirty(shell.gameObject);
        EditorUtility.SetDirty(canvas.gameObject);

        Debug.Log("Setup complete: TEST5A button created and wired to GameShell.RunTest5A().");
    }
}
