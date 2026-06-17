using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SceneSetup
{
    [MenuItem("Tools/Setup MetadataTest Scene")]
    public static void SetupScene()
    {
        // 1. Create an Empty Scene
        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 2. Add a new Main Camera
        GameObject camGO = new GameObject("Main Camera");
        Camera cam = camGO.AddComponent<Camera>();
        camGO.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.Skybox;
        camGO.AddComponent<AudioListener>();

        // 3. Create Canvas
        GameObject canvasGO = new GameObject("Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        RectTransform canvasRect = canvasGO.GetComponent<RectTransform>();
        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.pivot = new Vector2(0.5f, 0.5f);
        canvasRect.anchoredPosition = Vector2.zero;
        canvasRect.sizeDelta = Vector2.zero;
        canvasRect.localScale = Vector3.one;
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        // 4. Create DebugText (Legacy UI Text as used in GameLoader.cs)
        GameObject textGO = new GameObject("DebugText");
        textGO.transform.SetParent(canvasGO.transform, false);
        Text debugText = textGO.AddComponent<Text>();
        
        // Use default LegacyRuntime font
        debugText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        debugText.alignment = TextAnchor.MiddleCenter;
        debugText.fontSize = 24;
        debugText.color = Color.white;
        debugText.text = "Debug Output";
        
        // Setup RectTransform fully centered and anchored
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(1000, 600); // Decent size for log output

        // 5. Create GameLoader Object
        GameObject loaderGO = new GameObject("GameLoader");
        GameLoader loaderScript = loaderGO.AddComponent<GameLoader>();
        
        // Wire DebugText to GameLoader (manipulating the SerializedObject since field is private)
        SerializedObject serializedLoader = new SerializedObject(loaderScript);
        SerializedProperty debugTextProp = serializedLoader.FindProperty("debugText");
        if (debugTextProp != null)
        {
            debugTextProp.objectReferenceValue = debugText;
            serializedLoader.ApplyModifiedProperties();
        }
        else
        {
            Debug.LogError("Could not find 'debugText' field on GameLoader.");
        }

        // 6. Save the scene
        string sceneDirectory = "Assets/Scenes";
        if (!System.IO.Directory.Exists(sceneDirectory))
        {
            System.IO.Directory.CreateDirectory(sceneDirectory);
        }

        string scenePath = sceneDirectory + "/MetadataTest.unity";
        bool saveSuccess = EditorSceneManager.SaveScene(newScene, scenePath);
        
        if (saveSuccess)
        {
            Debug.Log($"Scene successfully created, configured, and saved at: {scenePath}");
        }
        else
        {
            Debug.LogError("Failed to save the scene.");
        }
    }
}
