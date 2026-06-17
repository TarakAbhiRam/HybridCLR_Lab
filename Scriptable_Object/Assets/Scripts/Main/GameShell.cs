using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System;

public class GameShell : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Dropdown featureDropdown;
    [SerializeField] private Button loadButton;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private CardController cardController;
    [SerializeField] private Button updateButton;
    [SerializeField] private DownloadManager downloadManager;
    private List<string> featureNames = new List<string>
    {
        "ScriptableObject Demo"
    };

    private static readonly Color VaderBlack = new Color(0.08f, 0.08f, 0.1f, 1f);
    private static readonly Color VaderRed = new Color(0.82f, 0.1f, 0.1f, 1f);

    void OnUpdateClicked()
{
        if (downloadManager == null)
        {
            statusText.text = "❌ Download manager missing";
            return;
        }

    updateButton.interactable = false;
    statusText.text = "Downloading update...";
        downloadManager.DownloadUpdate($"{downloadManager.ServerURL}/HotUpdate_v2.dll");
}

void HandleDownloadComplete(bool success, string message)
{
    if (success)
    {
        statusText.text = "✅ Update downloaded! Reloading...";
        PlayerPrefs.SetInt("UseUpdate", 1);
        PlayerPrefs.Save();
        Invoke(nameof(ReloadAndRun), 1.0f);
    }
    else
    {
        statusText.text = $"❌ Download failed: {message}";
        updateButton.interactable = true;
    }
}

void ReloadAndRun()
{
    GameLoader.UnloadAll();
    OnLoadClicked();
}
    void Start()
    {
        ApplyVaderTheme();

        if (updateButton != null) updateButton.gameObject.SetActive(false);
        if (updateButton != null) updateButton.onClick.AddListener(OnUpdateClicked);

        if (downloadManager == null) downloadManager = FindObjectOfType<DownloadManager>();
        if (downloadManager != null)
        {
            downloadManager.OnDownloadComplete += HandleDownloadComplete;
        }
        featureDropdown.ClearOptions();
        featureDropdown.AddOptions(featureNames);
        loadButton.onClick.AddListener(OnLoadClicked);
    }

    private void ApplyVaderTheme()
    {
        if (statusText != null)
        {
            statusText.color = new Color(0.92f, 0.92f, 0.95f, 1f);
        }

        if (featureDropdown != null)
        {
            ColorBlock dropdownColors = featureDropdown.colors;
            dropdownColors.normalColor = Color.Lerp(VaderBlack, VaderRed, 0.35f);
            dropdownColors.highlightedColor = Color.Lerp(VaderBlack, VaderRed, 0.55f);
            dropdownColors.selectedColor = Color.Lerp(VaderBlack, VaderRed, 0.6f);
            dropdownColors.pressedColor = Color.Lerp(VaderBlack, VaderRed, 0.7f);
            dropdownColors.disabledColor = new Color(0.2f, 0.2f, 0.22f, 1f);
            featureDropdown.colors = dropdownColors;

            if (featureDropdown.image != null)
            {
                featureDropdown.image.color = Color.Lerp(VaderBlack, VaderRed, 0.35f);
            }
        }

        ApplyButtonTheme(loadButton);
        ApplyButtonTheme(updateButton);
    }

    private static void ApplyButtonTheme(Button button)
    {
        if (button == null)
        {
            return;
        }

        ColorBlock colors = button.colors;
        colors.normalColor = Color.Lerp(VaderBlack, VaderRed, 0.35f);
        colors.highlightedColor = Color.Lerp(VaderBlack, VaderRed, 0.55f);
        colors.selectedColor = Color.Lerp(VaderBlack, VaderRed, 0.6f);
        colors.pressedColor = Color.Lerp(VaderBlack, VaderRed, 0.75f);
        colors.disabledColor = new Color(0.2f, 0.2f, 0.22f, 1f);
        button.colors = colors;

        Image background = button.GetComponent<Image>();
        if (background != null)
        {
            background.color = colors.normalColor;
        }
    }

    void OnDestroy()
    {
        loadButton?.onClick.RemoveListener(OnLoadClicked);
        updateButton?.onClick.RemoveListener(OnUpdateClicked);

        if (downloadManager != null)
        {
            downloadManager.OnDownloadComplete -= HandleDownloadComplete;
        }
    }

    void OnLoadClicked()
    {
        string selected = featureNames[featureDropdown.value];
        statusText.text = $"Loading: {selected}...";
        Debug.Log($"[GameShell] 'Load' clicked. Selected feature: {selected}");

        Assembly assembly = GameLoader.LoadAssembly("HotUpdate");
        if (assembly == null)
        {
            statusText.text = "❌ Failed to load DLL";
            return;
        }

        Type type = assembly.GetType("ScriptableObjectDemo");
        if (type == null)
        {
            string msg = "❌ Type 'ScriptableObjectDemo' not found in loaded assembly";
            Debug.LogError($"[GameShell] {msg}");
            statusText.text = msg;
            return;
        }

        Debug.Log($"[GameShell] Found type: {type.FullName}");

        try
        {
            object instance = Activator.CreateInstance(type);
            IFeatureDemo feature = instance as IFeatureDemo;
            if (feature == null)
            {
                Debug.LogError($"[GameShell] Created type {type.FullName} does not implement IFeatureDemo.");
                statusText.text = "❌ Invalid feature type";
                return;
            }

            MethodInfo setCardController = type.GetMethod("SetCardController", BindingFlags.Instance | BindingFlags.Public);
            if (setCardController != null)
            {
                ParameterInfo[] parameters = setCardController.GetParameters();
                if (parameters.Length == 1)
                {
                    Type expectedType = parameters[0].ParameterType;
                    bool canInject = cardController == null || expectedType == typeof(object) || expectedType.IsInstanceOfType(cardController);

                    if (canInject)
                    {
                        setCardController.Invoke(instance, new object[] { cardController });
                        Debug.Log($"[GameShell] Injected CardController into {type.Name}.");
                    }
                    else
                    {
                        Debug.LogWarning($"[GameShell] SetCardController expects {expectedType.FullName}, but scene object is {cardController.GetType().FullName}.");
                    }
                }
                else
                {
                    Debug.LogWarning($"[GameShell] SetCardController found on {type.Name} but signature is invalid.");
                }
            }
            else
            {
                Debug.Log($"[GameShell] No SetCardController method on {type.Name}; continuing without dependency injection.");
            }

            Debug.Log($"[GameShell] Created instance of {type.Name}. Running feature...");
            feature.Run();
            Debug.Log($"[GameShell] Feature {type.Name} run completed.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[GameShell] Error running feature: {e}");
            statusText.text = "❌ Error running feature";
            return;
        }

        statusText.text = $"✅ {selected} running!";
        if (updateButton != null) updateButton.gameObject.SetActive(true);
    }
}